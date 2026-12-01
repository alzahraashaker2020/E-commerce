using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.DAL.Data;
namespace Shop.Api.Security;

public sealed record MerchantAccessView(bool IsOwner, string Username, string RoleName, string[] Permissions);
public sealed class MerchantAccess
{
    public static readonly string[] Permissions = { "catalog.view", "catalog.manage", "orders.view", "orders.manage", "customers.view", "customers.manage", "shipping.view", "shipping.manage", "finance.view", "finance.manage", "returns.view", "returns.manage", "reports.view", "discounts.manage", "design.manage", "settings.view", "settings.manage", "notifications.manage", "activity.view", "costs.view", "costs.manage", "profitability.view", "marketing.manage" };
    private readonly ShopContext _db; private readonly IHttpContextAccessor _http;
    private Task<MerchantAccessView?>? _value;
    public MerchantAccess(ShopContext db, IHttpContextAccessor http) { _db = db; _http = http; }
    public Task<MerchantAccessView?> Read() => _value ??= ReadCore();
    private async Task<MerchantAccessView?> ReadCore()
    {
        var principal = _http.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true || !principal.IsInRole("Merchant") || !int.TryParse(principal.FindFirstValue("actor_id"), out int id)) return null;
        var user = await _db.AdminUsers.AsNoTracking().Include(a => a.Role).Include(a => a.StaffMembership).ThenInclude(m => m!.StaffRole).SingleOrDefaultAsync(a => a.Id == id && a.IsActive);
        if (user?.Role?.Name is "Admin" or "Merchant") return new(true, user.Username, "Owner", Permissions);
        var member = user?.StaffMembership;
        if (user?.Role?.Name != "MerchantStaff" || member?.StaffRole is null || member.SecurityStamp != principal.FindFirstValue("merchant_staff_stamp")) return null;
        try { return new(false, user.Username, member.StaffRole.Name, Normalize(JsonSerializer.Deserialize<string[]>(member.StaffRole.PermissionsJson) ?? Array.Empty<string>())); }
        catch (JsonException) { return null; }
    }
    public static string[] Normalize(IEnumerable<string> input)
    {
        var set = input.Where(p => Permissions.Contains(p, StringComparer.Ordinal)).ToHashSet(StringComparer.Ordinal);
        foreach (var prefix in new[] { "catalog", "orders", "shipping", "finance", "returns", "settings", "costs", "customers" }) if (set.Contains(prefix + ".manage")) set.Add(prefix + ".view");
        if (set.Overlaps(new[] { "shipping.view", "finance.view", "returns.view" })) set.Add("orders.view");
        return set.OrderBy(p => p, StringComparer.Ordinal).ToArray();
    }
    public static bool Allows(MerchantAccessView? access, params string[] any) => access is not null && (access.IsOwner || any.Any(p => access.Permissions.Contains(p, StringComparer.Ordinal)));
}
