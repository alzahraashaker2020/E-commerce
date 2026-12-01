namespace Shop.DAL.Models;

public sealed class CarrierJob
{
    public string Id { get; set; }=Guid.NewGuid().ToString("N");
    public int OrderId { get; set; }
    public string Mode { get; set; }="Open";
    public string State { get; set; }="Offered";
    public string InvitedCarrierId { get; set; }="";
    public string AssignedCarrierId { get; set; }="";
    public string PickupCity { get; set; }="";
    public string PickupAddress { get; set; }="";
    public string PickupPhone { get; set; }="";
    public string Notes { get; set; }="";
    public int PackageCount { get; set; }=1;
    public decimal Fee { get; set; }
    public int Cycle { get; set; }=1;
    public int Version { get; set; }=1;
    public DateTime CreatedAtUtc { get; set; }
}
public sealed class CarrierBid
{
    public string Id { get; set; }=Guid.NewGuid().ToString("N");
    public string JobId { get; set; }="";
    public string CarrierId { get; set; }="";
    public int Cycle { get; set; }
    public decimal Fee { get; set; }
    public bool Withdrawn { get; set; }
}
public sealed class CarrierJobEvent
{
    public string Id { get; set; }=Guid.NewGuid().ToString("N");
    public string JobId { get; set; }="";
    public string Action { get; set; }="";
    public string Actor { get; set; }="";
    public string Notes { get; set; }="";
    public string RequestKey { get; set; }="";
    public string RequestHash { get; set; }="";
    public DateTime CreatedAtUtc { get; set; }
}
