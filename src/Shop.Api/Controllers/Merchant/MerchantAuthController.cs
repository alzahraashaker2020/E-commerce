using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Shop.BLL.IRepositories;
using Shop.BLL.Response_VM;
using Shop.BLL.Security;
using Shop.DAL.Models;
using Shop.DAL.ViewModels;
using Shop.SL.TokenManager;

namespace Shop.Api.Controllers.Merchant;

/// <summary>
/// Merchant authentication endpoint at
/// <c>api/merchant/auth/login</c> and is deliberately NOT <c>[Authorize]</c> so callers
/// can obtain a token. Issues a JWT on valid credentials.
/// </summary>
[ApiController]
[Route("api/merchant/auth")]
public class MerchantAuthController : ControllerBase
{
    private readonly IRepoWrapper _repo;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly ITokenService _tokenService;

    /// <summary>
    /// Creates a new <see cref="AuthController"/>.
    /// </summary>
    /// <param name="repo">Unit-of-work repository wrapper.</param>
    /// <param name="passwordHasher">Password hashing/verification service.</param>
    /// <param name="tokenService">JWT token issuer.</param>
    public MerchantAuthController(
        IRepoWrapper repo,
        IPasswordHasherService passwordHasher,
        ITokenService tokenService)
    {
        _repo = repo;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    /// <summary>
    /// Authenticates an admin user and returns a signed JWT. Returns 401 for an
    /// unknown user or bad password (no user/password distinction) and 403 when
    /// the account is inactive.
    /// </summary>
    /// <param name="request">The login credentials.</param>
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthenticateResponse>>> Login(
        [FromBody] AuthenticateRequest request)
    {
        var db = HttpContext.RequestServices.GetRequiredService<Shop.DAL.Data.ShopContext>();
        var identity = request.Username.Trim().ToLowerInvariant();
        var candidates = await db.AdminUsers.Include(u => u.Role).Include(u => u.StaffMembership)
            .Where(u => u.Username.ToLower() == identity || u.Email.ToLower() == identity).ToListAsync();
        var verified = candidates.Where(u => _passwordHasher.Verify(u.PasswordHash, request.Password)).ToList();
        AdminUser? user = verified.Count == 1 ? verified[0] : null;

        // Unknown user or bad password both return the same 401 so the response
        // does not reveal which part was wrong.
        if (user is null || !_passwordHasher.Verify(user.PasswordHash, request.Password))
        {
            return Unauthorized(ApiResponse<AuthenticateResponse>.Fail("Invalid credentials", 401));
        }

        if (!user.IsActive)
        {
            return StatusCode(403, ApiResponse<AuthenticateResponse>.Fail("Account disabled", 403));
        }

        if (user.Role?.Name is not ("Admin" or "Merchant" or "MerchantStaff") ||
            (user.Role.Name == "MerchantStaff" && user.StaffMembership is null))
            return StatusCode(403, ApiResponse<AuthenticateResponse>.Fail("Merchant access required", 403));

        TokenVM token = _tokenService.GenerateToken(user);

        var response = new AuthenticateResponse
        {
            Token = token.Token,
            Expires = token.Expires,
            Username = user.Username,
            Role = "Merchant"
        };

        return Ok(ApiResponse<AuthenticateResponse>.Ok(response));
    }

    public sealed record HandoffRequest(string Code);
    [HttpPost("handoff"), Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("AccountRegistration")]
    public async Task<IActionResult> Handoff(HandoffRequest request,
        [FromServices] Shop.Api.Tenancy.StoreScope scope, [FromServices] Shop.DAL.Data.ShopContext db)
    {
        Response.Headers.CacheControl = "no-store";
        var entry = Shop.Api.Security.MerchantEntryTickets.Consume(request.Code ?? "", scope.StoreId);
        if (entry is null) return Unauthorized(ApiResponse<object>.Fail("Sign-in link expired. Please sign in again.", 401));
        var user = await db.AdminUsers.Include(u => u.Role).Include(u => u.StaffMembership).SingleOrDefaultAsync(u => u.Id == entry.UserId);
        if (user is null || !user.IsActive || user.PasswordHash != entry.PasswordHash ||
            !(user.Role?.Name is "Admin" or "Merchant" || user.Role?.Name == "MerchantStaff" && user.StaffMembership != null))
            return Unauthorized(ApiResponse<object>.Fail("Invalid credentials.", 401));
        var token = _tokenService.GenerateToken(user);
        return Ok(ApiResponse<AuthenticateResponse>.Ok(new AuthenticateResponse { Token = token.Token, Expires = token.Expires, Username = user.Username, Role = "Merchant" }));
    }
}
