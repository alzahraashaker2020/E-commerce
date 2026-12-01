using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.DAL.Data;
namespace Shop.DAL.Migrations;
[DbContext(typeof(ShopContext)), Migration("20261117020000_CostsAndProfitability")]
public sealed class CostsAndProfitability : Migration
{
    protected override void Up(MigrationBuilder builder) => builder.Sql(CostSchema.Sql("Postgres"));
    protected override void Down(MigrationBuilder builder) => throw new NotSupportedException("Historical cost snapshots must be retained. Use a reviewed forward migration.");
}
