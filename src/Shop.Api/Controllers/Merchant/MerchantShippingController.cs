using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Orders;
using Shop.BLL.Response_VM;

namespace Shop.Api.Controllers.Merchant;

[ApiController,Authorize(Roles="Merchant"),Route("api/merchant")]
public sealed class MerchantShippingController : ControllerBase
{
    private readonly IOrderShippingService _shipping;
    public MerchantShippingController(IOrderShippingService shipping)=>_shipping=shipping;
    [HttpGet("orders/{id:int}/shipping")]
    public async Task<ActionResult<ApiResponse<ShippingView>>> Read(int id)
    {
        Response.Headers.CacheControl="no-store";
        var result=await _shipping.ReadAsync(id,HttpContext.RequestAborted);
        return result is null?NotFound(ApiResponse<ShippingView>.Fail("Order not found",404)):Ok(ApiResponse<ShippingView>.Ok(result));
    }
    [HttpPost("orders/{id:int}/shipping")]
    public async Task<ActionResult<ApiResponse<ShippingView>>> Apply(int id,[FromBody]ShippingCommand command)
    {
        Response.Headers.CacheControl="no-store";
        var result=await _shipping.ApplyAsync(id,command,User.FindFirstValue(ClaimTypes.NameIdentifier)??"merchant",HttpContext.RequestAborted);
        return StatusCode(result.Status,result.Status==200?ApiResponse<ShippingView>.Ok(result.Data!):ApiResponse<ShippingView>.Fail(result.Message,result.Status));
    }
    [HttpGet("collections")]
    public async Task<ActionResult<ApiResponse<CollectionPage>>> Collections(int page=1,int pageSize=20,string? currency=null,string? carrier=null)
    {
        Response.Headers.CacheControl="no-store";
        return Ok(ApiResponse<CollectionPage>.Ok(await _shipping.CollectionsAsync(page,pageSize,currency,carrier,HttpContext.RequestAborted)));
    }
}
