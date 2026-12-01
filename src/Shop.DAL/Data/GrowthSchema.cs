using Microsoft.EntityFrameworkCore;
namespace Shop.DAL.Data;
public static class GrowthSchema {
 public static string Sql(string provider,string schema="dbo") {
  var tables=new[]{("PromotionRules","Id integer PRIMARY KEY, Version integer NOT NULL, UsedCount integer NOT NULL, LimitCount integer NOT NULL, Document TEXT NOT NULL"),("PromotionUsage","OrderNumber TEXT PRIMARY KEY, DiscountId integer NOT NULL, CustomerKey TEXT NOT NULL, Amount TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL"),("PromotionOffers","Id integer PRIMARY KEY, Version integer NOT NULL, Document TEXT NOT NULL"),("PromotionEvents","Id TEXT PRIMARY KEY, OfferId TEXT NOT NULL, Visitor TEXT NOT NULL, Kind TEXT NOT NULL, OrderNumber TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL"),("StaffInvitations","Id TEXT PRIMARY KEY, Email TEXT NOT NULL, RoleId TEXT NOT NULL, TokenHash TEXT NOT NULL, ExpiresAtUtc TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL, State TEXT NOT NULL")};
  if(provider=="SqlServer"){if(schema!="dbo")SqlServerTenantScope.Validate(schema);return string.Join("\n",tables.Select(t=>$"IF OBJECT_ID(N'{schema}.{t.Item1}',N'U') IS NULL CREATE TABLE {SqlServerTenantScope.Q(schema)}.[{t.Item1}] ({t.Item2.Replace("integer","int").Replace("TEXT PRIMARY KEY","nvarchar(200) PRIMARY KEY").Replace("TEXT","nvarchar(max)")});"));}
  return string.Join("\n",tables.Select(t=>$"CREATE TABLE IF NOT EXISTS {t.Item1} ({t.Item2});"));
 }
 public static void Upgrade(ShopContext db){var c=db.Database.GetConnectionString()!;var s=SqlServerTenantScope.Schema(c)??"dbo";using var a=new Microsoft.Data.SqlClient.SqlConnection(SqlServerTenantScope.AdminConnection(c));a.Open();using var tx=a.BeginTransaction();using var cmd=a.CreateCommand();cmd.Transaction=tx;cmd.CommandText=Sql("SqlServer",s)+$"UPDATE {SqlServerTenantScope.Q(s)}.__SqlServerSchema SET Version=11 WHERE Id=1 AND Version=10;";cmd.ExecuteNonQuery();tx.Commit();}
}
