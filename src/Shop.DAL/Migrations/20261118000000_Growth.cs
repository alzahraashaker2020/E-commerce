using Microsoft.EntityFrameworkCore.Infrastructure;using Microsoft.EntityFrameworkCore.Migrations;using Shop.DAL.Data;
namespace Shop.DAL.Migrations;
[DbContext(typeof(ShopContext)),Migration("20261118000000_Growth")]
public sealed class Growth:Migration{protected override void Up(MigrationBuilder b)=>b.Sql(GrowthSchema.Sql("Postgres"));protected override void Down(MigrationBuilder b)=>throw new NotSupportedException("Retain promotion usage and invitations.");}
