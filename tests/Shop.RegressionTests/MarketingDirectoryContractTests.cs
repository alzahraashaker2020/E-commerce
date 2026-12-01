using Microsoft.EntityFrameworkCore;using Microsoft.EntityFrameworkCore.Infrastructure;using Microsoft.EntityFrameworkCore.Migrations;using Shop.Api.Security;using Shop.DAL.Data;using Xunit;
namespace Shop.RegressionTests;
public class MarketingDirectoryContractTests{
 [Fact]public void Marketing_permission_does_not_grant_customers_or_discount_management(){Assert.Equal(new[]{"marketing.manage"},MerchantAccess.Normalize(new[]{"marketing.manage"}));Assert.Equal(new[]{"marketing.manage"},MerchantPermissionFilter.Required("MerchantMarketing","Audience",true));}
 [Fact]public void Marketing_migration_only_adds_its_workspace(){using var db=new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseNpgsql("Host=127.0.0.1;Database=offline;Username=test;Password=test").Options);string sql=db.GetService<IMigrator>().GenerateScript("20261117040000_CustomerNotes","20261117050000_MarketingWorkspace",MigrationsSqlGenerationOptions.Idempotent);Assert.Contains("CREATE TABLE IF NOT EXISTS \"MarketingWorkspace\"",sql);Assert.DoesNotContain("UPDATE \"Customers\"",sql);Assert.DoesNotContain("DROP TABLE",sql);}
}
