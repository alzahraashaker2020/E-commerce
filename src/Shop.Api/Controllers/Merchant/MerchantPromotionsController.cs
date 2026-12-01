using Microsoft.AspNetCore.Authorization;using Microsoft.AspNetCore.Mvc;using Shop.Application.Checkout;using Shop.Infrastructure.Marketing;using Shop.BLL.Response_VM;
namespace Shop.Api.Controllers.Merchant;
[ApiController,Authorize(Roles="Merchant"),Route("api/merchant/discounts/promotions")]
public sealed class MerchantPromotionsController:ControllerBase{
 readonly PromotionService _service;public MerchantPromotionsController(PromotionService service)=>_service=service;
 [HttpGet]public async Task<IActionResult> Get(){Response.Headers.CacheControl="no-store";return Ok(ApiResponse<object>.Ok(new{rules=await _service.Rules(),offers=await _service.Offers(),analytics=await _service.Analytics()}));}
 [HttpPut("rules")]public async Task<IActionResult> Rules(PromotionRule body){try{if(!await _service.SaveRule(body))return Conflict(ApiResponse<object>.Fail("Promotion changed. Reload before saving.",409));return Ok(ApiResponse<object>.Ok(body));}catch(InvalidOperationException e){return BadRequest(ApiResponse<object>.Fail(e.Message,400));}}
 [HttpPut("offers")]public async Task<IActionResult> Offers(OfferDocument body){try{if(!await _service.SaveOffers(body))return Conflict(ApiResponse<object>.Fail("Offers changed. Reload before saving.",409));return Ok(ApiResponse<object>.Ok(body));}catch(InvalidOperationException e){return BadRequest(ApiResponse<object>.Fail(e.Message,400));}}
}
