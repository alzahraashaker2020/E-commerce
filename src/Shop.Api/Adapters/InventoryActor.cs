using System.Security.Claims;
using Shop.Application.Inventory;
namespace Shop.Api.Adapters;

public sealed class InventoryActor : IInventoryActor
{
    private readonly IHttpContextAccessor _http;
    public InventoryActor(IHttpContextAccessor http) => _http = http;
    private ClaimsPrincipal? User => _http.HttpContext?.User;
    public string Id => User?.FindFirstValue("actor_id") ?? User?.FindFirstValue("carrier_id") ?? "system";
    public string Name => User?.FindFirstValue("sub") ?? User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "System";
    public string Role => User?.FindFirstValue(ClaimTypes.Role) ?? "System";
}
