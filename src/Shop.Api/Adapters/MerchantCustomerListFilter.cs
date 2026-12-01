using Shop.DAL.Models;

namespace Shop.Api.Adapters;

public static class MerchantCustomerListFilter
{
    public static IQueryable<Customer> Apply(IQueryable<Customer> query, string? search, bool? marketingConsent)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(c => c.FullName.ToLower().Contains(term) || c.Email.ToLower().Contains(term) ||
                (c.Phone != null && c.Phone.Contains(term)));
        }
        if (marketingConsent.HasValue) query = query.Where(c => c.MarketingConsent == marketingConsent.Value);
        return query;
    }
}
