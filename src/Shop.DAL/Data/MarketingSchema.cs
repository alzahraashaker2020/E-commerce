using Microsoft.EntityFrameworkCore;
namespace Shop.DAL.Data;
public static class MarketingSchema{
 public static string Sql(string provider,string schema="dbo"){
  if(provider=="SqlServer"){if(schema!="dbo")SqlServerTenantScope.Validate(schema);return $"IF OBJECT_ID(N'{schema}.MarketingWorkspace',N'U') IS NULL CREATE TABLE {SqlServerTenantScope.Q(schema)}.[MarketingWorkspace] (Id int PRIMARY KEY,Version int NOT NULL,Document nvarchar(max) NOT NULL);";}
  return "CREATE TABLE IF NOT EXISTS \"MarketingWorkspace\" (\"Id\" integer PRIMARY KEY,\"Version\" integer NOT NULL,\"Document\" TEXT NOT NULL);";
 }
 public static void Upgrade(ShopContext db){string connection=db.Database.GetConnectionString()!,schema=SqlServerTenantScope.Schema(connection)??"dbo";using var admin=new Microsoft.Data.SqlClient.SqlConnection(SqlServerTenantScope.AdminConnection(connection));admin.Open();using var tx=admin.BeginTransaction();using var cmd=admin.CreateCommand();cmd.Transaction=tx;cmd.CommandText=Sql("SqlServer",schema)+$"UPDATE {SqlServerTenantScope.Q(schema)}.__SqlServerSchema SET Version=10 WHERE Id=1 AND Version=9;";cmd.ExecuteNonQuery();tx.Commit();}
}
