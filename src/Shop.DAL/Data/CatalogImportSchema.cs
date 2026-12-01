using Microsoft.EntityFrameworkCore;
namespace Shop.DAL.Data;
public static class CatalogImportSchema
{
    public static string Sql(string provider,string schema="dbo"){
        if(provider=="SqlServer"){
            if(schema!="dbo")SqlServerTenantScope.Validate(schema);
            string table=SqlServerTenantScope.Q(schema)+".[CatalogImportReceipts]";
            return $"IF OBJECT_ID(N'{schema}.CatalogImportReceipts',N'U') IS NULL CREATE TABLE {table} (Id nvarchar(36) PRIMARY KEY,RequestHash nvarchar(64) NOT NULL,ResultJson nvarchar(max) NOT NULL,CreatedAtUtc datetime2 NOT NULL);";
        }
        return "CREATE TABLE IF NOT EXISTS \"CatalogImportReceipts\" (\"Id\" varchar(36) PRIMARY KEY,\"RequestHash\" varchar(64) NOT NULL,\"ResultJson\" TEXT NOT NULL,\"CreatedAtUtc\" "+(provider=="Sqlite"?"TEXT":"timestamp with time zone")+" NOT NULL);";
    }
    public static void Upgrade(ShopContext db){
        string connection=db.Database.GetConnectionString()!,schema=SqlServerTenantScope.Schema(connection)??"dbo";
        using var admin=new Microsoft.Data.SqlClient.SqlConnection(SqlServerTenantScope.AdminConnection(connection));admin.Open();
        using var tx=admin.BeginTransaction();using var cmd=admin.CreateCommand();cmd.Transaction=tx;
        cmd.CommandText=Sql("SqlServer",schema)+$"UPDATE {SqlServerTenantScope.Q(schema)}.__SqlServerSchema SET Version=8 WHERE Id=1 AND Version=7;";cmd.ExecuteNonQuery();tx.Commit();
    }
}
