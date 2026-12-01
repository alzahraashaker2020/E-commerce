using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Adapters;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Xunit;

namespace Shop.RegressionTests;

public sealed class MerchantOrderDetailsTests
{
    [Fact]
    public async Task Details_keep_purchase_snapshots_use_variant_image_and_do_not_write()
    {
        await using var connection=new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        await using var db=new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var p=await db.Products.Include(x=>x.Variants).FirstAsync(x=>x.HasVariants && x.Variants.Any());
        var variant=p.Variants.First(); variant.ImageUrl="/uploads/test/variant.jpg"; variant.ImageUrls=new();
        var order=new Order{OrderNumber="DETAIL-TEST",GuestName="Buyer",GuestEmail="buyer@example.invalid",ContactPhone="01000000000",
            PlacedAt=DateTime.UtcNow,AddressLine1="Snapshot address",Subtotal=24,Total=29,ShippingTotal=5,
            Items=new List<OrderItem>{new(){ProductId=p.Id,VariantId=variant.Id,ProductNameSnapshot="Purchased name",SizeSnapshot="Purchased size",ColorSnapshot="Purchased color",Quantity=2,UnitPrice=12,LineTotal=24}}};
        db.Orders.Add(order);await db.SaveChangesAsync();
        p.Name="Renamed after purchase";variant.Price=999;await db.SaveChangesAsync();db.ChangeTracker.Clear();
        var reader=new MerchantOrderDetailsReader(db);var details=await reader.ReadAsync(order.Id,default);
        Assert.NotNull(details);var line=Assert.Single(details!.Items);
        Assert.Equal("Purchased name",line.Name);Assert.Equal("Purchased size",line.Size);Assert.Equal("Purchased color",line.Color);
        Assert.Equal(12,line.UnitPrice);Assert.Equal(24,line.LineTotal);Assert.Equal("/uploads/test/variant.jpg",line.ImageUrl);
        Assert.Equal("Snapshot address",details.AddressLine1);Assert.Equal(29,details.Total);Assert.Empty(details.History);
        Assert.Equal(DateTimeKind.Utc,details.PlacedAt.Kind);Assert.Empty(db.ChangeTracker.Entries());
        Assert.Null(await reader.ReadAsync(int.MaxValue,default));
    }
}
