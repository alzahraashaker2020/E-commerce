namespace Shop.DAL.Models;

/// <summary>Immutable status names captured when a transition commits.</summary>
public sealed class OrderStatusEvent
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public int OrderId { get; set; }
    public string FromStatus { get; set; } = "";
    public string ToStatus { get; set; } = "";
    public DateTime ChangedAtUtc { get; set; }
}
