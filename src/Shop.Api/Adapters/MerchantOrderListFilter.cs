using Shop.DAL.Models;

namespace Shop.Api.Adapters;

/// <summary>Read-only filters applied to the already tenant-scoped order query before counting/paging.</summary>
public static class MerchantOrderListFilter
{
    public static IQueryable<Order> Apply(IQueryable<Order> query, string? search,
        int? statusId, PaymentStatus? paymentStatus, DateTime? fromDate, DateTime? toDate)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(o => o.OrderNumber.ToLower().Contains(term) ||
                (o.GuestName != null && o.GuestName.ToLower().Contains(term)) ||
                (o.GuestEmail != null && o.GuestEmail.ToLower().Contains(term)) ||
                o.ContactPhone.Contains(term) ||
                (o.Customer != null && (o.Customer.FullName.ToLower().Contains(term) || o.Customer.Email.ToLower().Contains(term))));
        }
        if (statusId.HasValue) query = query.Where(o => o.StatusDefinitionId == statusId.Value);
        if (paymentStatus.HasValue) query = query.Where(o => o.PaymentStatus == paymentStatus.Value);
        if (fromDate.HasValue) query = query.Where(o => o.PlacedAt >= fromDate.Value.Date);
        if (toDate.HasValue)
        {
            var endExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(o => o.PlacedAt < endExclusive);
        }
        return query;
    }
}
