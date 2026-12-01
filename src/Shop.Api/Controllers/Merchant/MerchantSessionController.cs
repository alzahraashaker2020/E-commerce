using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Security;
using Shop.BLL.Response_VM;
using Shop.BLL.Security;
using Shop.DAL.Data;
namespace Shop.Api.Controllers.Merchant;

[ApiController, Authorize(Roles = "Merchant"), Route("api/merchant/session")]
public sealed class MerchantSessionController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromServices] MerchantAccess access) {
        Response.Headers.CacheControl = "no-store"; var value = await access.Read();
        return value is null ? Unauthorized() : Ok(ApiResponse<MerchantAccessView>.Ok(value));
    }
    public sealed class PasswordBody {
        [Required, MaxLength(128)] public string CurrentPassword { get; set; } = "";
        [Required, MinLength(12), MaxLength(128)] public string NewPassword { get; set; } = "";
    }
    [HttpPut("password")]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("AccountRecovery")]
    public async Task<IActionResult> Password(PasswordBody body, [FromServices] ShopContext db, [FromServices] IPasswordHasherService passwords)
    {
        if (!int.TryParse(User.FindFirstValue("actor_id"), out int id)) return Unauthorized();
        var user = await db.AdminUsers.Include(a => a.StaffMembership).Include(a => a.Role).SingleOrDefaultAsync(a => a.Id == id && a.IsActive);
        // Owner password/session behavior is deliberately unchanged in this slice.
        if (user?.Role?.Name != "MerchantStaff" || user.StaffMembership is null) return StatusCode(403, ApiResponse<object>.Fail("This password screen is for employee accounts.", 403));
        if (!passwords.Verify(user.PasswordHash, body.CurrentPassword)) return BadRequest(ApiResponse<object>.Fail("Current password is incorrect.", 400));
        user.PasswordHash = passwords.Hash(body.NewPassword); user.StaffMembership.SecurityStamp = Guid.NewGuid().ToString("N");
        try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { return Conflict(ApiResponse<object>.Fail("Employee changed. Reload before saving.", 409)); }
        return Ok(ApiResponse<object>.Ok(new { signInAgain = true }));
    }
}
