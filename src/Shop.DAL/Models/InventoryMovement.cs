namespace Shop.DAL.Models;

/// <summary>Immutable stock change; snapshot IDs intentionally have no catalog/order foreign keys.</summary>
public sealed class InventoryMovement
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public string ProductName { get; set; } = "";
    public string VariantLabel { get; set; } = "";
    public string Sku { get; set; } = "";
    public int QuantityBefore { get; set; }
    public int Change { get; set; }
    public int QuantityAfter { get; set; }
    public string Kind { get; set; } = "";
    public string Reason { get; set; } = "";
    public string ActorId { get; set; } = "";
    public string ActorName { get; set; } = "";
    public string ActorRole { get; set; } = "";
    public int? OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public string Reference { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
