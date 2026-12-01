using System.Diagnostics;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace Shop.TestTools;

// Test-tool-only orchestration. Never changes SQL service settings or drops databases.
internal static class SqlFixturePreparation
{
    private static string Connection(string server,string database)=>new SqlConnectionStringBuilder{DataSource=server,InitialCatalog=database,IntegratedSecurity=true,TrustServerCertificate=true,Pooling=false,ConnectTimeout=30,ApplicationName="MatjarkFixturePreparation"}.ToString();
    public static async Task RunAsync(string server,string database,string output,Func<string,Task> create)
    {
        if(File.Exists(output))throw new InvalidOperationException("Fixture output already exists; use a fresh output path.");
        if(!System.Text.RegularExpressions.Regex.IsMatch(database,"^matjark_test_[a-f0-9]{32}$"))throw new InvalidOperationException("A newly generated test database is required.");
        string stage="waiting-for-fixture-lock";var watch=Stopwatch.StartNew();FileStream? lease=null;
        try
        {
            // An exclusive file handle survives async thread changes and is released on process exit.
            var deadline=DateTime.UtcNow.AddSeconds(30);
            while(lease is null){try{lease=new FileStream(Path.Combine(Path.GetTempPath(),"matjark-sql-fixture.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}catch(IOException)when(DateTime.UtcNow<deadline){await Task.Delay(250);}}
            stage="sql-readiness";await using(var probe=new SqlConnection(Connection(server,"master"))){await probe.OpenAsync();using var cmd=new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name=@name",probe){CommandTimeout=15};cmd.Parameters.AddWithValue("@name",database);if(Convert.ToInt32(await cmd.ExecuteScalarAsync())!=0)throw new InvalidOperationException("Generated fixture name already exists; refusing to adopt it.");}
            stage="creating-fresh-fixture";
            // No automatic replay of CREATE/DDL after an uncertain outcome.
            await create(Connection(server,database));
            Console.WriteLine($"SQL fixture prepared: database={database}, elapsedMs={watch.ElapsedMilliseconds}");
        }
        catch(Exception ex)when(ex is SqlException or IOException)
        {
            var report=new{database,server,stage,elapsedMs=watch.ElapsedMilliseconds,sqlError=ex is SqlException sql?(int?)sql.Number:null,errorType=ex.GetType().Name,automaticRetry=false,cleanupPerformed=false};
            await File.WriteAllTextAsync(output+".failure.json",JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
            Console.Error.WriteLine($"SQL fixture failed at {stage}; diagnostic report: {output}.failure.json. No database was deleted and no DDL was retried.");
            Environment.ExitCode=1;
        }
        finally{lease?.Dispose();}
    }

    public static async Task HealthAsync(string server,string output)
    {
        var watch=Stopwatch.StartNew();await using var connection=new SqlConnection(Connection(server,"master"));await connection.OpenAsync();long connectMs=watch.ElapsedMilliseconds;
        var databases=new List<object>();using(var command=new SqlCommand("SELECT d.name,d.create_date,d.state_desc,CAST(SUM(CAST(f.size AS bigint))*8.0/1024 AS decimal(18,2)) FROM sys.databases d LEFT JOIN sys.master_files f ON f.database_id=d.database_id WHERE d.name LIKE 'matjark[_]test[_]%' GROUP BY d.name,d.create_date,d.state_desc ORDER BY d.create_date",connection))
        {using var reader=await command.ExecuteReaderAsync();while(await reader.ReadAsync())databases.Add(new{name=reader.GetString(0),createdAt=reader.GetDateTime(1),state=reader.GetString(2),sizeMB=reader.GetDecimal(3)});}
        using var sessions=new SqlCommand("SELECT COUNT(*) FROM sys.dm_exec_sessions WHERE is_user_process=1",connection);
        var report=new{server,checkedAtUtc=DateTime.UtcNow,connectMs,userSessions=Convert.ToInt32(await sessions.ExecuteScalarAsync()),testDatabaseCount=databases.Count,testDatabases=databases,readOnly=true,deletionApproved=false};
        await File.WriteAllTextAsync(output,JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"SQL health: connectMs={connectMs}, testDatabases={databases.Count}; read-only report: {output}");
    }
}
