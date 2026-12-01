using Microsoft.EntityFrameworkCore;
using Shop.Api.Contracts.Merchant;
using Shop.DAL.Data;

namespace Shop.Api.Adapters;

/// <summary>Read-only projection from the already resolved tenant context. Never exposes account entities or tracking proofs.</summary>
public sealed class MerchantOrderDetailsReader
{
    private readonly ShopContext _db;
    public MerchantOrderDetailsReader(ShopContext db) => _db = db;
    public async Task<OrderDetailsResponse?> ReadAsync(int id, CancellationToken ct)
    {
        var o = await _db.Orders.AsNoTracking().Include(x => x.Customer).Include(x => x.StatusDefinition)
            .Include(x => x.Items).ThenInclude(x => x.Product).ThenInclude(x => x!.Images)
            .Include(x => x.Items).ThenInclude(x => x.Variant).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return null;
        var events = await _db.OrderStatusEvents.AsNoTracking().Where(x => x.OrderId == id)
            .OrderBy(x => x.ChangedAtUtc).ThenBy(x => x.Id)
            .ToListAsync(ct);
        var history = events.Select(x => new OrderDetailsEvent(x.Id, x.FromStatus, x.ToStatus, DateTime.SpecifyKind(x.ChangedAtUtc, DateTimeKind.Utc))).ToList();
        return new(o.Id, o.OrderNumber, DateTime.SpecifyKind(o.PlacedAt, DateTimeKind.Utc), o.StatusDefinition?.Name ?? o.Status.ToString(), o.StatusDefinitionId,
            o.GuestName ?? o.Customer?.FullName ?? "", o.GuestEmail ?? o.Customer?.Email ?? "", o.ContactPhone,
            o.AddressLine1, o.AddressLine2, o.City, o.StateRegion, o.PostalCode, o.Country,
            o.CurrencyCode, o.Subtotal, o.DiscountTotal, o.Tax, o.ShippingTotal, o.Total,
            o.PaymentMethod.ToString(), o.PaymentStatus.ToString(),
            o.Items.OrderBy(x => x.Id).Select(x => new OrderDetailsLine(x.Id, x.ProductId, x.VariantId,
                x.ProductNameSnapshot, x.SizeSnapshot, x.ColorSnapshot,
                x.Variant?.ImageUrls.FirstOrDefault() ?? x.Variant?.ImageUrl ?? x.Product?.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).FirstOrDefault()?.Url,
                x.Quantity, x.UnitPrice, x.LineTotal)).ToList(), history);
    }
}
