using Microsoft.EntityFrameworkCore;
using Shop.Application.Inventory;
using Shop.DAL.Data;
using Shop.DAL.Models;
namespace Shop.Infrastructure.Inventory;

/// <summary>Records audit rows only inside the transaction that changes the stock.</summary>
public sealed class InventoryMovementWriter
{
    private readonly ShopContext _db; private readonly IInventoryActor? _actor;
    public InventoryMovementWriter(ShopContext db, IInventoryActor? actor = null) { _db = db; _actor = actor; }
    public sealed record Pending(Product Product, ProductVariant? Variant, string Name, string Label, string Sku, int Before, int After, string Kind, string Reason);
    private void RequireTransaction() { if (_db.Database.CurrentTransaction is null) throw new InvalidOperationException("Inventory movements require the stock transaction."); }
    private InventoryMovement Create(int product, int? variant, string name, string label, string sku, int before, int after, string kind, string reason) => new() {
        ProductId = product, VariantId = variant, ProductName = name, VariantLabel = label, Sku = sku,
        QuantityBefore = before, QuantityAfter = after, Change = checked(after - before), Kind = kind, Reason = reason,
        ActorId = _actor?.Id ?? "system", ActorName = _actor?.Name ?? "System", ActorRole = _actor?.Role ?? "System", CreatedAtUtc = DateTime.UtcNow
    };
    public List<Pending> CaptureCatalog(string? reason = null)
    {
        RequireTransaction(); _db.ChangeTracker.DetectChanges();
        var result = new List<Pending>(); var products = _db.ChangeTracker.Entries<Product>().ToList();
        string Kind(EntityState state) => state == EntityState.Added ? "Opening" : state == EntityState.Deleted ? "CatalogRemoval" : "CatalogAdjustment";
        string Reason(EntityState state) => !string.IsNullOrWhiteSpace(reason) ? reason.Trim() : state == EntityState.Added ? "Opening stock" : state == EntityState.Deleted ? "Catalog item removed" : "Stock updated in product editor";
        foreach (var entry in products.Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)) {
            int before = entry.State == EntityState.Added || entry.OriginalValues.GetValue<bool>(nameof(Product.HasVariants)) ? 0 : entry.OriginalValues.GetValue<int>(nameof(Product.StockQuantity));
            int after = entry.State == EntityState.Deleted || entry.Entity.HasVariants ? 0 : entry.Entity.StockQuantity;
            if (before != after) result.Add(new(entry.Entity, null, entry.Entity.Name, "", "", before, after, Kind(entry.State), Reason(entry.State)));
        }
        foreach (var entry in _db.ChangeTracker.Entries<ProductVariant>().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList()) {
            int before = entry.State == EntityState.Added ? 0 : entry.OriginalValues.GetValue<int>(nameof(ProductVariant.StockQuantity));
            int after = entry.State == EntityState.Deleted ? 0 : entry.Entity.StockQuantity;
            if (before == after) continue;
            var variant = entry.Entity; var product = variant.Product ?? products.Select(e => e.Entity).Single(p => p.Id == variant.ProductId);
            int? sizeId = entry.State == EntityState.Deleted ? entry.OriginalValues.GetValue<int?>(nameof(ProductVariant.SizeId)) : variant.SizeId;
            int? colorId = entry.State == EntityState.Deleted ? entry.OriginalValues.GetValue<int?>(nameof(ProductVariant.ColorId)) : variant.ColorId;
            string? size = sizeId.HasValue ? _db.Sizes.AsNoTracking().Where(s => s.Id == sizeId).Select(s => s.Name).SingleOrDefault() : null;
            string? color = colorId.HasValue ? _db.Colors.AsNoTracking().Where(s => s.Id == colorId).Select(s => s.Name).SingleOrDefault() : null;
            result.Add(new(product, variant, product.Name, string.Join(" / ", new[] { size, color }.Where(s => !string.IsNullOrEmpty(s))), variant.Sku ?? "", before, after, Kind(entry.State), Reason(entry.State)));
        }
        return result;
    }
    public void SaveCaptured(List<Pending> changes)
    {
        RequireTransaction();
        if (changes.Count == 0) return;
        _db.InventoryMovements.AddRange(changes.Select(c => Create(c.Product.Id, c.Variant?.Id, c.Name, c.Label, c.Sku, c.Before, c.After, c.Kind, c.Reason)));
        _db.SaveChanges();
    }
    public async Task RecordAfterAdjustmentAsync(int productId, int? variantId, int delta, string kind, string reason,
        int? orderId, string orderNumber, string reference, CancellationToken ct)
    {
        RequireTransaction();
        var product = await _db.Products.AsNoTracking().SingleAsync(p => p.Id == productId, ct);
        ProductVariant? variant = variantId.HasValue ? await _db.ProductVariants.AsNoTracking().Include(v => v.Size).Include(v => v.Color).SingleAsync(v => v.Id == variantId && v.ProductId == productId, ct) : null;
        int after = variant?.StockQuantity ?? product.StockQuantity;
        var movement = Create(productId, variantId, product.Name, variant is null ? "" : string.Join(" / ", new[] { variant.Size?.Name, variant.Color?.Name }.Where(s => !string.IsNullOrEmpty(s))), variant?.Sku ?? "", checked(after - delta), after, kind, reason);
        movement.OrderId = orderId; movement.OrderNumber = orderNumber; movement.Reference = reference;
        _db.InventoryMovements.Add(movement); await _db.SaveChangesAsync(ct);
    }
}
