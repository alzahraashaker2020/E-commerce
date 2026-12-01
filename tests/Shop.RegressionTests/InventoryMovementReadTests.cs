using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.Api.Contracts.Merchant;
using Shop.Api.Controllers.Merchant;
using Shop.Api.Security;
using Shop.BLL.Response_VM;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Shop.DAL.ViewModels;
using Xunit;
namespace Shop.RegressionTests;

public sealed class InventoryMovementReadTests
{
    [Fact]
    public async Task Read_filters_before_paging_and_keeps_snapshots_without_catalog_foreign_keys() {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        await using var db = new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseSqlite(connection).Options); await db.Database.EnsureCreatedAsync();
        var date = new DateTime(2026,11,17,23,0,0,DateTimeKind.Utc);
        for (int i=0;i<3;i++) db.InventoryMovements.Add(new() { ProductId=999999,VariantId=999999,ProductName="Deleted cotton product",VariantLabel="Small / Red",Sku="LEDGER-RED",QuantityBefore=2,Change=1,QuantityAfter=3,Kind=i==2?"Opening":"CatalogAdjustment",CreatedAtUtc=date.AddDays(i==2?1:0) });
        await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        var controller = new MerchantInventoryMovementsController { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        var result = Assert.IsType<OkObjectResult>(await controller.Get(db,page:2,pageSize:1,search:"LEDGER-RED",kind:"CatalogAdjustment",productId:999999,fromDate:date.Date,toDate:date.Date));
        var page = Assert.IsType<ApiResponse<PagedResultVM<InventoryMovementResponse>>>(result.Value).Data!;
        Assert.Equal(2,page.TotalCount); Assert.Equal(2,page.Page); var row=Assert.Single(page.Items); Assert.Equal("Deleted cotton product",row.ProductName); Assert.Equal(DateTimeKind.Utc,row.CreatedAtUtc.Kind);
        Assert.Empty(db.ChangeTracker.Entries()); Assert.Equal("no-store",controller.Response.Headers.CacheControl);
        Assert.Equal(new[]{"catalog.view"},MerchantPermissionFilter.Required("MerchantInventoryMovements","Get",true));
        Assert.Null(MerchantPermissionFilter.Required("MerchantInventoryMovements","Delete",false));
        Assert.IsType<BadRequestObjectResult>(await controller.Get(db,kind:"Fake"));
        Assert.IsType<BadRequestObjectResult>(await controller.Get(db,fromDate:date,toDate:date.AddDays(-1)));
        Assert.IsType<BadRequestObjectResult>(await controller.Get(db,toDate:DateTime.MaxValue));
    }
    [Fact]
    public void PostgreSql_ledger_migration_is_additive_and_scoped_SQL_Server_names_are_validated() {
        using var db=new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseNpgsql("Host=127.0.0.1;Database=not_opened;Username=test;Password=unused").Options);
        var script=db.GetService<IMigrator>().GenerateScript("20261117000000_MerchantStaff","20261117010000_InventoryMovements",MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("InventoryMovements",script); Assert.Contains("CK_InventoryMovements_Balance",script); Assert.DoesNotContain("DROP TABLE",script,StringComparison.OrdinalIgnoreCase);
        Assert.Throws<InvalidOperationException>(()=>InventoryMovementSchema.Sql("SqlServer","tenant_x;DROP"));
    }
}
