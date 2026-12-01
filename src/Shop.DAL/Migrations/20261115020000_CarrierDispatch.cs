using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shop.DAL.Data;
namespace Shop.DAL.Migrations;
[DbContext(typeof(ShopContext)),Migration("20261115020000_CarrierDispatch")]
public sealed class CarrierDispatch : Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql(CarrierSchema.Tenant("Postgres"));
    protected override void Down(MigrationBuilder b){b.DropTable("CarrierJobEvents");b.DropTable("CarrierBids");b.DropTable("CarrierJobs");}
}
