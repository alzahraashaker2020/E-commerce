using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Tenancy;
using Shop.Application.Orders;
using Shop.BLL.Response_VM;
using Shop.BLL.Security;
using Shop.SL.TokenManager;
namespace Shop.Api.Controllers;

[ApiController,Route("api/carrier")]
public sealed class CarrierController : ControllerBase
{
    private readonly PlatformContext _platform;private readonly IPasswordHasherService _passwords;private readonly ITokenService _tokens;private readonly ICarrierDispatchService _dispatch;
    public CarrierController(PlatformContext platform,IPasswordHasherService passwords,ITokenService tokens,ICarrierDispatchService dispatch){_platform=platform;_passwords=passwords;_tokens=tokens;_dispatch=dispatch;}
    private string Carrier=>User.FindFirst("carrier_id")!.Value;
    [HttpPost("auth/login"),Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("AccountRegistration")]
    public async Task<IActionResult> Login(CarrierSignInRequest r)
    {
        Response.Headers.CacheControl="no-store";string name=r.Username.Trim().ToLowerInvariant();
        var c=await _platform.ShippingCompanies.AsNoTracking().SingleOrDefaultAsync(c=>c.Username==name&&c.IsActive);
        if(c is null||!_passwords.Verify(c.PasswordHash,r.Password))return Unauthorized(ApiResponse<object>.Fail("Invalid credentials",401));
        var t=_tokens.GenerateCarrierToken(c.Id,c.Username,c.SecurityStamp);return Ok(ApiResponse<object>.Ok(new{t.Token,t.Expires,c.Name,c.Id,role="Carrier"}));
    }
    [Authorize(Roles="Carrier"),HttpGet("jobs")]
    public async Task<IActionResult> Jobs(string? storeId=null,int page=1,string view="all",string? area=null){Response.Headers.CacheControl="no-store";return Ok(ApiResponse<object>.Ok(await _dispatch.Opportunities(Carrier,string.IsNullOrWhiteSpace(storeId)?null:storeId,page,HttpContext.RequestAborted,view,area)));}
    [Authorize(Roles="Carrier"),HttpGet("stores/{storeId}/jobs/{id}")]
    public async Task<IActionResult> Detail(string storeId,string id){Response.Headers.CacheControl="no-store";var d=await _dispatch.CarrierRead(Carrier,storeId,id,HttpContext.RequestAborted);return d is null?NotFound(ApiResponse<object>.Fail("Shipment unavailable.",404)):Ok(ApiResponse<object>.Ok(d));}
    [Authorize(Roles="Carrier"),HttpPost("stores/{storeId}/jobs/{id}")]
    public async Task<IActionResult> Action(string storeId,string id,CarrierCommand command){Response.Headers.CacheControl="no-store";var r=await _dispatch.CarrierApply(Carrier,storeId,id,command,HttpContext.RequestAborted);return StatusCode(r.Status,r.Status==200?ApiResponse<object>.Ok(r.Data!):ApiResponse<object>.Fail(r.Message,r.Status));}
    public sealed class CarrierSignInRequest{[Required,MaxLength(100)]public string Username{get;set;}="";[Required,MaxLength(200)]public string Password{get;set;}="";}
}
