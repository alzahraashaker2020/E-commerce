namespace Shop.Api.Contracts.Merchant;

public sealed record OrderDetailsResponse(
    int Id, string OrderNumber, DateTime PlacedAt, string Status, int? StatusId,
    string CustomerName, string Email, string ContactPhone,
    string AddressLine1, string? AddressLine2, string City, string StateRegion, string PostalCode, string Country,
    string CurrencyCode, decimal Subtotal, decimal DiscountTotal, decimal Tax, decimal ShippingTotal, decimal Total,
    string PaymentMethod, string PaymentStatus,
    IReadOnlyList<OrderDetailsLine> Items, IReadOnlyList<OrderDetailsEvent> History);
public sealed record OrderDetailsLine(int Id, int ProductId, int? VariantId, string Name, string? Size, string? Color,
    string? ImageUrl, int Quantity, decimal UnitPrice, decimal LineTotal);
public sealed record OrderDetailsEvent(string Id, string FromStatus, string ToStatus, DateTime ChangedAtUtc);
