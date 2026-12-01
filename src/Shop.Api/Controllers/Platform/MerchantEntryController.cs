using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Security;
using Shop.Api.Tenancy;
using Shop.BLL.Response_VM;
using Shop.BLL.Security;
using Shop.DAL.Data;

namespace Shop.Api.Controllers.Platform;

[ApiController, Route("api/platform/merchant-entry"), EnableRateLimiting("AccountRegistration")]
public sealed class MerchantEntryController : ControllerBase
{
    public sealed record Credentials([Required, MaxLength(200)] string Username, [Required, MaxLength(500)] string Password);
    [HttpPost]
    public async Task<IActionResult> Login(Credentials request, [FromServices] PlatformContext platform,
        [FromServices] IConfiguration config, [FromServices] IPasswordHasherService passwords,
        [FromServices] ILogger<MerchantEntryController> logger, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var matches = new List<object>();
        var identity = request.Username.Trim().ToLowerInvariant();
        try
        {
            // Read current tenant accounts, never the application's original password hash.
            foreach (var store in await platform.Stores.AsNoTracking().Where(s => s.State == "Active").ToListAsync(ct))
            {
                var options = new DbContextOptionsBuilder<ShopContext>();
                StoreConnections.Configure(options, config, store.ConnectionKey);
                await using var db = new ShopContext(options.Options);
                var users = await db.AdminUsers.AsNoTracking().Include(u => u.Role).Include(u => u.StaffMembership)
                    .Where(u => u.Username.ToLower() == identity || u.Email.ToLower() == identity).ToListAsync(ct);
                var verified = users.Where(u => passwords.Verify(u.PasswordHash, request.Password)).ToList();
                // Ambiguous username/email collisions never select an arbitrary account.
                if (verified.Count == 1)
                {
                    var user = verified[0];
                    if (user.IsActive && (user.Role?.Name is "Admin" or "Merchant" || user.Role?.Name == "MerchantStaff" && user.StaffMembership != null))
                        matches.Add(new { store.Name, store.Host, Code = MerchantEntryTickets.Issue(store.Id, user.Id, user.PasswordHash) });
                }
            }
        }
        catch (Exception ex) when (ex is System.Data.Common.DbException or InvalidOperationException)
        {
            logger.LogError(ex, "Merchant entry storage unavailable");
            return StatusCode(503, ApiResponse<object>.Fail("Sign-in is temporarily unavailable. Please try again.", 503));
        }
        return matches.Count == 0 ? Unauthorized(ApiResponse<object>.Fail("Invalid credentials.", 401))
            : Ok(ApiResponse<object>.Ok(new { Stores = matches }));
    }
}
