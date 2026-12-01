using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Shop.DAL.Data;
using Shop.DAL.Models;
namespace Shop.Infrastructure.Customers;

public sealed record CustomerDetails(int Id,string FullName,string Email,string? Phone,bool MarketingConsent,bool IsRegistered,DateTime CreatedAt);
public sealed record CurrencyPurchases(string CurrencyCode,int DeliveredOrders,decimal DeliveredTotal);
public sealed record CustomerPurchases(int OrderCount,DateTime? LastOrderAt,IReadOnlyList<CurrencyPurchases> Currencies);
public sealed record CustomerProfile(CustomerDetails Customer,CustomerPurchases? Purchases,bool CanViewOrders,bool CanViewReturns,bool CanManageNotes);
public sealed record ProfilePage<T>(IReadOnlyList<T> Items,int TotalCount,int Page,int PageSize);
public sealed record CustomerOrder(int Id,string OrderNumber,string Status,string Behavior,decimal Total,string CurrencyCode,string PaymentMethod,string PaymentStatus,DateTime PlacedAt);
public sealed record CustomerReturn(string Id,int OrderId,string OrderNumber,string ProductName,int Quantity,string State,bool Restocked,decimal RefundAmount,string CurrencyCode,DateTime CreatedAtUtc);
public sealed record CustomerNoteView(string Id,string Text,string ActorName,DateTime CreatedAtUtc);
public sealed record NoteOutcome(int Status,string Message,CustomerNoteView? Note=null);

