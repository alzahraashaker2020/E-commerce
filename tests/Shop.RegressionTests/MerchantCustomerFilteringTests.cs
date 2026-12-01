using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Adapters;
using Shop.Api.Controllers.Merchant;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Xunit;

namespace Shop.RegressionTests;

public sealed class MerchantCustomerFilteringTests
{
    [Fact]
    public async Task Search_and_consent_filter_before_counting_and_paging_without_writing()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        await using var db = new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        db.Customers.AddRange(Enumerable.Range(1, 3).Select(i => new Customer { FullName = "Browse Buyer " + i,
            Email = $"browse-{i}@example.invalid", Phone = "01999999998", MarketingConsent = i == 1 }));
        await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        var query = MerchantCustomerListFilter.Apply(db.Customers.AsNoTracking(), "BROWSE-", false);
        Assert.Equal(2, await query.CountAsync()); Assert.Single(await query.OrderBy(c => c.Id).Skip(1).Take(1).ToListAsync());
        Assert.Equal(3, await MerchantCustomerListFilter.Apply(db.Customers.AsNoTracking(), "01999999998", null).CountAsync());
        Assert.Single(await MerchantCustomerListFilter.Apply(db.Customers.AsNoTracking(), "Browse Buyer", true).ToListAsync());
        Assert.Empty(await MerchantCustomerListFilter.Apply(db.Customers.AsNoTracking(), "browse-%", null).ToListAsync());
        Assert.Empty(db.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Excessive_search_is_rejected_before_accessing_customer_data()
    {
        var controller = new MerchantCustomersController(null!, null!);
        Assert.IsType<BadRequestObjectResult>((await controller.GetCustomers(search: new string('x', 101))).Result);
    }
}
