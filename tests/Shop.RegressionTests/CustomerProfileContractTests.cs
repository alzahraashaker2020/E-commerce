using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.Api.Security;
using Shop.DAL.Data;
using Xunit;
namespace Shop.RegressionTests;
public class CustomerProfileContractTests
{
    [Fact]public void Customer_manage_includes_view_but_not_order_return_or_financial_access(){
        Assert.Equal(new[]{"customers.manage","customers.view"},MerchantAccess.Normalize(new[]{"customers.manage"}));
        Assert.Equal(new[]{"customers.view"},MerchantPermissionFilter.Required("MerchantCustomerProfile","Get",true));
        Assert.Equal(new[]{"customers.manage"},MerchantPermissionFilter.Required("MerchantCustomerProfile","AddNote",false));
    }
    [Fact]public void Postgres_notes_migration_is_additive_and_does_not_backfill_or_modify_customer_accounts(){
        using var db=new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseNpgsql("Host=127.0.0.1;Database=offline;Username=test;Password=test").Options);
        var sql=db.GetService<IMigrator>().GenerateScript("20261117030000_CatalogImport","20261117040000_CustomerNotes",MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("CREATE TABLE IF NOT EXISTS \"CustomerNotes\"",sql);Assert.Contains("REFERENCES \"Customers\"",sql);Assert.DoesNotContain("DROP TABLE",sql);Assert.DoesNotContain("UPDATE \"Customers\"",sql);Assert.DoesNotContain("DELETE FROM",sql);
    }
}
