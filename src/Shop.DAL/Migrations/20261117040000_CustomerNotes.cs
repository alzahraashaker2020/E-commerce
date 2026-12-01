using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.DAL.Data;
namespace Shop.DAL.Migrations;
[DbContext(typeof(ShopContext)),Migration("20261117040000_CustomerNotes")]
public sealed class CustomerNotes:Migration
{
    protected override void Up(MigrationBuilder builder)=>builder.Sql(CustomerNoteSchema.Sql("Postgres"));
    protected override void Down(MigrationBuilder builder)=>throw new NotSupportedException("Customer notes must be retained; use a reviewed forward migration.");
}
