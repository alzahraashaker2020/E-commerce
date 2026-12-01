using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.DAL.Data;
namespace Shop.DAL.Migrations;

[DbContext(typeof(ShopContext)), Migration("20261117000000_MerchantStaff")]
public sealed class MerchantStaff : Migration
{
    protected override void Up(MigrationBuilder builder) => builder.Sql(MerchantStaffSchema.Sql("Postgres"));
    protected override void Down(MigrationBuilder builder) => throw new NotSupportedException("Staff data must be preserved. Use a reviewed forward migration.");
}
