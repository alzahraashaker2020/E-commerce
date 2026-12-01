using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Shop.Api.Tenancy;
using Shop.Application.Orders;
using Shop.DAL.Data;
using Shop.DAL.Models;

namespace Shop.Infrastructure.Orders;
public sealed class CarrierDispatchService : ICarrierDispatchService
{
    private readonly PlatformContext _platform;private readonly IConfiguration _config;private readonly DeploymentProfile _profile;
    public CarrierDispatchService(PlatformContext platform,IConfiguration config,DeploymentProfile profile){_platform=platform;_config=config;_profile=profile;}
    private Task<StoreRegistration?> Store(string id,CancellationToken ct)=>_platform.Stores.AsNoTracking().SingleOrDefaultAsync(s=>s.Id==id&&s.State=="Active",ct);
    private ShopContext Open(StoreRegistration s){var b=new DbContextOptionsBuilder<ShopContext>();StoreConnections.Configure(b,_config,s.ConnectionKey);return new(b.Options);}
    private static bool Visible(CarrierJob j,string carrier,IEnumerable<CarrierBid> bids)=>j.State=="Offered"&&(j.Mode=="Open"||j.InvitedCarrierId==carrier)||j.AssignedCarrierId==carrier||bids.Any(b=>b.CarrierId==carrier);
    private static CarrierJob Automatic(Order order)=>new(){Id="order-"+order.Id,OrderId=order.Id,Mode="Open",State="Offered",Version=0,PackageCount=0,CreatedAtUtc=order.PlacedAt};
    private static bool AutomaticId(string id,out int orderId){orderId=0;return id.StartsWith("order-",StringComparison.Ordinal)&&int.TryParse(id[6..],out orderId)&&orderId>0;}
    private static IQueryable<Order> Available(ShopContext db)=>db.Orders.AsNoTracking().Where(o=>(o.Status==OrderStatus.Confirmed||o.Status==OrderStatus.Processing||o.Status==OrderStatus.ReadyToShip)
        &&!db.CarrierJobs.Any(j=>j.OrderId==o.Id)&&!db.OrderShipments.Any(s=>s.OrderId==o.Id&&(s.CarrierName!=""||s.TrackingNumber!="")));
    private async Task<object> View(ShopContext db,StoreRegistration store,CarrierJob j,string? carrier,CancellationToken ct)
    {
        var o=await db.Orders.AsNoTracking().Include(x=>x.Customer).Include(x=>x.Items).SingleAsync(x=>x.Id==j.OrderId,ct);
        bool privateAccess=carrier is null||o.Status!=OrderStatus.Cancelled&&j.AssignedCarrierId==carrier&&CarrierPolicy.Private(j.State);
        var bids=await db.CarrierBids.AsNoTracking().Where(b=>b.JobId==j.Id&&b.Cycle==j.Cycle&&(carrier==null||b.CarrierId==carrier)).ToListAsync(ct);
        var ids=bids.Select(b=>b.CarrierId).Append(j.AssignedCarrierId).Append(j.InvitedCarrierId).ToArray();
        var companies=await _platform.ShippingCompanies.AsNoTracking().Where(c=>ids.Contains(c.Id)).ToDictionaryAsync(c=>c.Id,c=>c.Name,ct);
        var eventRows=privateAccess?await db.CarrierJobEvents.AsNoTracking().Where(e=>e.JobId==j.Id&&(carrier==null||e.Actor=="carrier:"+carrier)).OrderBy(e=>e.CreatedAtUtc).ToListAsync(ct):null;
        var history=eventRows?.Select(e=>new{e.Action,e.Actor,e.Notes,createdAtUtc=DateTime.SpecifyKind(e.CreatedAtUtc,DateTimeKind.Utc)}).ToList();
        decimal due=privateAccess&&o.PaymentMethod==PaymentMethod.Cash?(await new OrderShippingService(db).ReadAsync(o.Id,ct))!.CustomerOutstanding:0;
        return new{storeId=store.Id,storeName=store.Name,j.Id,j.Version,j.Mode,j.State,j.PickupCity,deliveryCity=o.City,deliveryRegion=o.StateRegion,packageCount=j.PackageCount>0?(int?)j.PackageCount:null,
            currency=o.CurrencyCode,fee=carrier is null||j.AssignedCarrierId==carrier||j.InvitedCarrierId==carrier?j.Fee:(decimal?)null,
            assignedCarrier=companies.GetValueOrDefault(j.AssignedCarrierId)??"",invitedCarrier=carrier is null?companies.GetValueOrDefault(j.InvitedCarrierId)??"":"",
            bids=bids.Select(b=>new{b.Id,b.CarrierId,carrierName=companies.GetValueOrDefault(b.CarrierId)??"",b.Fee,b.Withdrawn}),
            details=privateAccess?new{orderNumber=o.OrderNumber,pickupAddress=j.PickupAddress,pickupPhone=j.PickupPhone,j.Notes,
                customerName=o.GuestName??o.Customer?.FullName??"",phone=o.ContactPhone,address=string.Join(", ",new[]{o.AddressLine1,o.AddressLine2,o.City,o.StateRegion,o.PostalCode,o.Country}.Where(s=>!string.IsNullOrWhiteSpace(s))),
                codAmount=due,items=o.Items.Select(i=>new{name=i.ProductNameSnapshot,size=i.SizeSnapshot,color=i.ColorSnapshot,i.Quantity})}:null,
            history,canPickup=j.State=="Accepted"&&o.Status==OrderStatus.Shipped,canReport=(j.State is "PickedUp" or "Failed")&&o.Status==OrderStatus.Shipped,
            assignedToMe=carrier is not null&&j.AssignedCarrierId==carrier,invitedToMe=carrier is not null&&j.InvitedCarrierId==carrier,
            orderCancelled=o.Status==OrderStatus.Cancelled,canClose=carrier is null&&o.Status==OrderStatus.Delivered&&CarrierPolicy.Private(j.State),
            needsPickupDetails=j.PickupAddress.Length==0||j.PickupPhone.Length==0||j.PackageCount<1,isAutomatic=j.Id.StartsWith("order-",StringComparison.Ordinal)};
    }
    public async Task<object?> MerchantRead(string storeId,int orderId,CancellationToken ct)
    {
        if(!_profile.SaasEnabled)return null;var s=await Store(storeId,ct);if(s is null)return null;
        await using var db=Open(s);if(!await db.Orders.AnyAsync(o=>o.Id==orderId,ct))return null;
        var j=await db.CarrierJobs.AsNoTracking().SingleOrDefaultAsync(j=>j.OrderId==orderId,ct);
        return new{job=j is null?null:await View(db,s,j,null,ct)};
    }
    public async Task<object?> CarrierRead(string carrierId,string storeId,string jobId,CancellationToken ct)
    {
        var s=await Store(storeId,ct);if(s is null)return null;await using var db=Open(s);
        CarrierJob? j;
        if(AutomaticId(jobId,out int orderId)){
            j=await db.CarrierJobs.AsNoTracking().SingleOrDefaultAsync(j=>j.OrderId==orderId,ct);
            if(j is null){var order=await Available(db).SingleOrDefaultAsync(o=>o.Id==orderId,ct);return order is null?null:await View(db,s,Automatic(order),carrierId,ct);}
        }else j=await db.CarrierJobs.AsNoTracking().SingleOrDefaultAsync(j=>j.Id==jobId,ct);
        if(j is null)return null;
        var bids=await db.CarrierBids.AsNoTracking().Where(b=>b.JobId==j.Id&&b.Cycle==j.Cycle).ToListAsync(ct);
        return Visible(j,carrierId,bids)?await View(db,s,j,carrierId,ct):null;
    }
    public async Task<object> Opportunities(string carrierId,string? storeId,int page,CancellationToken ct,string view="all",string? area=null)
    {
        page=Math.Clamp(page,1,1000000);var rows=new List<(DateTime Time,StoreRegistration Store,CarrierJob Job,bool Applied,bool Cancelled,string Area)>();
        var stores=await _platform.Stores.AsNoTracking().Where(s=>s.State=="Active").ToListAsync(ct);
        foreach(var s in stores){await using var db=Open(s);
            var jobs=await db.CarrierJobs.AsNoTracking().Where(j=>j.AssignedCarrierId==carrierId||j.State=="Offered"&&(j.Mode=="Open"||j.InvitedCarrierId==carrierId)||db.CarrierBids.Any(b=>b.JobId==j.Id&&b.Cycle==j.Cycle&&b.CarrierId==carrierId)).ToListAsync(ct);
            var orderIds=jobs.Select(j=>j.OrderId).ToArray();
            var orders=await db.Orders.AsNoTracking().Where(o=>orderIds.Contains(o.Id)).ToDictionaryAsync(o=>o.Id,ct);
            var applied=await db.CarrierBids.AsNoTracking().Where(b=>b.CarrierId==carrierId&&!b.Withdrawn).Select(b=>new{b.JobId,b.Cycle}).ToListAsync(ct);
            foreach(var j in jobs){if(!orders.TryGetValue(j.OrderId,out var o)||j.State=="Offered"&&!CarrierPolicy.Ready(o.Status.ToString()))continue;
                rows.Add((j.CreatedAtUtc,s,j,applied.Any(b=>b.JobId==j.Id&&b.Cycle==j.Cycle),o.Status==OrderStatus.Cancelled,string.Join(" · ",new[]{o.City,o.StateRegion}.Where(x=>x.Length>0))));}
            foreach(var o in await Available(db).ToListAsync(ct))rows.Add((o.PlacedAt,s,Automatic(o),false,false,string.Join(" · ",new[]{o.City,o.StateRegion}.Where(x=>x.Length>0))));
        }
        bool Opportunity(CarrierJob j,bool own)=>j.State=="Offered"&&(j.Mode=="Direct"&&j.InvitedCarrierId==carrierId||j.Mode=="Open"&&!own);
        var scoped=rows.Where(r=>(string.IsNullOrWhiteSpace(storeId)||r.Store.Id==storeId)&&(string.IsNullOrWhiteSpace(area)||r.Area.Contains(area.Trim(),StringComparison.OrdinalIgnoreCase)||r.Job.PickupCity.Contains(area.Trim(),StringComparison.OrdinalIgnoreCase))).ToList();
        var dashboard=new{available=scoped.Count(r=>Opportunity(r.Job,r.Applied)),applications=scoped.Count(r=>r.Job.State=="Offered"&&r.Applied),
            active=scoped.Count(r=>r.Job.AssignedCarrierId==carrierId&&!r.Cancelled&&CarrierPolicy.Private(r.Job.State)),
            reported=scoped.Count(r=>r.Job.AssignedCarrierId==carrierId&&!r.Cancelled&&r.Job.State=="ReportedDelivered"),
            completed=scoped.Count(r=>r.Job.AssignedCarrierId==carrierId&&r.Job.State=="Closed"),
            failed=scoped.Count(r=>r.Job.AssignedCarrierId==carrierId&&!r.Cancelled&&r.Job.State=="Failed")};
        var storeOptions=rows.Select(r=>new{r.Store.Id,r.Store.Name}).Distinct().OrderBy(s=>s.Name).ToList();
        var filtered=scoped
            .Where(r=>view switch{"opportunities"=>Opportunity(r.Job,r.Applied),"applications"=>r.Job.State=="Offered"&&r.Applied,"active"=>r.Job.AssignedCarrierId==carrierId&&!r.Cancelled&&CarrierPolicy.Private(r.Job.State),"completed"=>r.Job.AssignedCarrierId==carrierId&&r.Job.State=="Closed",_=>true}).ToList();
        int count=filtered.Count;page=Math.Min(page,Math.Max(1,(int)Math.Ceiling(count/20m)));
        var items=new List<object>();foreach(var row in filtered.OrderByDescending(r=>r.Time).ThenBy(r=>r.Job.Id).Skip((page-1)*20).Take(20)){await using var db=Open(row.Store);items.Add(await View(db,row.Store,row.Job,carrierId,ct));}
        return new{items,totalCount=count,page,pageSize=20,dashboard,storeOptions};
    }
    public Task<CarrierDispatchResult> MerchantApply(string storeId,int orderId,CarrierCommand c,string actor,CancellationToken ct)=>Apply(storeId,orderId,null,c,"merchant:"+actor,null,ct);
    public Task<CarrierDispatchResult> CarrierApply(string carrierId,string storeId,string jobId,CarrierCommand c,CancellationToken ct)=>AutomaticId(jobId,out int orderId)?Apply(storeId,orderId,null,c,"carrier:"+carrierId,carrierId,ct):Apply(storeId,null,jobId,c,"carrier:"+carrierId,carrierId,ct);
    private static CarrierCommand Normalize(CarrierCommand c)=>c with{RequestKey=Guid.TryParse(c.RequestKey,out var k)?k.ToString():"",Action=c.Action?.Trim()??"",Mode=c.Mode?.Trim()??"",CarrierId=c.CarrierId?.Trim()??"",PickupCity=c.PickupCity?.Trim()??"",PickupAddress=c.PickupAddress?.Trim()??"",PickupPhone=c.PickupPhone?.Trim()??"",Notes=c.Notes?.Trim()??"",BidId=c.BidId?.Trim()??""};
    private async Task<CarrierDispatchResult> Apply(string storeId,int? orderId,string? jobId,CarrierCommand request,string actor,string? carrier,CancellationToken ct)
    {
        if(!_profile.SaasEnabled)return new(404,"Carrier portal unavailable.");
        var c=Normalize(request);var validation=CarrierPolicy.Validate(c);if(validation is not null)return new(400,validation);
        var s=await Store(storeId,ct);if(s is null)return new(404,"Shipment unavailable.");
        await using var db=Open(s);string hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(actor+JsonSerializer.Serialize(c))));
        try{
            await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
            var q=db.CarrierJobs.AsQueryable();
            if(db.Database.IsSqlServer())q=orderId.HasValue?db.CarrierJobs.FromSqlInterpolated($"SELECT * FROM CarrierJobs WITH (UPDLOCK,HOLDLOCK) WHERE OrderId={orderId.Value}"):db.CarrierJobs.FromSqlInterpolated($"SELECT * FROM CarrierJobs WITH (UPDLOCK,HOLDLOCK) WHERE Id={jobId}");
            var j=await q.SingleOrDefaultAsync(j=>orderId.HasValue?j.OrderId==orderId.Value:j.Id==jobId,ct);
            if(j is null&&(carrier is null?c.Action!="Publish":c.Action!="Apply"||!orderId.HasValue))return new(404,"Shipment unavailable.");
            var o=await db.Orders.AsNoTracking().SingleOrDefaultAsync(o=>o.Id==(j==null?orderId:j.OrderId),ct);if(o is null)return new(404,"Order not found");
            if(j is null&&carrier is not null){
                if(!await Available(db).AnyAsync(x=>x.Id==o.Id,ct))return new(409,"This carrier offer is no longer available.");
                if(c.Version!=0)return new(409,"Shipment changed. Refresh and try again.");
                j=Automatic(o);j.Id=Guid.NewGuid().ToString("N");db.CarrierJobs.Add(j);
            }
            var bids=j is null?new List<CarrierBid>():await db.CarrierBids.Where(b=>b.JobId==j.Id&&b.Cycle==j.Cycle).ToListAsync(ct);
            if(carrier is not null&&!Visible(j!,carrier,bids))return new(404,"Shipment unavailable.");
            if(j is not null){var replay=await db.CarrierJobEvents.AsNoTracking().SingleOrDefaultAsync(e=>e.JobId==j.Id&&e.RequestKey==c.RequestKey,ct);if(replay is not null)return replay.RequestHash==hash?new(200,"",new{j.Id,j.Version,j.State}):new(409,"This request key was already used for different data.");}
            if(c.Version!=(j?.Version??0))return new(409,"Shipment changed. Refresh and try again.");
            if(carrier is null)
            {
                if(c.Action=="Publish"){
                    if(!CarrierPolicy.Ready(o.Status.ToString())||j is not null&&j.State!="Cancelled")return new(409,"Publish only a confirmed shipment without an active dispatch.");
                    if(c.Mode=="Direct"&&!await _platform.ShippingCompanies.AnyAsync(a=>a.Id==c.CarrierId&&a.IsActive,ct))return new(400,"Select an active shipping company.");
                    if(j is null){j=new(){OrderId=o.Id,Version=0,CreatedAtUtc=DateTime.UtcNow};db.CarrierJobs.Add(j);}else j.Cycle++;
                    j.Mode=c.Mode;j.State="Offered";j.InvitedCarrierId=c.Mode=="Direct"?c.CarrierId:"";j.AssignedCarrierId="";j.Fee=c.Mode=="Direct"?c.Fee:0;
                    j.PickupCity=c.PickupCity;j.PickupAddress=c.PickupAddress;j.PickupPhone=c.PickupPhone;j.PackageCount=c.PackageCount;j.Notes=c.Notes;
                }else if(c.Action=="SelectBid"){
                    if(j!.PickupAddress.Length==0||j.PickupPhone.Length==0||j.PackageCount<1)return new(409,"Complete pickup details before assigning a company.");
                    var bid=bids.SingleOrDefault(b=>b.Id==c.BidId&&!b.Withdrawn);
                    if(j!.Mode!="Open"||j.State!="Offered"||!CarrierPolicy.Ready(o.Status.ToString())||bid is null||!await _platform.ShippingCompanies.AnyAsync(a=>a.Id==bid.CarrierId&&a.IsActive,ct))return new(409,"This carrier offer is no longer available.");
                    j.AssignedCarrierId=bid.CarrierId;j.Fee=bid.Fee;j.State="Accepted";
                }else if(c.Action=="Prepare"){
                    if(j!.State!="Offered"||!CarrierPolicy.Ready(o.Status.ToString()))return new(409,"This carrier offer is no longer available.");
                    j.PickupCity=c.PickupCity;j.PickupAddress=c.PickupAddress;j.PickupPhone=c.PickupPhone;j.PackageCount=c.PackageCount;j.Notes=c.Notes;
                }else if(c.Action=="Cancel"){
                    if(j!.State is not ("Offered" or "Accepted"))return new(409,"A picked-up shipment cannot be reassigned or cancelled here.");j.State="Cancelled";
                }else if(c.Action=="Close"){
                    if(!CarrierPolicy.Private(j!.State)||o.Status!=OrderStatus.Delivered)return new(409,"Confirm the delivered order before closing this dispatch.");j.State="Closed";
                }else return new(400,"Unknown dispatch action.");
            }else{
                if(c.Action=="Apply"||c.Action=="WithdrawBid"){
                    if(j!.Mode!="Open"||j.State!="Offered"||!CarrierPolicy.Ready(o.Status.ToString()))return new(409,"This carrier offer is no longer available.");
                    var bid=bids.SingleOrDefault(b=>b.CarrierId==carrier);
                    if(c.Action=="Apply"){
                        if(bid is not null&&!bid.Withdrawn)return new(409,"You already applied to this shipment.");
                        if(bid is null){bid=new(){JobId=j.Id,CarrierId=carrier,Cycle=j.Cycle};db.CarrierBids.Add(bid);}bid.Fee=c.Fee;bid.Withdrawn=false;
                    }else{if(bid is null||bid.Withdrawn)return new(409,"This carrier offer is no longer available.");bid.Withdrawn=true;}
                }else if(c.Action is "Accept" or "Decline"){
                    if(j!.Mode!="Direct"||j.State!="Offered"||j.InvitedCarrierId!=carrier||!CarrierPolicy.Ready(o.Status.ToString()))return new(409,"This carrier offer is no longer available.");
                    j.State=c.Action=="Accept"?"Accepted":"Cancelled";if(c.Action=="Accept")j.AssignedCarrierId=carrier;
                }else{
                    if(j!.AssignedCarrierId!=carrier||o.Status!=OrderStatus.Shipped)return new(409,"Only the assigned company can report a shipped order.");
                    if(c.Action=="Pickup"&&j.State=="Accepted")j.State="PickedUp";
                    else if(c.Action=="ReportDelivered"&&j.State is "PickedUp" or "Failed")j.State="ReportedDelivered";
                    else if(c.Action=="ReportFailed"&&j.State is "PickedUp" or "Failed")j.State="Failed";
                    else return new(409,"Invalid dispatch transition.");
                }
            }
            j!.Version++;db.CarrierJobEvents.Add(new(){JobId=j.Id,Action=c.Action,Actor=actor,Notes=c.Notes,RequestKey=c.RequestKey,RequestHash=hash,CreatedAtUtc=DateTime.UtcNow});
            await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new(200,"",new{j.Id,j.Version,j.State});
        }catch(Exception ex)when(Conflict(ex)){return new(409,"Shipment changed. Refresh and try again.");}
    }
    private static bool Conflict(Exception e){for(Exception? x=e;x is not null;x=x.InnerException)if(x is DbUpdateConcurrencyException||SqlServerSupport.Concurrency(x)||x is Microsoft.Data.Sqlite.SqliteException{SqliteErrorCode:5 or 6 or 19}||x is Npgsql.PostgresException{SqlState:"40001" or "40P01" or "23505"})return true;return false;}
}
