using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.DAL.Data;
namespace Shop.DAL.Migrations;
[DbContext(typeof(ShopContext)),Migration("20261117030000_CatalogImport")]
public sealed class CatalogImport:Migration
{
    protected override void Up(MigrationBuilder builder)=>builder.Sql(CatalogImportSchema.Sql("Postgres"));
    protected override void Down(MigrationBuilder builder)=>throw new NotSupportedException("Import receipts must be retained to prevent duplicate imports.");
}
