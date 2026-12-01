namespace Shop.Application.Orders;

public sealed record CarrierCommand(int Version,string RequestKey,string Action,string Mode="",string CarrierId="",
    decimal Fee=0,string PickupCity="",string PickupAddress="",string PickupPhone="",int PackageCount=1,string Notes="",string BidId="");
public sealed record CarrierDispatchResult(int Status,string Message,object? Data=null);
public interface ICarrierDispatchService
{
    Task<object?> MerchantRead(string storeId,int orderId,CancellationToken ct);
    Task<CarrierDispatchResult> MerchantApply(string storeId,int orderId,CarrierCommand command,string actor,CancellationToken ct);
    Task<object> Opportunities(string carrierId,string? storeId,int page,CancellationToken ct,string view="all",string? area=null);
    Task<object?> CarrierRead(string carrierId,string storeId,string jobId,CancellationToken ct);
    Task<CarrierDispatchResult> CarrierApply(string carrierId,string storeId,string jobId,CarrierCommand command,CancellationToken ct);
}
public static class CarrierPolicy
{
    public static bool Ready(string state)=>state is "Confirmed" or "Processing" or "ReadyToShip";
    public static bool Private(string state)=>state is "Accepted" or "PickedUp" or "Failed" or "ReportedDelivered";
    public static string? Validate(CarrierCommand c)
    {
        if(c.Version<0||!Guid.TryParse(c.RequestKey,out _))return "Refresh the shipment and try again.";
        if(!ShippingPolicy.Money(c.Fee)||c.PickupCity.Length>120||c.PickupAddress.Length>500||c.PickupPhone.Length>80||c.Notes.Length>1000)return "Invalid carrier shipment fields.";
        if((c.Action=="Publish"||c.Action=="Prepare")&&((c.Action=="Publish"&&c.Mode is not ("Open" or "Direct"))||c.PickupCity.Length==0||c.PickupAddress.Length==0||c.PickupPhone.Length==0||c.PackageCount<1||c.PackageCount>1000))return "Enter pickup contacts, package count and dispatch mode.";
        if(c.Action=="ReportFailed"&&c.Notes.Length==0)return "Enter the delivery failure reason.";
        return null;
    }
}
