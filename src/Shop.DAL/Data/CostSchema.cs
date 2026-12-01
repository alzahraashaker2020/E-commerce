using Microsoft.EntityFrameworkCore;
namespace Shop.DAL.Data;

public static class CostSchema
{
    public static string Sql(string provider, string schema = "dbo")
    {
        if (provider == "Sqlite") throw new InvalidOperationException("SQLite cost columns are applied by SqliteSchemaUpgrade.");
        if (provider is not ("SqlServer" or "Postgres")) throw new ArgumentException("Unsupported cost schema provider.", nameof(provider));
        bool sql = provider == "SqlServer";
        if (sql && schema != "dbo") SqlServerTenantScope.Validate(schema);
        string Q(string value) => sql ? SqlServerTenantScope.Q(value) : "\"" + value + "\"";
        string T(string value) => (sql ? Q(schema) + "." : "") + Q(value);
        string Add(string table, string column, string type) => sql ?
            $"IF NOT EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'{schema}.{table}') AND name=N'{column}') ALTER TABLE {T(table)} ADD {Q(column)} {type};" :
            $"ALTER TABLE {T(table)} ADD COLUMN IF NOT EXISTS {Q(column)} {type};";
        string money = "decimal(18,2)", code = sql ? "nvarchar(10)" : "varchar(10)";
        string date = sql ? "datetime2" : "timestamp with time zone";
        string result = "";
        foreach (var table in new[] { "Products", "ProductVariants" }) result += Add(table, "UnitCost", money + " NULL") + Add(table, "CostCurrencyCode", code + " NULL") + Add(table, "CostVersion", "integer NOT NULL DEFAULT 0");
        return result + Add("OrderItems", "UnitCostSnapshot", money + " NULL") + Add("OrderItems", "CostCurrencySnapshot", code + " NULL") + Add("OrderItems", "CostCapturedAtUtc", date + " NULL");
    }
    public static void UpgradeSqlServer(ShopContext db)
    {
        string connection = db.Database.GetConnectionString()!, schema = SqlServerTenantScope.Schema(connection) ?? "dbo";
        using var admin = new Microsoft.Data.SqlClient.SqlConnection(SqlServerTenantScope.AdminConnection(connection)); admin.Open();
        using var tx = admin.BeginTransaction(); using var cmd = admin.CreateCommand(); cmd.Transaction = tx;
        cmd.CommandText = Sql("SqlServer", schema) + $"UPDATE {SqlServerTenantScope.Q(schema)}.__SqlServerSchema SET Version=7 WHERE Id=1 AND Version=6;";
        cmd.ExecuteNonQuery(); tx.Commit();
    }
}
