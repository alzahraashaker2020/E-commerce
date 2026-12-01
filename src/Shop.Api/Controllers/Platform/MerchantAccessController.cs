using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Tenancy;
using Shop.BLL.Response_VM;

namespace Shop.Api.Controllers.Platform;

// Resolves an explicitly entered public store address, not account credentials.
[ApiController, Route("api/platform/merchant-access"), EnableRateLimiting("Marketplace")]
public sealed class MerchantAccessController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Resolve([FromQuery, Required, MaxLength(253)] string host,
        [FromServices] PlatformContext registry, [FromServices] IConfiguration config)
    {
        Response.Headers.CacheControl = "no-store";
        host = host.Trim().TrimEnd('.').ToLowerInvariant();
        if (Uri.CheckHostName(host) != UriHostNameType.Dns ||
            host.Equals(config["Platform:PublicHost"] ?? "platform.localhost", StringComparison.OrdinalIgnoreCase))
            return BadRequest(ApiResponse<object>.Fail("Enter your store website address, not the platform address.", 400));

        var store = await registry.Stores.AsNoTracking()
            .Where(s => s.Host == host && s.State == "Active")
            .Select(s => new { s.Host }).SingleOrDefaultAsync(HttpContext.RequestAborted);
        if (store is null)
            return NotFound(ApiResponse<object>.Fail("Store unavailable. Check the store address or contact platform support.", 404));

        return Ok(ApiResponse<object>.Ok(store));
    }
}
