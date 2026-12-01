using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.DAL.Data;
namespace Shop.DAL.Migrations;

[DbContext(typeof(ShopContext)),Migration("20261115010000_OrderShipping")]
public sealed class OrderShipping : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)=>migrationBuilder.Sql(OrderShippingSchema.Postgres);
    protected override void Down(MigrationBuilder migrationBuilder)
    {migrationBuilder.DropTable("OrderShippingEvents");migrationBuilder.DropTable("OrderShipments");}
}
