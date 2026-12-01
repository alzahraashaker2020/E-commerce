using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Shop.Api.Tenancy;
using Shop.Application.Orders;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Shop.Infrastructure.Orders;
using Xunit;
namespace Shop.Infrastructure.Tests.Orders;

public sealed class CarrierDispatchTests
{
    private sealed class Fixture
    {
        public DbContextOptions<PlatformContext> PlatformOptions=null!;public DbContextOptions<ShopContext> ShopOptions=null!;public IConfiguration Config=null!;
        public string A=Guid.NewGuid().ToString("N"),B=Guid.NewGuid().ToString("N");public int OrderId;
        public static async Task<Fixture> Create()
        {
            var f=new Fixture();var b=new DbContextOptionsBuilder<ShopContext>();if(!SqlServerTestDatabase.Configure(b))b.UseSqlite("Data Source="+Path.Combine(Path.GetTempPath(),"carrier-store-"+Guid.NewGuid().ToString("N")+".db"));f.ShopOptions=b.Options;
            await using(var db=new ShopContext(f.ShopOptions)){
                await db.Database.EnsureCreatedAsync();if(db.Database.IsSqlServer())SqlServerSchema.Apply(db,true);else SqliteSchemaUpgrade.Apply(db,true);
                var order=new Order{OrderNumber="CARRIER-"+Guid.NewGuid().ToString("N"),Status=OrderStatus.Confirmed,Total=100,ShippingTotal=10,PaymentMethod=PaymentMethod.Cash,StockDeducted=true,GuestName="SECRET CUSTOMER",ContactPhone="SECRET PHONE",AddressLine1="SECRET ADDRESS",City="Cairo"};
                db.Orders.Add(order);await db.SaveChangesAsync();f.OrderId=order.Id;
                f.Config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Database:Provider",db.Database.IsSqlServer()?"SqlServer":"Sqlite"},{db.Database.IsSqlServer()?"ConnectionStrings:DefaultConnection":"ConnectionStrings:SqliteConnection",db.Database.GetConnectionString()}}).Build();
            }
            f.PlatformOptions=new DbContextOptionsBuilder<PlatformContext>().UseSqlite("Data Source="+Path.Combine(Path.GetTempPath(),"carrier-platform-"+Guid.NewGuid().ToString("N")+".db")).Options;
            await using(var platform=new PlatformContext(f.PlatformOptions)){await platform.Database.EnsureCreatedAsync();platform.Stores.Add(new(){Id="store",Name="Store",Host="store.localhost",ConnectionKey="DefaultStore",State="Active"});platform.ShippingCompanies.AddRange(new(){Id=f.A,Name="A",Username="a"},new(){Id=f.B,Name="B",Username="b"});await platform.SaveChangesAsync();}return f;
        }
        public async Task<CarrierDispatchResult> Merchant(CarrierCommand c){await using var p=new PlatformContext(PlatformOptions);return await new CarrierDispatchService(p,Config,new DeploymentProfile(Config)).MerchantApply("store",OrderId,c,"owner",default);}
        public async Task<CarrierDispatchResult> Carrier(string who,string id,CarrierCommand c){await using var p=new PlatformContext(PlatformOptions);return await new CarrierDispatchService(p,Config,new DeploymentProfile(Config)).CarrierApply(who,"store",id,c,default);}
        public async Task<JsonElement> Read(string who,string id){await using var p=new PlatformContext(PlatformOptions);return JsonSerializer.SerializeToElement(await new CarrierDispatchService(p,Config,new DeploymentProfile(Config)).CarrierRead(who,"store",id,default));}
    }
    private static CarrierCommand C(int version,string action,string mode="",string carrier="",string bid="",decimal fee=20)=>new(version,Guid.NewGuid().ToString(),action,mode,carrier,fee,"Cairo","SECRET PICKUP","SECRET PHONE",1,"",bid);
    private static JsonElement Data(CarrierDispatchResult r){Assert.Equal(200,r.Status);return JsonSerializer.SerializeToElement(r.Data);}
    [Fact]
    public async Task Open_bids_are_private_and_only_one_concurrent_assignment_wins()
    {
        var f=await Fixture.Create();var open=Data(await f.Merchant(C(0,"Publish","Open")));string id=open.GetProperty("Id").GetString()!;
        Assert.DoesNotContain("SECRET",(await f.Read(f.A,id)).GetRawText());
        Data(await f.Carrier(f.A,id,C(1,"Apply",fee:30)));Data(await f.Carrier(f.B,id,C(2,"Apply",fee:20)));
        await using var db=new ShopContext(f.ShopOptions);var bids=await db.CarrierBids.Where(b=>b.JobId==id).ToListAsync();
        var commands=bids.Select(b=>C(3,"SelectBid",bid:b.Id)).ToArray();
        var outcomes=await Task.WhenAll(f.Merchant(commands[0]),f.Merchant(commands[1]));Assert.Single(outcomes,r=>r.Status==200);Assert.Single(outcomes,r=>r.Status==409);
        var j=await db.CarrierJobs.AsNoTracking().SingleAsync(j=>j.Id==id);var winner=await f.Read(j.AssignedCarrierId,id);var loser=await f.Read(j.AssignedCarrierId==f.A?f.B:f.A,id);
        Assert.NotEqual(JsonValueKind.Null,winner.GetProperty("details").ValueKind);Assert.Equal(JsonValueKind.Null,loser.GetProperty("details").ValueKind);
        Assert.Single(loser.GetProperty("bids").EnumerateArray());
    }
    [Fact]
    public async Task Direct_invitation_replay_and_cancel_revoke_private_access_without_order_changes()
    {
        var f=await Fixture.Create();var publish=C(0,"Publish","Direct",f.A);var d=Data(await f.Merchant(publish));string id=d.GetProperty("Id").GetString()!;
        Assert.Equal(JsonValueKind.Null,(await f.Read(f.B,id)).ValueKind);
        var accept=C(1,"Accept");Data(await f.Carrier(f.A,id,accept));var replay=Data(await f.Carrier(f.A,id,accept));Assert.Equal(2,replay.GetProperty("Version").GetInt32());
        Assert.Contains("SECRET",(await f.Read(f.A,id)).GetRawText());Data(await f.Merchant(C(2,"Cancel")));
        Assert.DoesNotContain("SECRET",(await f.Read(f.A,id)).GetRawText());
        await using var db=new ShopContext(f.ShopOptions);var o=(await db.Orders.FindAsync(f.OrderId))!;Assert.Equal(OrderStatus.Confirmed,o.Status);Assert.Equal(100,o.Total);Assert.True(o.StockDeducted);Assert.Empty(await db.OrderShippingEvents.ToListAsync());
    }
    [Fact]
    public async Task Carrier_report_does_not_confirm_order_or_create_cash_and_close_removes_contacts()
    {
        var f=await Fixture.Create();var publish=Data(await f.Merchant(C(0,"Publish","Direct",f.A)));string id=publish.GetProperty("Id").GetString()!;
        Data(await f.Carrier(f.A,id,C(1,"Accept")));Assert.Equal(409,(await f.Carrier(f.A,id,C(2,"Pickup"))).Status);
        await using(var db=new ShopContext(f.ShopOptions)){var o=(await db.Orders.FindAsync(f.OrderId))!;o.Status=OrderStatus.Shipped;await db.SaveChangesAsync();}
        Data(await f.Carrier(f.A,id,C(2,"Pickup")));Data(await f.Carrier(f.A,id,C(3,"ReportDelivered")));
        Assert.Equal(409,(await f.Merchant(C(4,"Close"))).Status);
        await using(var db=new ShopContext(f.ShopOptions)){var o=(await db.Orders.FindAsync(f.OrderId))!;Assert.Equal(OrderStatus.Shipped,o.Status);Assert.Empty(await db.OrderShippingEvents.ToListAsync());o.Status=OrderStatus.Delivered;await db.SaveChangesAsync();}
        Data(await f.Merchant(C(4,"Close")));Assert.DoesNotContain("SECRET",(await f.Read(f.A,id)).GetRawText());
    }
    [Fact]
    public async Task Order_cancellation_hides_contacts_and_merchant_can_close_an_independently_confirmed_delivery()
    {
        var f=await Fixture.Create();var publish=Data(await f.Merchant(C(0,"Publish","Direct",f.A)));string id=publish.GetProperty("Id").GetString()!;
        Data(await f.Carrier(f.A,id,C(1,"Accept")));
        await using(var db=new ShopContext(f.ShopOptions)){var o=(await db.Orders.FindAsync(f.OrderId))!;o.Status=OrderStatus.Cancelled;await db.SaveChangesAsync();}
        Assert.DoesNotContain("SECRET",(await f.Read(f.A,id)).GetRawText());
        Assert.Equal(409,(await f.Carrier(f.A,id,C(2,"Pickup"))).Status);
        // A separate scenario: merchant-confirmed delivery does not depend on an optional carrier report.
        var other=await Fixture.Create();var p=Data(await other.Merchant(C(0,"Publish","Direct",other.A)));string otherId=p.GetProperty("Id").GetString()!;
        Data(await other.Carrier(other.A,otherId,C(1,"Accept")));
        await using(var db=new ShopContext(other.ShopOptions)){var o=(await db.Orders.FindAsync(other.OrderId))!;o.Status=OrderStatus.Delivered;await db.SaveChangesAsync();}
        Data(await other.Merchant(C(2,"Close")));Assert.DoesNotContain("SECRET",(await other.Read(other.A,otherId)).GetRawText());
    }
    [Fact]
    public async Task Unpublished_ready_order_is_sanitized_read_only_and_interest_requires_merchant_preparation()
    {
        var f=await Fixture.Create();JsonElement board;
        await using(var p=new PlatformContext(f.PlatformOptions))board=JsonSerializer.SerializeToElement(await new CarrierDispatchService(p,f.Config,new DeploymentProfile(f.Config)).Opportunities(f.A,null,1,default,"opportunities","Cairo"));
        string synthetic="order-"+f.OrderId;var opportunity=Assert.Single(board.GetProperty("items").EnumerateArray(),x=>x.GetProperty("Id").GetString()==synthetic);
        Assert.Equal(JsonValueKind.Null,opportunity.GetProperty("details").ValueKind);Assert.Equal(JsonValueKind.Null,opportunity.GetProperty("packageCount").ValueKind);
        Assert.DoesNotContain("SECRET",board.GetRawText());
        await using(var db=new ShopContext(f.ShopOptions)){Assert.Empty(await db.CarrierJobs.ToListAsync());Assert.Empty(await db.CarrierBids.ToListAsync());}
        var apply=C(0,"Apply",fee:17);var applied=Data(await f.Carrier(f.A,synthetic,apply));string job=applied.GetProperty("Id").GetString()!;
        var retry=Data(await f.Carrier(f.A,synthetic,apply));Assert.Equal(1,retry.GetProperty("Version").GetInt32());
        string bid;await using(var db=new ShopContext(f.ShopOptions)){Assert.Single(await db.CarrierJobs.ToListAsync());bid=(await db.CarrierBids.SingleAsync()).Id;}
        Assert.Equal(409,(await f.Merchant(C(1,"SelectBid",bid:bid))).Status);
        Data(await f.Merchant(C(1,"Prepare")));Data(await f.Merchant(C(2,"SelectBid",bid:bid)));
        Assert.Contains("SECRET",(await f.Read(f.A,job)).GetRawText());
        await using(var p=new PlatformContext(f.PlatformOptions)){
            var active=JsonSerializer.SerializeToElement(await new CarrierDispatchService(p,f.Config,new DeploymentProfile(f.Config)).Opportunities(f.A,null,1,default,"active"));
            Assert.Equal(1,active.GetProperty("dashboard").GetProperty("active").GetInt32());
            Assert.Single(active.GetProperty("items").EnumerateArray(),x=>x.GetProperty("Id").GetString()==job);
        }
    }
    [Fact]
    public async Task Automatic_discovery_excludes_manual_assignments_and_rechecks_order_before_interest()
    {
        var f=await Fixture.Create();string synthetic="order-"+f.OrderId;
        await using(var db=new ShopContext(f.ShopOptions)){db.OrderShipments.Add(new(){OrderId=f.OrderId,CarrierName="Already assigned manually",Version=1});await db.SaveChangesAsync();}
        await using(var p=new PlatformContext(f.PlatformOptions)){
            var board=JsonSerializer.SerializeToElement(await new CarrierDispatchService(p,f.Config,new DeploymentProfile(f.Config)).Opportunities(f.A,null,1,default));
            Assert.DoesNotContain(board.GetProperty("items").EnumerateArray(),x=>x.GetProperty("Id").GetString()==synthetic);
        }
        Assert.Equal(409,(await f.Carrier(f.A,synthetic,C(0,"Apply"))).Status);
        await using(var db=new ShopContext(f.ShopOptions)){db.OrderShipments.Remove((await db.OrderShipments.FindAsync(f.OrderId))!);var o=(await db.Orders.FindAsync(f.OrderId))!;o.Status=OrderStatus.Cancelled;await db.SaveChangesAsync();}
        Assert.Equal(409,(await f.Carrier(f.A,synthetic,C(0,"Apply"))).Status);
        await using(var db=new ShopContext(f.ShopOptions)){Assert.Empty(await db.CarrierJobs.ToListAsync());Assert.Empty(await db.CarrierBids.ToListAsync());}
    }
    [Fact]
    public async Task Simultaneous_first_interest_creates_only_one_dispatch()
    {
        var f=await Fixture.Create();string synthetic="order-"+f.OrderId;
        var results=await Task.WhenAll(f.Carrier(f.A,synthetic,C(0,"Apply")),f.Carrier(f.B,synthetic,C(0,"Apply")));
        Assert.Single(results,r=>r.Status==200);Assert.Single(results,r=>r.Status==409);
        await using var db=new ShopContext(f.ShopOptions);Assert.Single(await db.CarrierJobs.ToListAsync());Assert.Single(await db.CarrierBids.ToListAsync());
    }
}
