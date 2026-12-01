using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.BLL.Response_VM;
using Shop.DAL.ViewModels;
using Shop.Infrastructure.Costing;
namespace Shop.Api.Controllers.Merchant;

[ApiController,Authorize(Roles="Merchant"),Route("api/merchant/product-costs")]
public sealed class MerchantProductCostsController:ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromServices]ProductCostService service,int page=1,int pageSize=20,string? search=null,int? productId=null,CancellationToken cancellationToken=default){
        Response.Headers.CacheControl="no-store";(page,pageSize)=PagingHelper.Clamp(page,pageSize);
        if(search?.Length>100||productId is <=0||(long)(page-1)*pageSize>int.MaxValue)return BadRequest(ApiResponse<object>.Fail("Invalid cost filters.",400));
        return Ok(ApiResponse<ProductCostPage>.Ok(await service.ReadAsync(page,pageSize,search,productId,cancellationToken)));
    }
    public sealed class CostBody{
        public decimal? UnitCost{get;set;}
        [Required,MaxLength(10)]public string CurrencyCode{get;set;}="";
        [Range(0,int.MaxValue)]public int Version{get;set;}
        [Range(1,int.MaxValue)]public int? VariantId{get;set;}
    }
    [HttpPut("{productId:int}")]
    public async Task<IActionResult> Put(int productId,CostBody body,[FromServices]ProductCostService service){
        Response.Headers.CacheControl="no-store";
        var result=await service.SaveAsync(productId,body.VariantId,body.UnitCost,body.CurrencyCode,body.Version,HttpContext.RequestAborted);
        return StatusCode(result.Status,result.Status==200?ApiResponse<object>.Ok(new{saved=true}):ApiResponse<object>.Fail(result.Message,result.Status));
    }
}
