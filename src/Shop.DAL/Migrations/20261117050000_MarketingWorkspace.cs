using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.DAL.Data;
namespace Shop.DAL.Migrations;
[DbContext(typeof(ShopContext)),Migration("20261117050000_MarketingWorkspace")]
public sealed class MarketingWorkspace:Migration{
 protected override void Up(MigrationBuilder builder)=>builder.Sql(MarketingSchema.Sql("Postgres"));
 protected override void Down(MigrationBuilder builder)=>throw new NotSupportedException("Marketing consent exclusions and drafts must be retained.");
}
