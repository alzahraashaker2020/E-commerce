using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.Api.Security;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Xunit;
namespace Shop.RegressionTests;
public sealed class CostContractTests
{
    [Fact] public void Sensitive_entity_fields_are_not_accidentally_serialized()
    {
        foreach(var value in new object[]{new Product{UnitCost=37,CostCurrencyCode="EGP",CostVersion=7},new ProductVariant{UnitCost=37,CostCurrencyCode="EGP",CostVersion=7},new OrderItem{UnitCostSnapshot=37,CostCurrencySnapshot="EGP",CostCapturedAtUtc=DateTime.UtcNow}}){
            string json=JsonSerializer.Serialize(value);Assert.DoesNotContain("UnitCost",json);Assert.DoesNotContain("CostCurrency",json);Assert.DoesNotContain("CostVersion",json);Assert.DoesNotContain("CostCapturedAtUtc",json);
        }
    }
    [Fact] public void Cost_permissions_are_independent_of_catalog_and_legacy_reports()
    {
        var generic=MerchantAccess.Normalize(new[]{"catalog.manage","reports.view","orders.manage"});
        Assert.DoesNotContain("costs.view",generic);Assert.DoesNotContain("costs.manage",generic);Assert.DoesNotContain("profitability.view",generic);
        Assert.Equal(new[]{"costs.manage","costs.view"},MerchantAccess.Normalize(new[]{"costs.manage"}));
        Assert.Equal(new[]{"profitability.view"},MerchantAccess.Normalize(new[]{"profitability.view"}));
    }
    [Fact] public void Postgres_cost_migration_is_additive_nullable_and_has_no_backfill()
    {
        using var db=new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseNpgsql("Host=127.0.0.1;Database=offline_only;Username=test;Password=test").Options);
        var script=db.GetService<IMigrator>().GenerateScript("20261117010000_InventoryMovements","20261117020000_CostsAndProfitability",MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("ADD COLUMN IF NOT EXISTS \"UnitCost\" decimal(18,2) NULL",script);Assert.Contains("\"CostCapturedAtUtc\" timestamp with time zone NULL",script);
        Assert.DoesNotContain("DROP TABLE",script);Assert.DoesNotContain("UPDATE \"OrderItems\"",script);Assert.DoesNotContain("DELETE FROM",script);
    }
}
