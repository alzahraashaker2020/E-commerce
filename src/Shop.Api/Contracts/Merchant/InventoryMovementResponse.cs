namespace Shop.Api.Contracts.Merchant;

public sealed record InventoryMovementResponse(string Id, int ProductId, int? VariantId, string ProductName,
    string VariantLabel, string Sku, int QuantityBefore, int Change, int QuantityAfter, string Kind, string Reason,
    string ActorId, string ActorName, string ActorRole, int? OrderId, string OrderNumber, string Reference, DateTime CreatedAtUtc);
