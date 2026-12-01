using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Application.Orders;
using Shop.DAL.Data;
using Shop.DAL.Models;

namespace Shop.Infrastructure.Orders;

/// <summary>Tenant-local shipping and manual COD journal. Never mutates fulfillment, stock, checkout totals or refunds.</summary>
public sealed class OrderShippingService : IOrderShippingService
{
    private readonly ShopContext _db;
    public OrderShippingService(ShopContext db) => _db=db;
    private static ShippingCommand Normalize(ShippingCommand c) => c with {
        RequestKey=Guid.TryParse(c.RequestKey,out var key)?key.ToString():"", Action=c.Action?.Trim()??"",
        CarrierName=c.CarrierName?.Trim()??"",TrackingNumber=c.TrackingNumber?.Trim()??"",
        Reference=c.Reference?.Trim()??"",Notes=c.Notes?.Trim()??"",ReversesEventId=c.ReversesEventId?.Trim()??"" };
    private static ShippingView View(Order o, OrderShipment? s, IReadOnlyList<OrderShippingEvent> events)
    {
        decimal collected=events.Where(e=>e.Kind is "Collect" or "Direct" or "ReverseCollect" or "ReverseDirect").Sum(e=>e.Amount);
        decimal remitted=events.Where(e=>e.Kind is "Remit" or "Direct" or "ReverseRemit" or "ReverseDirect").Sum(e=>e.Amount);
        decimal fees=events.Sum(e=>e.Fees);
        bool cash=o.PaymentMethod==PaymentMethod.Cash;
        return new(s?.Version??0,s?.CarrierName??"",s?.TrackingNumber??"",s?.ShippingCost??0,o.Status==OrderStatus.Shipped,
            cash && o.Status==OrderStatus.Delivered,cash?o.Total:0,collected,remitted,fees,remitted-fees,
            cash?o.Total-collected:0,collected-remitted,
            events.OrderByDescending(e=>e.CreatedAtUtc).ThenBy(e=>e.Id).Select(e=>new ShippingLedgerEntry(e.Id,e.Kind,e.Amount,e.Fees,e.Reference,e.Notes,e.ReversesEventId,
                e.CarrierName,e.TrackingNumber,e.ShippingCost,e.Actor,DateTime.SpecifyKind(e.CreatedAtUtc,DateTimeKind.Utc))).ToList());
    }
    public async Task<ShippingView?> ReadAsync(int id, CancellationToken ct=default)
    {
        var order=await _db.Orders.AsNoTracking().SingleOrDefaultAsync(o=>o.Id==id,ct);
        if(order is null)return null;
        var shipment=await _db.OrderShipments.AsNoTracking().SingleOrDefaultAsync(s=>s.OrderId==id,ct);
        var events=await _db.OrderShippingEvents.AsNoTracking().Where(e=>e.OrderId==id).ToListAsync(ct);
        return View(order,shipment,events);
    }
    public async Task<ShippingOutcome> ApplyAsync(int id, ShippingCommand request, string actor, CancellationToken ct=default)
    {
        var c=Normalize(request);
        string hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(c))));
        try
        {
            await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
            var order=await _db.Orders.AsNoTracking().SingleOrDefaultAsync(o=>o.Id==id,ct);
            if(order is null)return new(404,"Order not found");
            // Acquire an update/range lock before reading the journal on SQL Server, avoiding
            // shared-lock conversion deadlocks between concurrent receipts for the same order.
            var shipment=_db.Database.IsSqlServer()
                ? await _db.OrderShipments.FromSqlInterpolated($"SELECT * FROM OrderShipments WITH (UPDLOCK,HOLDLOCK) WHERE OrderId={id}").SingleOrDefaultAsync(ct)
                : await _db.OrderShipments.SingleOrDefaultAsync(s=>s.OrderId==id,ct);
            var events=await _db.OrderShippingEvents.AsNoTracking().Where(e=>e.OrderId==id).ToListAsync(ct);
            var current=View(order,shipment,events);
            var replay=events.FirstOrDefault(e=>e.RequestKey==c.RequestKey);
            if(replay is not null)return replay.RequestHash==hash ? new(200,"",current) : new(409,"This request key was already used for different data.");
            if(c.Version!=current.Version)return new(409,"Shipping data changed. Refresh the order and try again.");
            string? error=ShippingPolicy.Validate(c,current.CanCollect,order.Status.ToString(),current.Expected,current.Collected,current.Remitted);
            if(error is not null)return new(400,error);
            if(shipment is null){shipment=new(){OrderId=id};_db.OrderShipments.Add(shipment);}
            string kind=c.Action;decimal amount=c.Amount,fees=c.Fees;
            if(c.Action=="Reverse")
            {
                var original=events.FirstOrDefault(e=>e.Id==c.ReversesEventId && e.Kind is "Collect" or "Remit" or "Direct");
                if(original is null || events.Any(e=>e.ReversesEventId==original.Id))return new(409,"This entry is unavailable or was already reversed.");
                if((original.Kind is "Collect" or "Direct") && current.Collected-original.Amount < current.Remitted-(original.Kind=="Direct"?original.Amount:0))
                    return new(409,"Reverse the related remittance before reversing this collection.");
                kind="Reverse"+original.Kind;amount=-original.Amount;fees=-original.Fees;
            }
            else if(c.Action=="Shipment")
            {
                shipment.CarrierName=c.CarrierName;shipment.TrackingNumber=c.TrackingNumber;shipment.ShippingCost=c.ShippingCost;
                amount=0;fees=0;
            }
            else if(c.Action=="DeliveryFailed"){amount=0;fees=0;}
            shipment.Version=checked(shipment.Version+1);
            var entry=new OrderShippingEvent{OrderId=id,RequestKey=c.RequestKey,RequestHash=hash,Kind=kind,Amount=amount,Fees=fees,
                Reference=c.Reference,Notes=c.Notes,ReversesEventId=c.Action=="Reverse"?c.ReversesEventId:"",
                CarrierName=shipment.CarrierName,TrackingNumber=shipment.TrackingNumber,ShippingCost=shipment.ShippingCost,
                Actor=actor.Length<=200?actor:actor[..200],CreatedAtUtc=DateTime.UtcNow};
            _db.OrderShippingEvents.Add(entry);await _db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
            events.Add(entry);return new(200,"",View(order,shipment,events));
        }
        catch(Exception ex) when(Conflict(ex))
        { _db.ChangeTracker.Clear();return new(409,"Shipping data changed. Refresh the order and try again."); }
    }
    private static bool Conflict(Exception error)
    {
        // EF's SQL Server execution strategy can wrap DbUpdateException in InvalidOperationException.
        for(Exception? e=error;e is not null;e=e.InnerException)
            if(e is DbUpdateConcurrencyException || SqlServerSupport.Concurrency(e)
                || e is Microsoft.Data.Sqlite.SqliteException {SqliteErrorCode:5 or 6 or 19}
                || e is Npgsql.PostgresException {SqlState:"40001" or "40P01" or "23505"})return true;
        return false;
    }
    public async Task<CollectionPage> CollectionsAsync(int page,int pageSize,string? currency,string? carrier,CancellationToken ct)
    {
        page=Math.Max(1,Math.Min(page,1000000));pageSize=Math.Clamp(pageSize,1,100);
        var query=_db.Orders.AsNoTracking().Where(o=>o.Status==OrderStatus.Delivered && o.PaymentMethod==PaymentMethod.Cash);
        if(!string.IsNullOrWhiteSpace(currency))query=query.Where(o=>o.CurrencyCode==currency);
        if(!string.IsNullOrWhiteSpace(carrier))query=query.Where(o=>_db.OrderShipments.Any(s=>s.OrderId==o.Id && s.CarrierName==carrier));
        int count=await query.CountAsync(ct);
        var orders=await query.OrderByDescending(o=>o.PlacedAt).ThenByDescending(o=>o.Id).Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);
        var ids=orders.Select(o=>o.Id).ToArray();
        var shipments=await _db.OrderShipments.AsNoTracking().Where(s=>ids.Contains(s.OrderId)).ToDictionaryAsync(s=>s.OrderId,ct);
        var events=await _db.OrderShippingEvents.AsNoTracking().Where(e=>ids.Contains(e.OrderId)).ToListAsync(ct);
        return new(orders.Select(o=>{var v=View(o,shipments.GetValueOrDefault(o.Id),events.Where(e=>e.OrderId==o.Id).ToList());
            return new CollectionRow(o.Id,o.OrderNumber,o.CurrencyCode,v.CarrierName,o.Total,v.Collected,v.Remitted,v.Fees,v.NetReceived,v.CustomerOutstanding,v.CarrierOutstanding);}).ToList(),count,page,pageSize);
    }
}
