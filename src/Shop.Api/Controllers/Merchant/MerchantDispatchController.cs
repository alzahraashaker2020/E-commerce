using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Tenancy;
using Shop.Application.Orders;
using Shop.BLL.Response_VM;
namespace Shop.Api.Controllers.Merchant;

[ApiController,Authorize(Roles="Merchant"),Route("api/merchant")]
public sealed class MerchantDispatchController : ControllerBase
{
    private readonly ICarrierDispatchService _dispatch;private readonly StoreScope _scope;private readonly PlatformContext _platform;private readonly DeploymentProfile _profile;
    public MerchantDispatchController(ICarrierDispatchService dispatch,StoreScope scope,PlatformContext platform,DeploymentProfile profile){_dispatch=dispatch;_scope=scope;_platform=platform;_profile=profile;}
    [HttpGet("shipping-companies")]
    public async Task<IActionResult> Companies(){Response.Headers.CacheControl="no-store";if(!_profile.SaasEnabled)return NotFound();return Ok(ApiResponse<object>.Ok(await _platform.ShippingCompanies.AsNoTracking().Where(c=>c.IsActive).OrderBy(c=>c.Name).Select(c=>new{c.Id,c.Name,c.Phone,c.Coverage}).ToListAsync()));}
    [HttpGet("orders/{id:int}/dispatch")]
    public async Task<IActionResult> Read(int id){Response.Headers.CacheControl="no-store";var r=await _dispatch.MerchantRead(_scope.StoreId,id,HttpContext.RequestAborted);return r is null?NotFound(ApiResponse<object>.Fail("Shipment unavailable.",404)):Ok(ApiResponse<object>.Ok(r));}
    [HttpPost("orders/{id:int}/dispatch")]
    public async Task<IActionResult> Apply(int id,CarrierCommand command){Response.Headers.CacheControl="no-store";var r=await _dispatch.MerchantApply(_scope.StoreId,id,command,User.FindFirst("actor_id")?.Value??"merchant",HttpContext.RequestAborted);return StatusCode(r.Status,r.Status==200?ApiResponse<object>.Ok(r.Data!):ApiResponse<object>.Fail(r.Message,r.Status));}
}
