using Microsoft.EntityFrameworkCore;
namespace Shop.DAL.Data;
public static class CustomerNoteSchema
{
    public static string Sql(string provider,string schema="dbo"){
        bool sql=provider=="SqlServer",lite=provider=="Sqlite";
        if(sql&&schema!="dbo")SqlServerTenantScope.Validate(schema);
        string Q(string name)=>sql?SqlServerTenantScope.Q(name):"\""+name+"\"";
        string T(string name)=>(sql?Q(schema)+".":"")+Q(name);
        string text=sql?"nvarchar":"varchar",date=lite?"TEXT":sql?"datetime2":"timestamp with time zone";
        string create=$"CREATE TABLE {(sql?"":"IF NOT EXISTS ")}{T("CustomerNotes")} ({Q("Id")} {text}(36) PRIMARY KEY,{Q("CustomerId")} integer NOT NULL CONSTRAINT {Q("FK_CustomerNotes_Customers_CustomerId")} REFERENCES {T("Customers")}({Q("Id")}) ON DELETE {(sql?"NO ACTION":"RESTRICT")},{Q("Text")} {text}(2000) NOT NULL,{Q("ActorId")} {text}(200) NOT NULL,{Q("ActorName")} {text}(200) NOT NULL,{Q("CreatedAtUtc")} {date} NOT NULL); CREATE INDEX {(sql?"":"IF NOT EXISTS ")}{Q("IX_CustomerNotes_CustomerId_CreatedAtUtc_Id")} ON {T("CustomerNotes")} ({Q("CustomerId")},{Q("CreatedAtUtc")},{Q("Id")});";
        return sql?$"IF OBJECT_ID(N'{schema}.CustomerNotes',N'U') IS NULL BEGIN {create} END;":create;
    }
    public static void Upgrade(ShopContext db){
        string connection=db.Database.GetConnectionString()!,schema=SqlServerTenantScope.Schema(connection)??"dbo";
        using var admin=new Microsoft.Data.SqlClient.SqlConnection(SqlServerTenantScope.AdminConnection(connection));admin.Open();using var tx=admin.BeginTransaction();using var cmd=admin.CreateCommand();cmd.Transaction=tx;
        cmd.CommandText=Sql("SqlServer",schema)+$"UPDATE {SqlServerTenantScope.Q(schema)}.__SqlServerSchema SET Version=9 WHERE Id=1 AND Version=8;";cmd.ExecuteNonQuery();tx.Commit();
    }
}
