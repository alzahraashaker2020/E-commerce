using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.Api.Security;
using Shop.DAL.Data;
using Xunit;
namespace Shop.RegressionTests;
public class CatalogImportContractTests
{
    [Theory][InlineData(true)][InlineData(false)]
    public void Import_metadata_and_writes_require_catalog_management(bool read)=>Assert.Equal(new[]{"catalog.manage"},MerchantPermissionFilter.Required("MerchantCatalogImport",read?"Info":"Commit",read));
    [Fact] public void Postgres_import_receipt_migration_is_additive_and_does_not_touch_existing_products(){
        using var db=new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseNpgsql("Host=127.0.0.1;Database=offline;Username=test;Password=test").Options);
        var script=db.GetService<IMigrator>().GenerateScript("20261117020000_CostsAndProfitability","20261117030000_CatalogImport",MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("CREATE TABLE IF NOT EXISTS \"CatalogImportReceipts\"",script);Assert.DoesNotContain("DROP TABLE",script);Assert.DoesNotContain("UPDATE \"Products\"",script);Assert.DoesNotContain("DELETE FROM",script);
    }
}
