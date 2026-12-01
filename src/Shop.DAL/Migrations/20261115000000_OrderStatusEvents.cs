using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.DAL.Data;

namespace Shop.DAL.Migrations;

[DbContext(typeof(ShopContext))]
[Migration("20261115000000_OrderStatusEvents")]
public sealed class OrderStatusEvents : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TABLE "OrderStatusEvents" (
            "Id" varchar(32) PRIMARY KEY, "OrderId" integer NOT NULL REFERENCES "Orders"("Id") ON DELETE CASCADE,
            "FromStatus" varchar(200) NOT NULL, "ToStatus" varchar(200) NOT NULL, "ChangedAtUtc" timestamp with time zone NOT NULL);
        CREATE INDEX "IX_OrderStatusEvents_OrderId_ChangedAtUtc" ON "OrderStatusEvents" ("OrderId", "ChangedAtUtc");
        """);
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("OrderStatusEvents");
}
