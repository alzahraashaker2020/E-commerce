using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.DAL.Data;
namespace Shop.DAL.Migrations;
[DbContext(typeof(ShopContext)), Migration("20261117010000_InventoryMovements")]
public sealed class InventoryMovements : Migration
{
    protected override void Up(MigrationBuilder builder) => builder.Sql(InventoryMovementSchema.Sql("Postgres"));
    protected override void Down(MigrationBuilder builder) => throw new NotSupportedException("Inventory history must be preserved. Use a reviewed forward migration.");
}
