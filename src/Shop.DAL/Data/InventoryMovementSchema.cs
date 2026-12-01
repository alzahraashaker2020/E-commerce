using Microsoft.EntityFrameworkCore;
namespace Shop.DAL.Data;

public static class InventoryMovementSchema
{
    public static string Sql(string provider, string schema = "dbo")
    {
        bool sql = provider == "SqlServer", lite = provider == "Sqlite";
        if (sql && schema != "dbo") SqlServerTenantScope.Validate(schema);
        string Q(string value) => sql ? SqlServerTenantScope.Q(value) : "\"" + value + "\"";
        string table = (sql ? Q(schema) + "." : "") + Q("InventoryMovements");
        string S(int n) => sql ? $"nvarchar({n})" : lite ? "TEXT" : $"varchar({n})";
        var fields = new List<string> { $"{Q("Id")} {S(32)} PRIMARY KEY", $"{Q("ProductId")} integer NOT NULL", $"{Q("VariantId")} integer NULL", $"{Q("OrderId")} integer NULL" };
        foreach (var (name, length) in new[] { ("ProductName",500),("VariantLabel",500),("Sku",100),("Kind",40),("Reason",1000),("ActorId",100),("ActorName",200),("ActorRole",40),("OrderNumber",100),("Reference",100) }) fields.Add($"{Q(name)} {S(length)} NOT NULL");
        foreach (string name in new[] { "QuantityBefore", "Change", "QuantityAfter" }) fields.Add($"{Q(name)} integer NOT NULL");
        fields.Add($"{Q("CreatedAtUtc")} {(sql ? "datetime2" : lite ? "TEXT" : "timestamp with time zone")} NOT NULL");
        fields.Add($"CONSTRAINT {Q("CK_InventoryMovements_Balance")} CHECK ({Q("QuantityBefore")} >= 0 AND {Q("QuantityAfter")} >= 0 AND {Q("Change")} <> 0 AND {Q("QuantityAfter")} = {Q("QuantityBefore")} + {Q("Change")})");
        string result = sql ? $"IF OBJECT_ID(N'{schema}.InventoryMovements',N'U') IS NULL CREATE TABLE {table} ({string.Join(',', fields)});" : $"CREATE TABLE IF NOT EXISTS {table} ({string.Join(',', fields)});";
        foreach (var columns in new[] { new[] { "CreatedAtUtc", "Id" }, new[] { "ProductId", "VariantId", "CreatedAtUtc" }, new[] { "OrderId" } }) {
            string name = "IX_InventoryMovements_" + string.Join('_', columns);
            result += sql ? $"IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'{schema}.InventoryMovements') AND name=N'{name}') CREATE INDEX {Q(name)} ON {table} ({string.Join(',', columns.Select(Q))});" : $"CREATE INDEX IF NOT EXISTS {Q(name)} ON {table} ({string.Join(',', columns.Select(Q))});";
        }
        return result;
    }
    public static void UpgradeSqlServer(ShopContext db)
    {
        string connection = db.Database.GetConnectionString()!, schema = SqlServerTenantScope.Schema(connection) ?? "dbo";
        using var admin = new Microsoft.Data.SqlClient.SqlConnection(SqlServerTenantScope.AdminConnection(connection)); admin.Open();
        using var transaction = admin.BeginTransaction(); using var command = admin.CreateCommand(); command.Transaction = transaction;
        command.CommandText = Sql("SqlServer", schema) + $"UPDATE {SqlServerTenantScope.Q(schema)}.__SqlServerSchema SET Version=6 WHERE Id=1 AND Version=5;";
        command.ExecuteNonQuery(); transaction.Commit();
    }
}
