using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Shop.Application.Catalog;
using Shop.Application.Inventory;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Shop.Infrastructure.Catalog;
using Xunit;
namespace Shop.Infrastructure.Tests.Inventory;
public sealed class CatalogImportTests:IAsyncLifetime
{
    private DbContextOptions<ShopContext> _options=null!;private int _category,_size,_color;private string _currency="";
    public async Task InitializeAsync(){
        var builder=new DbContextOptionsBuilder<ShopContext>();if(!SqlServerTestDatabase.Configure(builder))builder.UseSqlite("Data Source="+Path.Combine(Path.GetTempPath(),"shop-import-"+Guid.NewGuid().ToString("N")+".db"));_options=builder.Options;
        await using var db=new ShopContext(_options);await db.Database.EnsureCreatedAsync();if(db.Database.IsSqlServer())SqlServerSchema.Apply(db,true);else SqliteSchemaUpgrade.Apply(db,true);
        _category=await db.Categories.Select(c=>c.Id).FirstAsync();_size=await db.Sizes.Where(s=>s.IsActive).Select(s=>s.Id).FirstAsync();_color=await db.Colors.Where(c=>c.IsActive).Select(c=>c.Id).FirstAsync();_currency=await db.StoreSettings.Select(s=>s.CurrencyCode).FirstAsync();
    }
    public Task DisposeAsync()=>Task.CompletedTask;
    private string Csv(string suffix="")=>string.Join(',',CatalogCsv.Headers)+$"\nimport-simple{suffix},Simple,{_category},100,3,,,,,,,\nimport-variant{suffix},Variant,{_category},100,2,{_size},{_color},IMPORT-SKU{suffix},110,,,";
    [Fact] public async Task Preview_is_read_only_and_commit_is_atomic_inactive_with_ledger_and_durable_replay(){
        int before;Guid key=Guid.NewGuid();ImportSaved saved;
        await using(var db=new ShopContext(_options)){
            before=await db.Products.CountAsync();var importer=new CatalogImporter(db,new Actor());var preview=await importer.PreviewAsync(Csv(),_currency,null,"test");Assert.True(preview.CanImport,string.Join(";",preview.Errors));Assert.Equal(before,await db.Products.CountAsync());
            var result=await importer.CommitAsync(key,Csv(),_currency,preview.Hash,null,"test");Assert.Equal(200,result.Status);saved=result.Saved!;Assert.Equal(2,saved.CreatedCount);
        }
        await using(var db=new ShopContext(_options)){
            var replay=await new CatalogImporter(db).CommitAsync(key,Csv(),_currency,(await new CatalogImporter(db).PreviewAsync(Csv(),_currency,null,"test")).Hash,0,"test");Assert.Equal(saved.CreatedCount,replay.Saved!.CreatedCount);Assert.Equal(saved.ProductIds,replay.Saved.ProductIds);Assert.Equal(200,replay.Status);Assert.Equal(before+2,await db.Products.CountAsync());
            var changed=await new CatalogImporter(db).PreviewAsync(Csv("-other"),_currency,null,"test");Assert.Equal(409,(await new CatalogImporter(db).CommitAsync(key,Csv("-other"),_currency,changed.Hash,null,"test")).Status);
            Assert.All(await db.Products.Where(p=>saved.ProductIds.Contains(p.Id)).ToListAsync(),p=>{Assert.False(p.IsActive);Assert.Null(p.UnitCost);});
            var ledger=await db.InventoryMovements.Where(m=>saved.ProductIds.Contains(m.ProductId)).ToListAsync();Assert.Equal(2,ledger.Count);Assert.All(ledger,m=>{Assert.Equal("Opening",m.Kind);Assert.Equal("import-user",m.ActorId);});
        }
    }
    [Fact] public async Task Commit_revalidates_quota_currency_slug_and_references(){
        await using var db=new ShopContext(_options);var importer=new CatalogImporter(db);var p=await importer.PreviewAsync(Csv(),_currency,null,"test");
        Assert.Equal(409,(await importer.CommitAsync(Guid.NewGuid(),Csv(),_currency,p.Hash,await db.Products.CountAsync(),"test")).Status);
        Assert.False((await importer.PreviewAsync(Csv(),"OTHER",null,"test")).CanImport);
        Assert.False((await importer.PreviewAsync(Csv().Replace($",{_category},100",",2147483647,100"),_currency,null,"test")).CanImport);
        Assert.Equal(400,(await importer.CommitAsync(Guid.NewGuid(),Csv(),_currency,"wrong",null,"test")).Status);
        int count=await db.Products.CountAsync();Assert.Equal(200,(await importer.CommitAsync(Guid.NewGuid(),Csv(),_currency,p.Hash,null,"test")).Status);Assert.Equal(count+2,await db.Products.CountAsync());
        Assert.False((await importer.PreviewAsync(Csv(),_currency,null,"test")).CanImport);
    }
    [Fact] public async Task Later_product_failure_rolls_back_all_products_stock_ledger_and_receipt(){
        int before;await using(var db=new ShopContext(_options))before=await db.Products.CountAsync();
        var options=new DbContextOptionsBuilder<ShopContext>(_options).AddInterceptors(new FailSecond()).Options;
        await using(var db=new ShopContext(options)){
            var importer=new CatalogImporter(db);var preview=await importer.PreviewAsync(Csv(),_currency,null,"test");
            await Assert.ThrowsAsync<InvalidOperationException>(()=>importer.CommitAsync(Guid.NewGuid(),Csv(),_currency,preview.Hash,null,"test"));
        }
        await using var verify=new ShopContext(_options);Assert.Equal(before,await verify.Products.CountAsync());Assert.Empty(await verify.InventoryMovements.Where(m=>m.ProductName=="Simple"||m.ProductName=="Variant").ToListAsync());
        await verify.Database.OpenConnectionAsync();using var command=verify.Database.GetDbConnection().CreateCommand();command.CommandText="SELECT COUNT(*) FROM CatalogImportReceipts";Assert.Equal(0,Convert.ToInt32(await command.ExecuteScalarAsync()));
    }
    [Fact] public async Task Concurrent_retries_create_one_batch_and_return_one_durable_result(){
        int before;string hash;Guid key=Guid.NewGuid();
        await using(var db=new ShopContext(_options)){before=await db.Products.CountAsync();hash=(await new CatalogImporter(db).PreviewAsync(Csv(),_currency,null,"test")).Hash;}
        async Task Attempt(){await using var db=new ShopContext(_options);try{await new CatalogImporter(db).CommitAsync(key,Csv(),_currency,hash,null,"test");}catch(Exception ex)when(ex is System.Data.Common.DbException or DbUpdateException or ProductCapacityException){}}
        await Task.WhenAll(Task.Run(Attempt),Task.Run(Attempt));
        await using var verify=new ShopContext(_options);var retry=await new CatalogImporter(verify).CommitAsync(key,Csv(),_currency,hash,null,"test");
        Assert.Equal(200,retry.Status);Assert.Equal(2,retry.Saved!.CreatedCount);Assert.Equal(before+2,await verify.Products.CountAsync());
        Assert.Equal(2,await verify.InventoryMovements.Where(m=>retry.Saved.ProductIds.Contains(m.ProductId)).CountAsync());
    }
    private sealed class Actor:IInventoryActor{public string Id=>"import-user";public string Name=>"Importer";public string Role=>"Merchant";}
    private sealed class FailSecond:SaveChangesInterceptor{
        public override InterceptionResult<int> SavingChanges(DbContextEventData e,InterceptionResult<int> result){if(e.Context!.ChangeTracker.Entries<Product>().Any(p=>p.State==EntityState.Added&&p.Entity.Name=="Variant"))throw new InvalidOperationException("Injected later product failure");return result;}
    }
}
