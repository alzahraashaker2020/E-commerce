using Microsoft.EntityFrameworkCore;

namespace Shop.DAL.Data;

public static class MerchantStaffSchema
{
    public static string Sql(string provider, string schema = "dbo")
    {
        bool sql = provider == "SqlServer", lite = provider == "Sqlite";
        if (sql && schema != "dbo") SqlServerTenantScope.Validate(schema);
        string Q(string name) => sql ? SqlServerTenantScope.Q(name) : "\"" + name + "\"";
        string T(string name) => (sql ? Q(schema) + "." : "") + Q(name);
        string S(int n) => sql ? $"nvarchar({n})" : lite ? "TEXT" : $"varchar({n})";
        string Create(string name, string fields) => sql ? $"IF OBJECT_ID(N'{schema}.{name}',N'U') IS NULL CREATE TABLE {T(name)} ({fields});" : $"CREATE TABLE IF NOT EXISTS {T(name)} ({fields});";
        string Index(string table, string name, string field, bool unique) => sql ?
            $"IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'{schema}.{table}') AND name=N'{name}') CREATE {(unique ? "UNIQUE " : "")}INDEX {Q(name)} ON {T(table)} ({Q(field)});" :
            $"CREATE {(unique ? "UNIQUE " : "")}INDEX IF NOT EXISTS {Q(name)} ON {T(table)} ({Q(field)});";
        return Create("MerchantStaffRoles", $"{Q("Id")} {S(32)} PRIMARY KEY,{Q("Name")} {S(100)} NOT NULL,{Q("PermissionsJson")} {S(4000)} NOT NULL,{Q("Version")} integer NOT NULL") +
            Index("MerchantStaffRoles", "IX_MerchantStaffRoles_Name", "Name", true) +
            Create("MerchantStaffMembers", $"{Q("AdminUserId")} integer PRIMARY KEY REFERENCES {T("AdminUsers")}({Q("Id")}),{Q("StaffRoleId")} {S(32)} NOT NULL REFERENCES {T("MerchantStaffRoles")}({Q("Id")}),{Q("SecurityStamp")} {S(32)} NOT NULL") +
            Index("MerchantStaffMembers", "IX_MerchantStaffMembers_StaffRoleId", "StaffRoleId", false);
    }

    public static void UpgradeSqlServer(ShopContext db)
    {
        string connection = db.Database.GetConnectionString()!, schema = SqlServerTenantScope.Schema(connection) ?? "dbo";
        using var admin = new Microsoft.Data.SqlClient.SqlConnection(SqlServerTenantScope.AdminConnection(connection)); admin.Open();
        using var tx = admin.BeginTransaction(); using var cmd = admin.CreateCommand(); cmd.Transaction = tx;
        cmd.CommandText = Sql("SqlServer", schema) + $"UPDATE {SqlServerTenantScope.Q(schema)}.__SqlServerSchema SET Version=5 WHERE Id=1 AND Version=4;";
        cmd.ExecuteNonQuery(); tx.Commit();
    }
}
