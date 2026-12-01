using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Shop.Application.Catalog;
using Shop.Application.Common;
using Shop.Application.Inventory;
using Shop.Application.Orders;
using Shop.Application.Returns;
using Shop.BLL.Email;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Shop.Infrastructure.Catalog;
using Shop.Infrastructure.Orders;
using Shop.Infrastructure.Returns;
using Xunit;
namespace Shop.Infrastructure.Tests.Inventory;

public sealed class InventoryMovementTests : IAsyncLifetime
{
    private DbContextOptions<ShopContext> _options = null!; private int _category;
    public async Task InitializeAsync() {
        var builder = new DbContextOptionsBuilder<ShopContext>();
        if (!SqlServerTestDatabase.Configure(builder)) builder.UseSqlite("Data Source=" + Path.Combine(Path.GetTempPath(), "shop-ledger-" + Guid.NewGuid().ToString("N") + ".db"));
        _options = builder.Options; await using var db = new ShopContext(_options);
        await db.Database.EnsureCreatedAsync(); if (db.Database.IsSqlServer()) SqlServerSchema.Apply(db, true); else SqliteSchemaUpgrade.Apply(db, true);
        _category = await db.Categories.Select(c => c.Id).FirstAsync(); Assert.Empty(await db.InventoryMovements.ToListAsync());
    }
    public Task DisposeAsync() => Task.CompletedTask;
    private ProductInput Input(int quantity) => new() { Name = "Ledger product", CategoryId = _category, IsActive = true, BasePrice = 10, StockQuantity = quantity };
    private ProductManagementService Catalog(ShopContext db) => new(new EfProductCatalogStore(db, new Actor()), new Clock());
    private async Task<(int Product, int Order, int Item)> Order(bool delivered = false) {
        await using var db = new ShopContext(_options);
        var p = new Product { Name = "Order ledger", Slug = Guid.NewGuid().ToString("N"), CategoryId = _category, IsActive = true, StockQuantity = delivered ? 8 : 10, BasePrice = 10 };
        db.Products.Add(p); await db.SaveChangesAsync();
        var status = delivered ? OrderStatus.Delivered : OrderStatus.Pending;
        var o = new Order { OrderNumber = "LED-" + Guid.NewGuid().ToString("N"), Status = status, StatusDefinitionId = await db.OrderStatusDefinitions.Where(s => s.Behavior == status).Select(s => s.Id).FirstAsync(), StockDeducted = delivered, Total = 20, Subtotal = 20,
            Items = new List<OrderItem> { new() { ProductId = p.Id, ProductNameSnapshot = p.Name, Quantity = 2, UnitPrice = 10, LineTotal = 20 } } };
        db.Orders.Add(o); await db.SaveChangesAsync(); return (p.Id, o.Id, o.Items.Single().Id);
    }
    [Fact]
    public async Task Catalog_changes_are_snapshots_and_survive_deletion_without_fabricating_old_history() {
        int id;
        await using (var db = new ShopContext(_options)) {
            var input = Input(4); input.StockChangeReason = "New delivery";
            var created = await Catalog(db).CreateAsync(input, null); Assert.Equal(ProductOutcomeKind.Success, created.Kind); id = created.Id;
        }
        await using (var db = new ShopContext(_options)) {
            var input = Input(7); input.StockChangeReason = "Stock count correction";
            Assert.Equal(ProductOutcomeKind.Success, (await Catalog(db).UpdateAsync(id, input)).Kind);
        }
        await using (var db = new ShopContext(_options)) {
            var input = Input(7); input.Name = "Renamed product"; input.BasePrice = 25;
            Assert.Equal(ProductOutcomeKind.Success, (await Catalog(db).UpdateAsync(id, input)).Kind);
            Assert.Equal(2, await db.InventoryMovements.CountAsync(m => m.ProductId == id));
            Assert.Equal(ProductOutcomeKind.Success, (await Catalog(db).DeleteAsync(id)).Kind);
        }
        await using var verify = new ShopContext(_options);
        var rows = await verify.InventoryMovements.Where(m => m.ProductId == id).OrderBy(m => m.CreatedAtUtc).ToListAsync();
        Assert.Equal(3, rows.Count); Assert.Equal(new[] { 4, 3, -7 }, rows.Select(m => m.Change));
        Assert.Equal("New delivery", rows[0].Reason); Assert.Equal("Ledger product", rows[0].ProductName); Assert.Equal("Renamed product", rows[2].ProductName);
        Assert.All(rows, m => { Assert.Equal(m.QuantityAfter, m.QuantityBefore + m.Change); Assert.Equal("staff-12", m.ActorId); Assert.Equal("Stock manager", m.ActorName); });
        Assert.Null(await verify.Products.FindAsync(id));
    }
    [Fact]
    public async Task Variant_movements_use_generated_ids_and_preserve_size_color_and_sku() {
        int id, variantId; string label;
        await using (var db = new ShopContext(_options)) {
            int size = await db.Sizes.Select(s => s.Id).FirstAsync(), color = await db.Colors.Select(c => c.Id).FirstAsync();
            var input = Input(0); input.HasVariants = true; input.Variants.Add(new() { SizeId = size, ColorId = color, Sku = "LEDGER-SKU", IsActive = true, StockQuantity = 3, Price = 10 });
            var created = await Catalog(db).CreateAsync(input, null); Assert.Equal(ProductOutcomeKind.Success, created.Kind); id = created.Id;
            variantId = await db.ProductVariants.Where(v => v.ProductId == id).Select(v => v.Id).SingleAsync();
            var entry = await db.InventoryMovements.SingleAsync(m => m.ProductId == id); Assert.Equal(variantId, entry.VariantId); Assert.Equal("LEDGER-SKU", entry.Sku); Assert.NotEmpty(entry.VariantLabel); label = entry.VariantLabel;
            input.Variants[0].Id = variantId; input.Variants[0].StockQuantity = 5;
            Assert.Equal(ProductOutcomeKind.Success, (await Catalog(db).UpdateAsync(id, input)).Kind);
            Assert.Equal(ProductOutcomeKind.Success, (await Catalog(db).DeleteAsync(id)).Kind);
        }
        await using var verify = new ShopContext(_options);
        var entries = await verify.InventoryMovements.Where(m => m.ProductId == id).OrderBy(m => m.CreatedAtUtc).ToListAsync();
        Assert.Equal(new[] { 3, 2, -5 }, entries.Select(m => m.Change)); Assert.All(entries, m => { Assert.Equal(variantId, m.VariantId); Assert.Equal(label, m.VariantLabel); });
        Assert.Empty(await verify.ProductVariants.Where(v => v.ProductId == id).ToListAsync());
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task Ledger_failure_rolls_back_catalog_or_confirmation_stock(bool confirmation) {
        var tuple = await Order();
        var failing = new DbContextOptionsBuilder<ShopContext>(_options).AddInterceptors(new FailLedger()).Options;
        await using (var db = new ShopContext(failing)) {
            if (confirmation) await Assert.ThrowsAsync<InvalidOperationException>(() => new OrderFulfillmentService(new EfOrderFulfillmentStore(db, new Mail(), new Actor())).ChangeStatusAsync(new(tuple.Order, null, FulfillmentStatus.Confirmed)));
            else await Assert.ThrowsAsync<InvalidOperationException>(() => Catalog(db).UpdateAsync(tuple.Product, Input(12)));
        }
        await using var verify = new ShopContext(_options);
        Assert.Equal(10, (await verify.Products.FindAsync(tuple.Product))!.StockQuantity);
        Assert.False((await verify.Orders.FindAsync(tuple.Order))!.StockDeducted);
        Assert.Empty(await verify.InventoryMovements.Where(m => m.ProductId == tuple.Product).ToListAsync());
    }
    [Fact]
    public async Task Confirmation_and_cancellation_replays_record_each_actual_change_once() {
        var tuple = await Order();
        foreach (var status in new[] { FulfillmentStatus.Confirmed, FulfillmentStatus.Confirmed, FulfillmentStatus.Cancelled, FulfillmentStatus.Cancelled }) {
            await using var db = new ShopContext(_options); var result = await new OrderFulfillmentService(new EfOrderFulfillmentStore(db, new Mail(), new Actor())).ChangeStatusAsync(new(tuple.Order, null, status)); Assert.Equal(FulfillmentOutcomeKind.Success, result.Kind);
        }
        await using var verify = new ShopContext(_options);
        var rows = await verify.InventoryMovements.Where(m => m.OrderId == tuple.Order).OrderBy(m => m.CreatedAtUtc).ToListAsync();
        Assert.Equal(new[] { -2, 2 }, rows.Select(m => m.Change)); Assert.Equal(new[] { 10, 8 }, rows.Select(m => m.QuantityBefore)); Assert.Equal(new[] { 8, 10 }, rows.Select(m => m.QuantityAfter)); Assert.All(rows, m => Assert.NotEmpty(m.OrderNumber));
    }
    [Fact]
    public async Task Stale_catalog_save_cannot_overwrite_a_confirmed_orders_stock_or_add_a_false_movement() {
        var tuple = await Order();
        await using var stale = new ShopContext(_options); var store = new EfProductCatalogStore(stale, new Actor()); var draft = (await store.LoadAsync(tuple.Product, default))!;
        await using (var db = new ShopContext(_options)) Assert.Equal(FulfillmentOutcomeKind.Success, (await new OrderFulfillmentService(new EfOrderFulfillmentStore(db, new Mail(), new Actor())).ChangeStatusAsync(new(tuple.Order, null, FulfillmentStatus.Confirmed))).Kind);
        draft.StockQuantity = 12; Assert.Throws<ProductCapacityException>(() => store.Save(draft));
        await using var verify = new ShopContext(_options); Assert.Equal(8, (await verify.Products.FindAsync(tuple.Product))!.StockQuantity);
        Assert.Equal("OrderDeducted", (await verify.InventoryMovements.SingleAsync(m => m.ProductId == tuple.Product)).Kind);
    }
    [Fact]
    public async Task Stale_editor_snapshot_is_rejected_even_when_database_load_happens_after_confirmation() {
        var tuple = await Order();
        await using (var db = new ShopContext(_options)) Assert.Equal(FulfillmentOutcomeKind.Success, (await new OrderFulfillmentService(new EfOrderFulfillmentStore(db, new Mail(), new Actor())).ChangeStatusAsync(new(tuple.Order, null, FulfillmentStatus.Confirmed))).Kind);
        await using (var db = new ShopContext(_options)) {
            var input = Input(10); input.ExpectedStockQuantity = 10; input.BasePrice = 99;
            Assert.Equal(ProductOutcomeKind.Conflict, (await Catalog(db).UpdateAsync(tuple.Product, input)).Kind);
        }
        await using var verify = new ShopContext(_options); Assert.Equal(8, (await verify.Products.FindAsync(tuple.Product))!.StockQuantity);
        Assert.Single(await verify.InventoryMovements.Where(m => m.ProductId == tuple.Product).ToListAsync());
    }
    [Fact]
    public async Task Inspected_return_records_its_reference_once_and_repeated_receive_cannot_restock_again() {
        var tuple = await Order(true); string id;
        await using (var db = new ShopContext(_options)) {
            var service = new ReturnService(new SqlReturnStore(db, new Queue(), new Actor()), new Clock());
            var entry = await service.RequestAsync(tuple.Order, Guid.NewGuid(), tuple.Item, 1, "Wrong size");
            entry = await service.ChangeAsync(entry.Id, entry.Version, "Approve", "Approved", false, 0, "", "staff");
            await service.ChangeAsync(entry.Id, entry.Version, "Receive", "Inspected", true, 0, "", "staff"); id = entry.Id;
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.ChangeAsync(entry.Id, entry.Version, "Receive", "Inspected", true, 0, "", "staff"));
        }
        await using var verify = new ShopContext(_options); var movement = await verify.InventoryMovements.SingleAsync(m => m.Reference == id);
        Assert.Equal("ReturnRestocked", movement.Kind); Assert.Equal(8, movement.QuantityBefore); Assert.Equal(1, movement.Change); Assert.Equal(9, movement.QuantityAfter); Assert.Equal(tuple.Order, movement.OrderId);
    }
    [Fact]
    public async Task Bulk_visibility_and_base_price_preserve_variants_images_cost_and_stock() {
        int id,variant;
        await using(var db=new ShopContext(_options)){
            var input=Input(0);input.HasVariants=true;input.ImageUrls=new(){"/uploads/test.png"};
            input.Variants.Add(new(){SizeId=await db.Sizes.Select(s=>s.Id).FirstAsync(),ColorId=await db.Colors.Select(c=>c.Id).FirstAsync(),StockQuantity=4,Price=15,IsActive=true});
            id=(await Catalog(db).CreateAsync(input,null)).Id;variant=await db.ProductVariants.Where(v=>v.ProductId==id).Select(v=>v.Id).SingleAsync();
            var v=(await db.ProductVariants.FindAsync(variant))!;v.UnitCost=8;v.CostCurrencyCode="EGP";await db.SaveChangesAsync();
        }
        await using(var db=new ShopContext(_options)){
            var service=Catalog(db);
            Assert.Equal(ProductOutcomeKind.Invalid,(await service.BulkUpdateAsync(new(){ProductIds=new(){id},NewPrice=-1})).Kind);
            Assert.Equal(ProductOutcomeKind.Invalid,(await service.BulkUpdateAsync(new(){ProductIds=new(){id}})).Kind);
            Assert.Equal(ProductOutcomeKind.Success,(await service.BulkUpdateAsync(new(){ProductIds=new(){id},IsActive=false,NewPrice=30})).Kind);
        }
        await using var verify=new ShopContext(_options);var product=await verify.Products.Include(p=>p.Variants).Include(p=>p.Images).SingleAsync(p=>p.Id==id);
        Assert.False(product.IsActive);Assert.Equal(30m,product.BasePrice);Assert.Single(product.Images);
        var row=Assert.Single(product.Variants);Assert.Equal(variant,row.Id);Assert.Equal(15m,row.Price);Assert.Equal(4,row.StockQuantity);Assert.Equal(8m,row.UnitCost);Assert.True(row.IsActive);
        Assert.Single(await verify.InventoryMovements.Where(m=>m.ProductId==id).ToListAsync());
    }
    private sealed class Actor : IInventoryActor { public string Id => "staff-12"; public string Name => "Stock manager"; public string Role => "Merchant"; }
    private sealed class Clock : IClock { public DateTime UtcNow => DateTime.UtcNow; }
    private sealed class Mail : IEmailService { public Task SendAsync(string to, string subject, string body) => Task.CompletedTask; public Task SendOrderSummaryAsync(Order order, StoreSettings settings) => Task.CompletedTask; public Task SendStatusUpdateAsync(Order order, StoreSettings settings) => Task.CompletedTask; }
    private sealed class Queue : IEmailOutbox { public Task EnqueueAsync(string to, string subject, string body, string? fileName = null, DateTime? expiresAtUtc = null) => Task.CompletedTask; }
    private sealed class FailLedger : SaveChangesInterceptor {
        private static void Check(DbContext? db) { if (db!.ChangeTracker.Entries<InventoryMovement>().Any(e => e.State == EntityState.Added)) throw new InvalidOperationException("Injected ledger failure"); }
        public override InterceptionResult<int> SavingChanges(DbContextEventData data, InterceptionResult<int> result) { Check(data.Context); return result; }
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data, InterceptionResult<int> result, CancellationToken ct = default) { Check(data.Context); return ValueTask.FromResult(result); }
    }
}
