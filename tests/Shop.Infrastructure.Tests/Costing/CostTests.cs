using Microsoft.EntityFrameworkCore;
using Shop.Application.Costing;
using Shop.Application.Orders;
using Shop.BLL.Email;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Shop.Infrastructure.Costing;
using Shop.Infrastructure.Orders;
using Xunit;
namespace Shop.Infrastructure.Tests.Costing;

public sealed class CostTests : IAsyncLifetime
{
    private DbContextOptions<ShopContext> _options=null!; private int _product;
    public async Task InitializeAsync()
    {
        var builder=new DbContextOptionsBuilder<ShopContext>();
        if(!SqlServerTestDatabase.Configure(builder))builder.UseSqlite("Data Source="+Path.Combine(Path.GetTempPath(),"shop-cost-"+Guid.NewGuid().ToString("N")+".db"));
        _options=builder.Options; await using var db=new ShopContext(_options);
        await db.Database.EnsureCreatedAsync();if(db.Database.IsSqlServer())SqlServerSchema.Apply(db,true);else SqliteSchemaUpgrade.Apply(db,true);
        var settings=await db.StoreSettings.FirstAsync(); settings.CurrencyCode="EGP";
        if(!await db.Currencies.AnyAsync(c=>c.Code=="EGP"))db.Currencies.Add(new Currency {Code="EGP",Name="Egyptian pound",Symbol="EGP",IsActive=true});
        var p=new Product {Name="Cost product",Slug=Guid.NewGuid().ToString("N"),CategoryId=await db.Categories.Select(c=>c.Id).FirstAsync(),BasePrice=100,StockQuantity=20,IsActive=true};
        db.Products.Add(p);await db.SaveChangesAsync();_product=p.Id;
    }
    public Task DisposeAsync()=>Task.CompletedTask;
    private async Task<int> CreateOrder(int? variant=null,bool legacy=false)
    {
        await using var db=new ShopContext(_options);
        var order=new Order {OrderNumber="COST-"+Guid.NewGuid().ToString("N"),CurrencyCode="EGP",Subtotal=200,Total=200,
            Status=legacy?OrderStatus.Delivered:OrderStatus.Pending,StockDeducted=legacy,PlacedAt=DateTime.UtcNow,
            Items=new List<OrderItem>{new(){ProductId=_product,VariantId=variant,ProductNameSnapshot="Original name",Quantity=2,UnitPrice=100,LineTotal=200}}};
        db.Orders.Add(order);await db.SaveChangesAsync();return order.Id;
    }
    private async Task Change(int order,FulfillmentStatus status)
    {
        await using var db=new ShopContext(_options);
        Assert.Equal(FulfillmentOutcomeKind.Success,(await new OrderFulfillmentService(new EfOrderFulfillmentStore(db,new Mail())).ChangeStatusAsync(new(order,null,status))).Kind);
    }
    private async Task Save(decimal? amount,int version=0,int? variant=null)
    {
        await using var db=new ShopContext(_options);Assert.Equal(200,(await new ProductCostService(db).SaveAsync(_product,variant,amount,"EGP",version,default)).Status);
    }
    [Fact] public async Task Cost_revision_validation_and_read_are_independent_of_stock()
    {
        await Save(30); await using var db=new ShopContext(_options);var service=new ProductCostService(db);
        var row=Assert.Single((await service.ReadAsync(1,20,"Cost product",_product,default)).Items);
        Assert.Equal(30m,row.UnitCost);Assert.Equal("EGP",row.CostCurrencyCode);Assert.Equal(1,row.Version);
        Assert.Equal(409,(await service.SaveAsync(_product,null,40,"EGP",0,default)).Status);
        Assert.Equal(400,(await service.SaveAsync(_product,null,-1,"EGP",1,default)).Status);
        Assert.Equal(400,(await service.SaveAsync(_product,null,1.001m,"EGP",1,default)).Status);
        Assert.Equal(409,(await service.SaveAsync(_product,null,40,"USD",1,default)).Status);
        Assert.Equal(20,(await db.Products.FindAsync(_product))!.StockQuantity);Assert.Empty(await db.InventoryMovements.ToListAsync());
    }
    [Fact] public async Task Confirmation_freezes_cost_once_and_later_catalog_cost_does_not_revalue_sales()
    {
        await Save(30);int order=await CreateOrder();await Change(order,FulfillmentStatus.Confirmed);
        DateTime? captured;
        await using(var db=new ShopContext(_options)){var item=await db.OrderItems.SingleAsync(i=>i.OrderId==order);Assert.Equal(30m,item.UnitCostSnapshot);captured=item.CostCapturedAtUtc;Assert.NotNull(captured);}
        await Save(80,1);await Change(order,FulfillmentStatus.Confirmed);await Change(order,FulfillmentStatus.Delivered);
        await using var verify=new ShopContext(_options);
        var line=await verify.OrderItems.SingleAsync(i=>i.OrderId==order);Assert.Equal(30m,line.UnitCostSnapshot);Assert.Equal(captured,line.CostCapturedAtUtc);Assert.Equal(18,(await verify.Products.FindAsync(_product))!.StockQuantity);
        var report=await new ProfitabilityReader(verify).ReadAsync(1,20,"EGP",DateTime.UtcNow.Date,DateTime.UtcNow.Date,null,default);
        Assert.Equal(140m,Assert.Single(report.Items).GrossProfit);Assert.Equal(140m,report.Summary.GrossProfit);
    }
    [Fact] public async Task Concurrent_cost_editor_cannot_overwrite_newer_cost_or_stock()
    {
        await using var stale=new ShopContext(_options);await stale.Products.FindAsync(_product);
        await Save(35);
        var result=await new ProductCostService(stale).SaveAsync(_product,null,40,"EGP",0,default);
        Assert.Equal(409,result.Status);
        await using var verify=new ShopContext(_options);var product=(await verify.Products.FindAsync(_product))!;
        Assert.Equal(35m,product.UnitCost);Assert.Equal(1,product.CostVersion);Assert.Equal(20,product.StockQuantity);
    }
    [Fact] public async Task Captured_unknown_and_legacy_delivered_cost_stay_unknown_after_current_cost_added()
    {
        int order=await CreateOrder(),legacy=await CreateOrder(legacy:true);
        await Change(order,FulfillmentStatus.Confirmed);await Save(25);await Change(order,FulfillmentStatus.Delivered);
        await using var db=new ShopContext(_options);var line=await db.OrderItems.SingleAsync(i=>i.OrderId==order);
        Assert.NotNull(line.CostCapturedAtUtc);Assert.Null(line.UnitCostSnapshot);
        Assert.Null((await db.OrderItems.SingleAsync(i=>i.OrderId==legacy)).CostCapturedAtUtc);
        var report=await new ProfitabilityReader(db).ReadAsync(1,20,"EGP",DateTime.UtcNow.Date,DateTime.UtcNow.Date,null,default);
        Assert.Equal(2,report.Summary.IncompleteOrders);Assert.Null(report.Summary.GrossProfit);
    }
    [Fact] public async Task Exact_variant_cost_is_used_without_parent_fallback()
    {
        int variant;
        await using(var db=new ShopContext(_options)){
            var p=(await db.Products.FindAsync(_product))!;p.HasVariants=true;p.UnitCost=999;p.CostCurrencyCode="EGP";
            var v=new ProductVariant {ProductId=_product,SizeId=await db.Sizes.Select(s=>s.Id).FirstAsync(),ColorId=await db.Colors.Select(c=>c.Id).FirstAsync(),StockQuantity=10,Price=100,IsActive=true};
            db.ProductVariants.Add(v);await db.SaveChangesAsync();variant=v.Id;
        }
        int unknown=await CreateOrder(variant);await Change(unknown,FulfillmentStatus.Delivered);await Save(12,variant:variant);
        int known=await CreateOrder(variant);await Change(known,FulfillmentStatus.Delivered);
        await using var verify=new ShopContext(_options);
        Assert.Null((await verify.OrderItems.SingleAsync(i=>i.OrderId==unknown)).UnitCostSnapshot);
        Assert.Equal(12m,(await verify.OrderItems.SingleAsync(i=>i.OrderId==known)).UnitCostSnapshot);
        var rows=await new ProductCostService(verify).ReadAsync(1,20,null,_product,default);Assert.Equal(variant,Assert.Single(rows.Items).VariantId);
    }
    [Fact] public async Task Report_filters_delivery_currency_date_and_pages_without_truncating_summary()
    {
        await Save(0);int first=await CreateOrder(),second=await CreateOrder(),third=await CreateOrder(),pending=await CreateOrder();
        await Change(first,FulfillmentStatus.Delivered);await Change(second,FulfillmentStatus.Delivered);await Change(third,FulfillmentStatus.Delivered);
        await using(var db=new ShopContext(_options)){
            var o=(await db.Orders.FindAsync(second))!;o.CurrencyCode="USD";await db.SaveChangesAsync();
        }
        await using var verify=new ShopContext(_options);var reader=new ProfitabilityReader(verify);
        var report=await reader.ReadAsync(1,1,"EGP",DateTime.UtcNow.Date,DateTime.UtcNow.Date,null,default);
        Assert.Equal(2,report.TotalCount);Assert.Single(report.Items);Assert.Equal(400m,report.Summary.GrossProfit);Assert.Contains("USD",report.Currencies);
        var next=await reader.ReadAsync(2,1,"EGP",DateTime.UtcNow.Date,DateTime.UtcNow.Date,null,default);
        Assert.NotEqual(report.Items[0].Id,Assert.Single(next.Items).Id);Assert.Equal(report.Summary,next.Summary);
        var usd=await reader.ReadAsync(1,20,"USD",DateTime.UtcNow.Date,DateTime.UtcNow.Date,null,default);Assert.Contains("cost-currency-mismatch",Assert.Single(usd.Items).Reasons);
        Assert.Empty((await reader.ReadAsync(1,20,"EGP",DateTime.UtcNow.Date.AddDays(-2),DateTime.UtcNow.Date.AddDays(-1),null,default)).Items);
    }
    [Fact] public async Task Legacy_sql_archive_accepts_only_cost_additions_without_inventing_history()
    {
        await using var db=new ShopContext(_options);
        if(!db.Database.IsSqlServer())return; // Run explicitly with SHOP_TEST_SQLSERVER for archive provider coverage.
        await Save(30);int order=await CreateOrder();await Change(order,FulfillmentStatus.Delivered);
        var archive=await SqlServerDataArchive.ExportAsync(db.Database.GetConnectionString()!,"dbo");
        static string Hash(List<string?[]> rows)=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join("\n",rows.Select(r=>System.Text.Json.JsonSerializer.Serialize(r)).OrderBy(r=>r,StringComparer.Ordinal)))));
        static SqlServerDataArchive.Table Remove(SqlServerDataArchive.Table table,string[] names){
            var indices=Enumerable.Range(0,table.Columns.Length).Where(i=>!names.Contains(table.Columns[i])).ToArray();
            var rows=table.Rows.Select(r=>indices.Select(i=>r[i]).ToArray()).ToList();
            return table with {Columns=indices.Select(i=>table.Columns[i]).ToArray(),Rows=rows,Sha256=Hash(rows)};
        }
        var legacy=archive with {Tables=archive.Tables.Select(t=>Remove(t,t.Name is "Products" or "ProductVariants"?new[]{"UnitCost","CostCurrencyCode","CostVersion"}:t.Name=="OrderItems"?new[]{"UnitCostSnapshot","CostCurrencySnapshot","CostCapturedAtUtc"}:Array.Empty<string>())).ToList()};
        await SqlServerDataArchive.ImportAsync(db.Database.GetConnectionString()!,"dbo",legacy);
        db.ChangeTracker.Clear();var product=(await db.Products.FindAsync(_product))!;
        Assert.Equal(18,product.StockQuantity);Assert.Null(product.UnitCost);Assert.Equal(0,product.CostVersion);
        Assert.Null((await db.OrderItems.SingleAsync(i=>i.OrderId==order)).CostCapturedAtUtc);
        var invalid=legacy with {Tables=legacy.Tables.Select(t=>t.Name=="Products"?Remove(t,new[]{"Name"}):t).ToList()};
        await Assert.ThrowsAsync<InvalidOperationException>(()=>SqlServerDataArchive.ImportAsync(db.Database.GetConnectionString()!,"dbo",invalid));
        db.ChangeTracker.Clear();Assert.Equal(18,(await db.Products.FindAsync(_product))!.StockQuantity);Assert.Equal(archive.Tables.Single(t=>t.Name=="Orders").Rows.Count,await db.Orders.CountAsync());
    }
    private sealed class Mail:IEmailService{
        public Task SendAsync(string a,string b,string c)=>Task.CompletedTask;
        public Task SendOrderSummaryAsync(Order o,StoreSettings s)=>Task.CompletedTask;
        public Task SendStatusUpdateAsync(Order o,StoreSettings s)=>Task.CompletedTask;
    }
}
