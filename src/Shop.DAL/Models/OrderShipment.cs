namespace Shop.DAL.Models;

/// <summary>Operational shipping details; customer checkout charges remain on Order.</summary>
public sealed class OrderShipment
{
    public int OrderId { get; set; }
    public string CarrierName { get; set; } = "";
    public string TrackingNumber { get; set; } = "";
    public decimal ShippingCost { get; set; }
    public int Version { get; set; }
}

/// <summary>Append-only delivery and COD ledger. Amounts are in the order's currency.</summary>
public sealed class OrderShippingEvent
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public int OrderId { get; set; }
    public string RequestKey { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public string Kind { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal Fees { get; set; }
    public string Reference { get; set; } = "";
    public string Notes { get; set; } = "";
    public string ReversesEventId { get; set; } = "";
    public string CarrierName { get; set; } = "";
    public string TrackingNumber { get; set; } = "";
    public decimal ShippingCost { get; set; }
    public string Actor { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}
