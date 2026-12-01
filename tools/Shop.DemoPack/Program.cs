using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Shop.Api.Tenancy;
using Shop.BLL.Security;
using Shop.DAL.Data;
using Shop.DAL.Models;

// Catalog-only export. Source contexts are read-only; the destination must not exist.
if (args.Length != 2) throw new ArgumentException("Usage: Shop.DemoPack <API source root> <NEW private demo directory>");
string sourceRoot = Path.GetFullPath(args[0]), destination = Path.GetFullPath(args[1]);
if (Directory.Exists(destination) || File.Exists(destination)) throw new InvalidOperationException("Destination already exists; refusing to overwrite.");
var config = new ConfigurationBuilder().SetBasePath(sourceRoot).AddJsonFile("appsettings.json").AddJsonFile("sqlserver-local.json", true).Build();
var sourceOptions = new DbContextOptionsBuilder<ShopContext>();
StoreConnections.Configure(sourceOptions, config, "DefaultStore");
using var source = new ShopContext(sourceOptions.Options);
source.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
Directory.CreateDirectory(destination);
string runtime = Path.Combine(destination, "runtime");
Directory.CreateDirectory(runtime);
string database = Path.Combine(runtime, "shop_demo.db");
using var target = new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseSqlite("Data Source=" + database).Options);
bool created = target.Database.EnsureCreated();
SqliteSchemaUpgrade.Apply(target, created);
target.Database.OpenConnection();
target.Database.ExecuteSqlRaw("PRAGMA foreign_keys=OFF");
// Delete deterministic seeds ONLY from this newly-created private database.
var tables = new List<string>();
using (var command = target.Database.GetDbConnection().CreateCommand())
{
    command.CommandText = "SELECT name FROM sqlite_master WHERE type='table'";
    using var reader = command.ExecuteReader();
    while (reader.Read()) { string table = reader.GetString(0); if (!table.StartsWith("sqlite_") && !table.StartsWith("__")) tables.Add(table); }
}
foreach (string table in tables) target.Database.ExecuteSqlRaw("DELETE FROM \"" + table.Replace("\"", "\"\"") + "\"");
var counts = new Dictionary<string, int>();
var assets = new HashSet<string>(StringComparer.Ordinal);
async Task Copy<T>() where T : class, new()
{
    var properties = source.Model.FindEntityType(typeof(T))!.GetProperties().Where(p => p.PropertyInfo != null).ToArray();
    var rows = await source.Set<T>().AsNoTracking().ToListAsync();
    foreach (var row in rows)
    {
        var clone = new T();
        foreach (var property in properties)
        {
            object? value = property.PropertyInfo!.GetValue(row);
            if (value is string text) FindAssets(text);
            property.PropertyInfo.SetValue(clone, value);
        }
        target.Add(clone);
    }
    await target.SaveChangesAsync(); target.ChangeTracker.Clear();
    counts[typeof(T).Name] = rows.Count;
}
void FindAssets(string text)
{
    foreach (Match match in Regex.Matches(text, @"/uploads/[a-zA-Z0-9_./-]+\.(?:webp|png|jpg|jpeg)", RegexOptions.IgnoreCase)) assets.Add(match.Value);
}
await Copy<Category>(); await Copy<Size>(); await Copy<Color>(); await Copy<Currency>();
await Copy<OrderStatusDefinition>(); await Copy<Governorate>(); await Copy<DeliveryArea>();
await Copy<Product>(); await Copy<ProductVariant>(); await Copy<ProductImage>(); await Copy<StoreSettings>();
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
// Design is public content, not the platform registry or subscriber list.
await source.Database.OpenConnectionAsync();
using (var command = source.Database.GetDbConnection().CreateCommand())
{
    command.CommandText = "SELECT \"Document\" FROM \"StorefrontContent\" WHERE \"Id\"=1";
    string? raw = Convert.ToString(await command.ExecuteScalarAsync());
    var design = string.IsNullOrWhiteSpace(raw) ? new StorefrontContent.Document { BrandName = "MakaniShop" } : JsonSerializer.Deserialize<StorefrontContent.Document>(raw, json)!;
    design.Version = 1; design.IncludeInMarketplace = false; design.NewsletterEnabled = false;
    design.SupportEmail = "demo@example.invalid";
    design.SupportPhone = "";
    string document = JsonSerializer.Serialize(design, json); FindAssets(document);
    await target.Database.ExecuteSqlRawAsync("INSERT INTO StorefrontContent (Id,Version,Document) VALUES (1,1,{0})", document);
}
string password = "Mk!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(12)) + "a9";
target.Roles.Add(new Role { Id = 1, Name = "Admin" });
target.AdminUsers.Add(new AdminUser { Id = 1, RoleId = 1, Username = "makani-demo", Email = "demo@example.invalid", PasswordHash = new PasswordHasherService().Hash(password), IsActive = true, IsDemoData = true });
await target.SaveChangesAsync();
target.Database.ExecuteSqlRaw("PRAGMA foreign_keys=ON");
using (var command = target.Database.GetDbConnection().CreateCommand())
{
    command.CommandText = "PRAGMA foreign_key_check"; using var reader = command.ExecuteReader();
    if (reader.Read()) throw new InvalidOperationException("Export failed foreign-key verification.");
}
foreach (string url in assets)
{
    if (url.Contains("..") || (url.StartsWith("/uploads/stores/") && !url.StartsWith("/uploads/stores/default/"))) throw new InvalidOperationException("An image refers to another store or an unsafe path.");
    string original = Path.GetFullPath(Path.Combine(sourceRoot, "wwwroot", url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
    string safeRoot = Path.GetFullPath(Path.Combine(sourceRoot, "wwwroot", "uploads")) + Path.DirectorySeparatorChar;
    if (!original.StartsWith(safeRoot, StringComparison.OrdinalIgnoreCase) || !File.Exists(original)) throw new InvalidOperationException("A referenced image is missing: " + url);
    string copy = Path.Combine(runtime, "wwwroot", url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
    Directory.CreateDirectory(Path.GetDirectoryName(copy)!); File.Copy(original, copy, false);
}
var settings = new
{
    Deployment = new { Mode = "Standalone", StandaloneStoreId = "default", ServeSpa = true },
    Database = new { Provider = "Sqlite" },
    ConnectionStrings = new { SqliteConnection = "Data Source=shop_demo.db" },
    Platform = new { DefaultStoreHost = "makani-demo.localhost" },
    Jwt = new { SecretKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)), Issuer = "MakaniDemo", Audience = "MakaniDemoClient", ExpiryMinutes = 120 },
    Email = new { Enabled = false },
    AllowedHosts = "*",
    Logging = new { LogLevel = new Dictionary<string, string> { ["Default"] = "Warning", ["Microsoft.AspNetCore"] = "Warning" } }
};
await File.WriteAllTextAsync(Path.Combine(runtime, "appsettings.json"), JsonSerializer.Serialize(settings, json));
await File.WriteAllTextAsync(Path.Combine(destination, "access.private.json"), JsonSerializer.Serialize(new { Username = "makani-demo", Password = password }, json));
await File.WriteAllTextAsync(Path.Combine(destination, "export-report.json"), JsonSerializer.Serialize(new { CreatedUtc = DateTime.UtcNow, Catalog = counts, Images = assets.Count, Customers = target.Customers.Count(), Orders = target.Orders.Count(), MerchantAccounts = target.AdminUsers.Count(), SourceWrites = 0 }, json));
Console.WriteLine("Created isolated catalog demo. Access details are in access.private.json OUTSIDE the web root.");
