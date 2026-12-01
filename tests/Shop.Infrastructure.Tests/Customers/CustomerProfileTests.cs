using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Shop.Infrastructure.Customers;
using Xunit;
namespace Shop.Infrastructure.Tests.Customers;
public sealed class CustomerProfileTests:IAsyncLifetime
{
    private DbContextOptions<ShopContext> _options=null!;private int _id,_other,_product;
    public async Task InitializeAsync(){
        var builder=new DbContextOptionsBuilder<ShopContext>();if(!SqlServerTestDatabase.Configure(builder))builder.UseSqlite("Data Source="+Path.Combine(Path.GetTempPath(),"shop-customer-"+Guid.NewGuid().ToString("N")+".db"));_options=builder.Options;
        await using var db=new ShopContext(_options);await db.Database.EnsureCreatedAsync();if(db.Database.IsSqlServer())SqlServerSchema.Apply(db,true);else SqliteSchemaUpgrade.Apply(db,true);
        var c=new Customer{FullName="Customer profile test",Email="profile@example.invalid",CreatedAt=DateTime.UtcNow,PasswordHash="NEVER-EXPOSE",ExternalId="PRIVATE-ID",IsRegistered=true};var other=new Customer{FullName="Other",Email="other-profile@example.invalid",CreatedAt=DateTime.UtcNow};db.Customers.AddRange(c,other);await db.SaveChangesAsync();_id=c.Id;_other=other.Id;_product=await db.Products.Select(p=>p.Id).FirstAsync();
    }
    public Task DisposeAsync()=>Task.CompletedTask;
    private async Task<int> Order(int? customer,OrderStatus status,string currency,decimal total){
        await using var db=new ShopContext(_options);var order=new Order{CustomerId=customer,GuestEmail="profile@example.invalid",OrderNumber="PROFILE-"+Guid.NewGuid().ToString("N"),Status=status,CurrencyCode=currency,Total=total,Subtotal=total,PlacedAt=DateTime.UtcNow,Items=new List<OrderItem>{new(){ProductId=_product,ProductNameSnapshot="Historical product",Quantity=2,UnitPrice=total/2,LineTotal=total}}};db.Orders.Add(order);await db.SaveChangesAsync();return order.Id;
    }
    [Fact] public async Task Empty_profile_is_safe_and_permission_flags_do_not_leak_orders(){
        await using var db=new ShopContext(_options);var service=new CustomerProfileService(db);
        var empty=await service.Profile(_id,true,true,true);Assert.NotNull(empty);Assert.Equal(0,empty!.Purchases!.OrderCount);Assert.Null(empty.Purchases.LastOrderAt);Assert.Empty(empty.Purchases.Currencies);
        var restricted=await service.Profile(_id,false,false,false);Assert.Null(restricted!.Purchases);Assert.False(restricted.CanViewOrders);Assert.False(restricted.CanViewReturns);Assert.False(restricted.CanManageNotes);
        Assert.DoesNotContain("NEVER-EXPOSE",JsonSerializer.Serialize(empty));Assert.DoesNotContain("PRIVATE-ID",JsonSerializer.Serialize(empty));Assert.Null(await service.Profile(int.MaxValue,true,true,true));
    }
    [Fact] public async Task Purchase_totals_and_paging_match_only_customer_id_and_never_mix_currencies(){
        await Order(_id,OrderStatus.Delivered,"EGP",100);await Order(_id,OrderStatus.Delivered,"USD",50);await Order(_id,OrderStatus.Pending,"EGP",500);await Order(_id,OrderStatus.Cancelled,"EGP",700);
        await Order(null,OrderStatus.Delivered,"EGP",999);await Order(_other,OrderStatus.Delivered,"EGP",1000);
        await using var db=new ShopContext(_options);var service=new CustomerProfileService(db);var profile=(await service.Profile(_id,true,true,true))!;
        Assert.Equal(4,profile.Purchases!.OrderCount);Assert.Equal(100m,profile.Purchases.Currencies.Single(c=>c.CurrencyCode=="EGP").DeliveredTotal);Assert.Equal(50m,profile.Purchases.Currencies.Single(c=>c.CurrencyCode=="USD").DeliveredTotal);
        var first=await service.Orders(_id,1,2);var second=await service.Orders(_id,2,2);Assert.Equal(4,first.TotalCount);Assert.Equal(2,first.Items.Count);Assert.Empty(first.Items.Select(o=>o.Id).Intersect(second.Items.Select(o=>o.Id)));
    }
    [Fact] public async Task Returns_are_paged_and_guest_same_email_is_not_merged(){
        int linked=await Order(_id,OrderStatus.Delivered,"EGP",100),guest=await Order(null,OrderStatus.Delivered,"EGP",200);
        await using(var db=new ShopContext(_options)){
            foreach(int order in new[]{linked,guest}){
                int item=await db.OrderItems.Where(i=>i.OrderId==order).Select(i=>i.Id).SingleAsync();string id=Guid.NewGuid().ToString(),date=DateTime.UtcNow.ToString("O");
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"ReturnRequests\" (\"Id\",\"OrderId\",\"OrderItemId\",\"Quantity\",\"Reason\",\"State\",\"Restocked\",\"MaxRefund\",\"RefundAmount\",\"RefundReference\",\"Notes\",\"Version\",\"CreatedAtUtc\") VALUES ({id},{order},{item},1,{"Wrong size"},{"Completed"},1,{"50"},{"50"},{"REF"},{"Notes"},1,{date})");
            }
        }
        await using var verify=new ShopContext(_options);var returns=await new CustomerProfileService(verify).Returns(_id,1,1);Assert.Equal(1,returns.TotalCount);var row=Assert.Single(returns.Items);Assert.Equal(linked,row.OrderId);Assert.Equal(50m,row.RefundAmount);Assert.Equal("Historical product",row.ProductName);Assert.True(row.Restocked);
    }
    [Fact] public async Task Notes_are_append_only_replay_safe_and_keep_original_author(){
        Guid key=Guid.NewGuid();
        await using(var db=new ShopContext(_options)){
            var service=new CustomerProfileService(db);var first=await service.AddNote(_id,key,"  Follow up  ","staff-1","Trusted author");Assert.Equal(200,first.Status);
            var replay=await service.AddNote(_id,key,"Follow up","staff-2","Another author");Assert.Equal(first.Note,replay.Note);
            Assert.Equal(409,(await service.AddNote(_id,key,"Changed text","staff-1","Author")).Status);Assert.Equal(409,(await service.AddNote(_other,key,"Follow up","staff-1","Author")).Status);
            Assert.Equal(400,(await service.AddNote(_id,Guid.NewGuid()," ","a","a")).Status);Assert.Equal(400,(await service.AddNote(_id,Guid.NewGuid(),new string('x',2001),"a","a")).Status);Assert.Equal(404,(await service.AddNote(int.MaxValue,Guid.NewGuid(),"Note","a","a")).Status);
        }
        await using var verify=new ShopContext(_options);var notes=await new CustomerProfileService(verify).Notes(_id,1,20);Assert.Equal(1,notes.TotalCount);Assert.Equal("Trusted author",Assert.Single(notes.Items).ActorName);Assert.Empty((await new CustomerProfileService(verify).Notes(_other,1,20)).Items);
    }
}
