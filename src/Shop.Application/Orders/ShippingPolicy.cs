namespace Shop.Application.Orders;

public sealed record ShippingCommand(int Version, string RequestKey, string Action,
    string CarrierName = "", string TrackingNumber = "", decimal ShippingCost = 0,
    decimal Amount = 0, decimal Fees = 0, string Reference = "", string Notes = "", string ReversesEventId = "");
public sealed record ShippingLedgerEntry(string Id, string Kind, decimal Amount, decimal Fees, string Reference,
    string Notes, string ReversesEventId, string CarrierName, string TrackingNumber, decimal ShippingCost, string Actor, DateTime CreatedAtUtc);
public sealed record ShippingView(int Version, string CarrierName, string TrackingNumber, decimal ShippingCost,
    bool CanRecordFailure, bool CanCollect, decimal Expected, decimal Collected, decimal Remitted, decimal Fees, decimal NetReceived,
    decimal CustomerOutstanding, decimal CarrierOutstanding, IReadOnlyList<ShippingLedgerEntry> Events);
public sealed record ShippingOutcome(int Status, string Message, ShippingView? Data = null);
public sealed record CollectionRow(int Id,string OrderNumber,string CurrencyCode,string CarrierName,decimal Total,
    decimal Collected,decimal Remitted,decimal Fees,decimal NetReceived,decimal CustomerOutstanding,decimal CarrierOutstanding);
public sealed record CollectionPage(IReadOnlyList<CollectionRow> Items,int TotalCount,int Page,int PageSize);
public interface IOrderShippingService
{
    Task<ShippingView?> ReadAsync(int id,CancellationToken ct=default);
    Task<ShippingOutcome> ApplyAsync(int id,ShippingCommand request,string actor,CancellationToken ct=default);
    Task<CollectionPage> CollectionsAsync(int page,int pageSize,string? currency,string? carrier,CancellationToken ct);
}

public static class ShippingPolicy
{
    public static bool Money(decimal value) => value >= 0 && value <= 999999999999m && decimal.Round(value, 2) == value;
    public static string? Validate(ShippingCommand c, bool deliveredCash, string fulfillment, decimal expected, decimal collected, decimal remitted)
    {
        if (c.Version < 0 || !Guid.TryParse(c.RequestKey, out _)) return "Refresh the order and use a valid request key.";
        if (c.CarrierName.Length > 160 || c.TrackingNumber.Length > 160 || c.Reference.Length > 200 || c.Notes.Length > 1000)
            return "Shipping fields exceed the allowed length.";
        if (!Money(c.ShippingCost) || !Money(c.Amount) || !Money(c.Fees)) return "Enter non-negative amounts with at most two decimal places.";
        if (c.Action == "Shipment")
            return c.CarrierName.Length == 0 ? "Enter the carrier name or direct delivery." : null;
        if (c.Action == "DeliveryFailed")
            return fulfillment != "Shipped" ? "Record delivery failure only for a shipped order." :
                c.Notes.Length == 0 ? "Enter the delivery failure reason." : null;
        if (c.Action == "Collect" || c.Action == "Direct")
        {
            if (!deliveredCash) return "Record cash collection only after delivery of a cash order.";
            if (c.Amount <= 0 || c.Amount > expected - collected) return "Collection exceeds the outstanding customer amount.";
            if (c.Fees != 0) return "Record carrier fees with the remittance.";
        }
        else if (c.Action == "Remit")
        {
            if (!deliveredCash) return "Record cash collection only after delivery of a cash order.";
            if (c.Amount <= 0 || c.Amount > collected - remitted || c.Fees > c.Amount) return "Remittance exceeds the carrier balance or contains invalid fees.";
        }
        else if (c.Action != "Reverse") return "Unknown shipping action.";
        if (c.Reference.Length == 0) return "Enter a receipt or transfer reference.";
        if (c.Action == "Reverse" && c.Notes.Length == 0) return "Enter the correction reason.";
        return null;
    }
}
