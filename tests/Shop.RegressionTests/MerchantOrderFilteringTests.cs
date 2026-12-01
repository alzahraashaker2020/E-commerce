using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Adapters;
using Shop.Api.Controllers.Merchant;
using Shop.BLL.Response_VM;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Xunit;

namespace Shop.RegressionTests;

public sealed class MerchantOrderFilteringTests
{
    [Fact]
    public async Task Invalid_filters_are_rejected_before_reading_orders()
    {
        var controller = new MerchantOrdersController(null!, null!, null!);
        Assert.IsType<BadRequestObjectResult>((await controller.GetOrders(search: new string('x', 101))).Result);
        Assert.IsType<BadRequestObjectResult>((await controller.GetOrders(statusId: 0)).Result);
        Assert.IsType<BadRequestObjectResult>((await controller.GetOrders(paymentStatus: (PaymentStatus)99)).Result);
        Assert.IsType<BadRequestObjectResult>((await controller.GetOrders(fromDate: new DateTime(2026, 11, 18), toDate: new DateTime(2026, 11, 17))).Result);
        Assert.IsType<BadRequestObjectResult>((await controller.GetOrders(toDate: DateTime.MaxValue)).Result);
    }

    [Fact]
    public async Task Filters_execute_in_database_before_paging_and_include_the_entire_last_day()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        await using var db = new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var status = await db.OrderStatusDefinitions.FirstAsync();
        var buyer = new Customer { FullName = "Filter Registered Buyer", Email = "registered@filter.invalid" };
        var start = new DateTime(2026, 11, 17, 0, 0, 0, DateTimeKind.Utc);
        var orders = Enumerable.Range(1, 3).Select(i => new Order {
            OrderNumber = "FILTER-" + i, GuestName = "Filter Guest", GuestEmail = "guest@filter.invalid",
            ContactPhone = "01999999999", PlacedAt = start.AddDays(i - 1).AddHours(23),
            PaymentStatus = i == 3 ? PaymentStatus.Pending : PaymentStatus.Paid,
            StatusDefinitionId = status.Id
        }).ToList();
        orders[1].Customer = buyer; orders[1].GuestName = null; orders[1].GuestEmail = null;
        db.Orders.AddRange(orders); await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        var query = db.Orders.AsNoTracking();
        var filtered = MerchantOrderListFilter.Apply(query, "filter-", status.Id, PaymentStatus.Paid, start, start.AddDays(1));
        Assert.Equal(2, await filtered.CountAsync());
        Assert.Single(await filtered.OrderBy(o => o.Id).Skip(1).Take(1).ToListAsync());
        Assert.Single(await MerchantOrderListFilter.Apply(query, "REGISTERED@FILTER.INVALID", null, null, null, null).ToListAsync());
        Assert.Equal(3, await MerchantOrderListFilter.Apply(query, "01999999999", null, null, null, null).CountAsync());
        Assert.Empty(await MerchantOrderListFilter.Apply(query, "FILTER-%", null, null, null, null).ToListAsync());
        Assert.Empty(db.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Setup_does_not_mark_inactive_or_empty_variants_as_stock_and_checks_shipping_currency()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        await using var db = new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        foreach (var p in await db.Products.ToListAsync()) p.IsActive = false;
        var product = await db.Products.Include(p => p.Variants).FirstAsync(p => p.HasVariants && p.Variants.Any());
        product.IsActive = true; product.StockQuantity = 999;
        foreach (var variant in product.Variants) { variant.IsActive = false; variant.StockQuantity = 50; }
        var settings = await db.StoreSettings.FirstAsync(); settings.CurrencyCode = "EGP";
        if (!await db.Currencies.AnyAsync(c => c.Code == "EGP")) db.Currencies.Add(new Currency { Code = "EGP", Name = "Pound", IsActive = true });
        foreach (var area in await db.DeliveryAreas.ToListAsync()) area.IsActive = false;
        var governorate = new Governorate { Name = "Filter Governorate", IsActive = true };
        var delivery = new DeliveryArea { Name = "Filter Area", Governorate = governorate, IsActive = true, CurrencyCode = "USD" };
        db.DeliveryAreas.Add(delivery); await db.SaveChangesAsync();
        var controller = new MerchantSetupController { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        async Task<System.Text.Json.JsonElement> Read() {
            var result = Assert.IsType<OkObjectResult>(await controller.Get(db, default));
            var envelope = Assert.IsType<ApiResponse<object>>(result.Value);
            return System.Text.Json.JsonSerializer.SerializeToElement(envelope.Data);
        }
        var before = await Read(); Assert.False(before.GetProperty("stock").GetBoolean()); Assert.False(before.GetProperty("shipping").GetBoolean());
        product.Variants.First().IsActive = true; delivery.CurrencyCode = "EGP"; await db.SaveChangesAsync();
        var after = await Read(); Assert.True(after.GetProperty("stock").GetBoolean()); Assert.True(after.GetProperty("shipping").GetBoolean());
        governorate.IsActive = false; await db.SaveChangesAsync();
        Assert.False((await Read()).GetProperty("shipping").GetBoolean());
    }
}