public sealed class CustomerProfileService
{
    private readonly ShopContext _db;public CustomerProfileService(ShopContext db)=>_db=db;
    private static DateTime Utc(DateTime date)=>DateTime.SpecifyKind(date,DateTimeKind.Utc);
    public Task<bool> Exists(int id,CancellationToken ct=default)=>_db.Customers.AnyAsync(c=>c.Id==id,ct);
    public async Task<CustomerProfile?> Profile(int id,bool orders,bool returns,bool manage,CancellationToken ct=default){
        var c=await _db.Customers.AsNoTracking().Where(c=>c.Id==id).Select(c=>new CustomerDetails(c.Id,c.FullName,c.Email,c.Phone,c.MarketingConsent,c.IsRegistered,c.CreatedAt)).SingleOrDefaultAsync(ct);
        if(c is null)return null;CustomerPurchases? purchases=null;
        if(orders){
            var query=_db.Orders.AsNoTracking().Where(o=>o.CustomerId==id);
            int count=await query.CountAsync(ct);var last=await query.MaxAsync(o=>(DateTime?)o.PlacedAt,ct);
            var delivered=await query.Where(o=>o.Status==OrderStatus.Delivered).Select(o=>new{o.CurrencyCode,o.Total}).ToListAsync(ct);
            purchases=new(count,last.HasValue?Utc(last.Value):null,delivered.GroupBy(o=>o.CurrencyCode).OrderBy(g=>g.Key).Select(g=>new CurrencyPurchases(g.Key,g.Count(),g.Sum(o=>o.Total))).ToList());
        }
        return new(c with{CreatedAt=Utc(c.CreatedAt)},purchases,orders,returns,manage);
    }
    public async Task<ProfilePage<CustomerOrder>> Orders(int id,int page,int size,CancellationToken ct=default){
        var query=_db.Orders.AsNoTracking().Where(o=>o.CustomerId==id);int count=await query.CountAsync(ct);
        var rows=await query.OrderByDescending(o=>o.PlacedAt).ThenByDescending(o=>o.Id).Skip((page-1)*size).Take(size)
            .Select(o=>new CustomerOrder(o.Id,o.OrderNumber,o.StatusDefinition!=null?o.StatusDefinition.Name:o.Status.ToString(),o.Status.ToString(),o.Total,o.CurrencyCode,o.PaymentMethod.ToString(),o.PaymentStatus.ToString(),o.PlacedAt)).ToListAsync(ct);
        return new(rows.Select(o=>o with{PlacedAt=Utc(o.PlacedAt)}).ToList(),count,page,size);
    }
    public async Task<ProfilePage<CustomerReturn>> Returns(int id,int page,int size,CancellationToken ct=default){
        await _db.Database.OpenConnectionAsync(ct);
        try{
            using var cmd=_db.Database.GetDbConnection().CreateCommand();
            string from=" FROM \"ReturnRequests\" r JOIN \"Orders\" o ON o.\"Id\"=r.\"OrderId\" JOIN \"OrderItems\" i ON i.\"Id\"=r.\"OrderItemId\" WHERE o.\"CustomerId\"=@id";
            void Param(string name,object value){var p=cmd.CreateParameter();p.ParameterName=name;p.Value=value;cmd.Parameters.Add(p);}
            Param("id",id);cmd.CommandText="SELECT COUNT(*)"+from;int count=Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
            Param("skip",(page-1)*size);Param("take",size);
            cmd.CommandText="SELECT r.\"Id\",o.\"Id\",o.\"OrderNumber\",i.\"ProductNameSnapshot\",r.\"Quantity\",r.\"State\",r.\"Restocked\",r.\"RefundAmount\",o.\"CurrencyCode\",r.\"CreatedAtUtc\""+from+" ORDER BY r.\"CreatedAtUtc\" DESC,r.\"Id\" DESC"+(_db.Database.IsSqlServer()?" OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY":" LIMIT @take OFFSET @skip");
            using var reader=await cmd.ExecuteReaderAsync(ct);var rows=new List<CustomerReturn>();
            while(await reader.ReadAsync(ct))rows.Add(new(reader.GetString(0),reader.GetInt32(1),reader.GetString(2),reader.GetString(3),reader.GetInt32(4),reader.GetString(5),reader.GetInt32(6)==1,decimal.Parse(reader.GetString(7),CultureInfo.InvariantCulture),reader.GetString(8),DateTime.Parse(reader.GetString(9),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal)));
            return new(rows,count,page,size);
        }finally{await _db.Database.CloseConnectionAsync();}
    }
    public async Task<ProfilePage<CustomerNoteView>> Notes(int id,int page,int size,CancellationToken ct=default){
        var query=_db.CustomerNotes.AsNoTracking().Where(n=>n.CustomerId==id);int count=await query.CountAsync(ct);
        var rows=await query.OrderByDescending(n=>n.CreatedAtUtc).ThenByDescending(n=>n.Id).Skip((page-1)*size).Take(size).Select(n=>new CustomerNoteView(n.Id,n.Text,n.ActorName,n.CreatedAtUtc)).ToListAsync(ct);
        return new(rows.Select(n=>n with{CreatedAtUtc=Utc(n.CreatedAtUtc)}).ToList(),count,page,size);
    }
    public async Task<NoteOutcome> AddNote(int customer,Guid key,string text,string actorId,string actorName,CancellationToken ct=default){
        text=text.Trim();if(key==Guid.Empty||text.Length is <1 or >2000)return new(400,"Enter a note between 1 and 2000 characters and a valid request key.");
        if(!await Exists(customer,ct))return new(404,"Customer not found.");
        string id=key.ToString();var old=await _db.CustomerNotes.AsNoTracking().SingleOrDefaultAsync(n=>n.Id==id,ct);
        if(old is not null)return old.CustomerId==customer&&old.Text==text?new(200,"",new(old.Id,old.Text,old.ActorName,Utc(old.CreatedAtUtc))):new(409,"This note key was already used. Refresh before adding another note.");
        var note=new CustomerNote{Id=id,CustomerId=customer,Text=text,ActorId=actorId,ActorName=actorName,CreatedAtUtc=DateTime.UtcNow};_db.CustomerNotes.Add(note);
        try{await _db.SaveChangesAsync(ct);return new(200,"",new(note.Id,note.Text,note.ActorName,note.CreatedAtUtc));}
        catch(DbUpdateException){return new(409,"The note could not be confirmed. Retry with the same text and request key.");}
    }
}
