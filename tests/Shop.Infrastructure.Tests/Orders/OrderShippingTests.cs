using Microsoft.EntityFrameworkCore;
using Shop.Application.Orders;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Shop.Infrastructure.Orders;
using Xunit;
namespace Shop.Infrastructure.Tests.Orders;

public sealed class OrderShippingTests
{
    private static DbContextOptions<ShopContext> Options()
    {
        var b=new DbContextOptionsBuilder<ShopContext>();
        if(!SqlServerTestDatabase.Configure(b))b.UseSqlite("Data Source="+Path.Combine(Path.GetTempPath(),"shipping-"+Guid.NewGuid().ToString("N")+".db"));
        return b.Options;
    }
    private static async Task<int> Seed(DbContextOptions<ShopContext> options,OrderStatus status=OrderStatus.Delivered,PaymentMethod payment=PaymentMethod.Cash)
    {
        await using var db=new ShopContext(options);await db.Database.EnsureCreatedAsync();
        if(db.Database.IsSqlServer())SqlServerSchema.Apply(db,true);else SqliteSchemaUpgrade.Apply(db,true);
        var o=new Order{OrderNumber="SHIP-"+Guid.NewGuid().ToString("N"),Total=100,Subtotal=90,ShippingTotal=10,CurrencyCode="EGP",Status=status,PaymentMethod=payment,StockDeducted=true,PlacedAt=DateTime.UtcNow};
        db.Orders.Add(o);await db.SaveChangesAsync();return o.Id;
    }
    private static ShippingCommand Command(int version,string action,decimal amount=0,decimal fees=0,string reverse="")=>
        new(version,Guid.NewGuid().ToString(),action,CarrierName:"Test carrier",TrackingNumber:"TRACK-1",ShippingCost:7,Amount:amount,Fees:fees,Reference:"Receipt-1",Notes:"Test reason",ReversesEventId:reverse);
    private static async Task<ShippingOutcome> Apply(DbContextOptions<ShopContext> options,int id,ShippingCommand command)
    {await using var db=new ShopContext(options);return await new OrderShippingService(db).ApplyAsync(id,command,"merchant-test");}
    [Fact]
    public async Task Partial_collection_remittance_direct_replay_and_reversals_reconcile_without_changing_order()
    {
        var options=Options();int id=await Seed(options);
        var shipping=await Apply(options,id,Command(0,"Shipment"));Assert.Equal(200,shipping.Status);Assert.Equal(7,shipping.Data!.ShippingCost);
        var collect=Command(1,"Collect",60);var a=await Apply(options,id,collect);Assert.Equal(200,a.Status);
        var repeat=await Apply(options,id,collect);Assert.Equal(2,repeat.Data!.Version);Assert.Equal(60,repeat.Data.Collected);
        Assert.Equal(409,(await Apply(options,id,collect with{Amount=20})).Status);
        Assert.Equal(400,(await Apply(options,id,Command(2,"Collect",41))).Status);
        var remitted=await Apply(options,id,Command(2,"Remit",50,5));Assert.Equal(45,remitted.Data!.NetReceived);Assert.Equal(10,remitted.Data.CarrierOutstanding);
        var originalCollection=remitted.Data.Events.Single(e=>e.Kind=="Collect").Id;
        Assert.Equal(409,(await Apply(options,id,Command(3,"Reverse",reverse:originalCollection))).Status);
        var direct=await Apply(options,id,Command(3,"Direct",40));Assert.Equal(0,direct.Data!.CustomerOutstanding);Assert.Equal(85,direct.Data.NetReceived);
        var remitId=direct.Data.Events.Single(e=>e.Kind=="Remit").Id;
        var reversed=await Apply(options,id,Command(4,"Reverse",reverse:remitId));Assert.Equal(40,reversed.Data!.NetReceived);Assert.Equal(0,reversed.Data.Fees);
        Assert.Equal(409,(await Apply(options,id,Command(5,"Reverse",reverse:remitId))).Status);
        var reversedCollection=await Apply(options,id,Command(5,"Reverse",reverse:originalCollection));Assert.Equal(60,reversedCollection.Data!.CustomerOutstanding);Assert.Equal(0,reversedCollection.Data.CarrierOutstanding);
        await using var db=new ShopContext(options);var o=(await db.Orders.FindAsync(id))!;
        Assert.Equal(100,o.Total);Assert.Equal(10,o.ShippingTotal);Assert.Equal(OrderStatus.Delivered,o.Status);Assert.True(o.StockDeducted);Assert.Equal(PaymentStatus.Pending,o.PaymentStatus);
        var page=await new OrderShippingService(db).CollectionsAsync(1,20,"EGP",null,default);Assert.Contains(page.Items,x=>x.Id==id && x.NetReceived==40);
    }
    [Theory]
    [InlineData(OrderStatus.Pending,PaymentMethod.Cash)]
    [InlineData(OrderStatus.Shipped,PaymentMethod.Cash)]
    [InlineData(OrderStatus.Delivered,PaymentMethod.Card)]
    public async Task Non_delivered_or_non_cash_cannot_collect(OrderStatus status,PaymentMethod payment)
    {
        var options=Options();int id=await Seed(options,status,payment);
        Assert.Equal(400,(await Apply(options,id,Command(0,"Collect",10))).Status);
        await using var db=new ShopContext(options);Assert.Empty(await db.OrderShippingEvents.Where(e=>e.OrderId==id).ToListAsync());
    }
    [Fact]
    public async Task Failure_reason_and_version_are_enforced_and_stock_stays_unchanged()
    {
        var options=Options();int id=await Seed(options,OrderStatus.Shipped);
        Assert.Equal(400,(await Apply(options,id,Command(0,"DeliveryFailed") with{Notes=""})).Status);
        var failure=await Apply(options,id,Command(0,"DeliveryFailed"));Assert.Equal(200,failure.Status);
        Assert.Equal(409,(await Apply(options,id,Command(0,"Shipment"))).Status);
        await using var db=new ShopContext(options);var o=(await db.Orders.FindAsync(id))!;
        Assert.Equal(OrderStatus.Shipped,o.Status);Assert.True(o.StockDeducted);Assert.Single(failure.Data!.Events);
    }
    [Fact]
    public async Task Concurrent_writers_cannot_overcollect()
    {
        var options=Options();int id=await Seed(options);
        Assert.Equal(200,(await Apply(options,id,Command(0,"Shipment"))).Status);
        var outcomes=await Task.WhenAll(Apply(options,id,Command(1,"Collect",80)),Apply(options,id,Command(1,"Collect",80)));
        Assert.Single(outcomes,x=>x.Status==200);Assert.Single(outcomes,x=>x.Status==409);
        await using var db=new ShopContext(options);var view=await new OrderShippingService(db).ReadAsync(id);
        Assert.Equal(80,view!.Collected);Assert.Equal(20,view.CustomerOutstanding);
    }
    [Fact]
    public async Task Upgrade_previous_schema_preserves_existing_orders()
    {
        var options=Options();int id=await Seed(options);
        await using var db=new ShopContext(options);
        await db.Database.ExecuteSqlRawAsync("DROP TABLE OrderShippingEvents; DROP TABLE OrderShipments;");
        if(db.Database.IsSqlServer())
        {await db.Database.ExecuteSqlRawAsync("UPDATE __SqlServerSchema SET Version=2 WHERE Id=1");SqlServerSchema.Apply(db);SqlServerSchema.Apply(db);}
        else
        {await db.Database.ExecuteSqlRawAsync("DELETE FROM \"__ShopSchemaVersions\" WHERE \"Version\">=11");SqliteSchemaUpgrade.Apply(db);SqliteSchemaUpgrade.Apply(db);}
        Assert.Equal(100,(await db.Orders.FindAsync(id))!.Total);Assert.Empty(await db.OrderShippingEvents.ToListAsync());
        Assert.Equal(0,(await new OrderShippingService(db).ReadAsync(id))!.Version);
    }
}
