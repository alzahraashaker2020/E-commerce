using Microsoft.EntityFrameworkCore;
namespace Shop.DAL.Data;

public static class CarrierSchema
{
    public static string Tenant(string provider,string schema="dbo")
    {
        bool sql=provider=="SqlServer",lite=provider=="Sqlite";
        if(sql&&schema!="dbo")SqlServerTenantScope.Validate(schema);
        string Q(string name)=>sql?SqlServerTenantScope.Q(name):"\""+name+"\"";
        string T(string name)=>(sql?Q(schema)+".":"")+Q(name);
        string S(int n)=>sql?$"nvarchar({n})":lite?"TEXT":$"varchar({n})";
        string money=lite?"TEXT":"decimal(18,2)",date=sql?"datetime2":lite?"TEXT":"timestamp with time zone",boolean=sql?"bit":lite?"INTEGER":"boolean";
        string Create(string name,string fields)=>sql?$"IF OBJECT_ID(N'{schema}.{name}',N'U') IS NULL CREATE TABLE {T(name)} ({fields});":$"CREATE TABLE {(lite?"IF NOT EXISTS ":"")}{T(name)} ({fields});";
        string Index(string table,string name,string columns)=>sql?$"IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'{schema}.{table}') AND name=N'{name}') CREATE UNIQUE INDEX {Q(name)} ON {T(table)} ({columns});":$"CREATE UNIQUE INDEX {(lite?"IF NOT EXISTS ":"")}{Q(name)} ON {T(table)} ({columns});";
        return Create("CarrierJobs",$"{Q("Id")} {S(32)} PRIMARY KEY,{Q("OrderId")} integer NOT NULL REFERENCES {T("Orders")}({Q("Id")}) ON DELETE CASCADE,{Q("Mode")} {S(20)} NOT NULL,{Q("State")} {S(40)} NOT NULL,{Q("InvitedCarrierId")} {S(32)} NOT NULL,{Q("AssignedCarrierId")} {S(32)} NOT NULL,{Q("PickupCity")} {S(120)} NOT NULL,{Q("PickupAddress")} {S(500)} NOT NULL,{Q("PickupPhone")} {S(80)} NOT NULL,{Q("Notes")} {S(1000)} NOT NULL,{Q("PackageCount")} integer NOT NULL,{Q("Fee")} {money} NOT NULL,{Q("Cycle")} integer NOT NULL,{Q("Version")} integer NOT NULL,{Q("CreatedAtUtc")} {date} NOT NULL")
          +Index("CarrierJobs","IX_CarrierJobs_OrderId",Q("OrderId"))
          +Create("CarrierBids",$"{Q("Id")} {S(32)} PRIMARY KEY,{Q("JobId")} {S(32)} NOT NULL REFERENCES {T("CarrierJobs")}({Q("Id")}) ON DELETE CASCADE,{Q("CarrierId")} {S(32)} NOT NULL,{Q("Cycle")} integer NOT NULL,{Q("Fee")} {money} NOT NULL,{Q("Withdrawn")} {boolean} NOT NULL")
          +Index("CarrierBids","IX_CarrierBids_JobId_Cycle_CarrierId",$"{Q("JobId")},{Q("Cycle")},{Q("CarrierId")}")
          +Create("CarrierJobEvents",$"{Q("Id")} {S(32)} PRIMARY KEY,{Q("JobId")} {S(32)} NOT NULL REFERENCES {T("CarrierJobs")}({Q("Id")}) ON DELETE CASCADE,{Q("Action")} {S(40)} NOT NULL,{Q("Actor")} {S(200)} NOT NULL,{Q("Notes")} {S(1000)} NOT NULL,{Q("RequestKey")} {S(36)} NOT NULL,{Q("RequestHash")} {S(64)} NOT NULL,{Q("CreatedAtUtc")} {date} NOT NULL")
          +Index("CarrierJobEvents","IX_CarrierJobEvents_JobId_RequestKey",$"{Q("JobId")},{Q("RequestKey")}");
    }
    public static void Upgrade(ShopContext db)
    {
        string connection=db.Database.GetConnectionString()!,schema=SqlServerTenantScope.Schema(connection)??"dbo";
        using var admin=new Microsoft.Data.SqlClient.SqlConnection(SqlServerTenantScope.AdminConnection(connection));admin.Open();using var tx=admin.BeginTransaction();using var cmd=admin.CreateCommand();cmd.Transaction=tx;
        cmd.CommandText=Tenant("SqlServer",schema)+$"UPDATE {SqlServerTenantScope.Q(schema)}.__SqlServerSchema SET Version=4 WHERE Id=1 AND Version=3;";cmd.ExecuteNonQuery();tx.Commit();
    }
}
