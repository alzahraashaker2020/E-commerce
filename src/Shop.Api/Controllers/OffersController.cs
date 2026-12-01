using System.ComponentModel.DataAnnotations;using Microsoft.AspNetCore.Mvc;using Microsoft.AspNetCore.RateLimiting;using Shop.Api.Tenancy;using Shop.Infrastructure.Marketing;using Shop.BLL.Response_VM;
namespace Shop.Api.Controllers;
[ApiController,Route("api/offers"),EnableRateLimiting("Marketplace")]
public sealed class OffersController:ControllerBase{
 readonly PromotionService _service;readonly DeploymentProfile _profile;readonly StoreScope _scope;
 public OffersController(PromotionService service,DeploymentProfile profile,StoreScope scope){_service=service;_profile=profile;_scope=scope;}
 string Visitor(){var id=Request.Headers["X-Offer-Visitor"].ToString();return Guid.TryParseExact(id,"N",out _)?id:Guid.NewGuid().ToString("N");}
 [HttpGet]public async Task<IActionResult> Get(){Response.Headers.CacheControl="no-store";if(!PlanFeatures.Allows(_profile,_scope,"Discounts"))return Ok(ApiResponse<object>.Ok(Array.Empty<object>()));Visitor();return Ok(ApiResponse<object>.Ok(await _service.PublicOffers()));}
 public sealed class EventBody{[Required,StringLength(32,MinimumLength=32)]public string Id{get;set;}="";[Required]public string Kind{get;set;}="";}
 [HttpPost("events")]public async Task<IActionResult> Event(EventBody body){if(!PlanFeatures.Allows(_profile,_scope,"Discounts")||body.Kind is not("view" or "click"))return BadRequest();var active=(await _service.Offers()).Offers.Any(o=>o.Id==body.Id&&o.Active&&(!o.StartsAt.HasValue||o.StartsAt<=DateTime.UtcNow)&&(!o.EndsAt.HasValue||o.EndsAt>=DateTime.UtcNow));if(!active)return NotFound();var id=Visitor();if(body.Kind=="click")await _service.Event(body.Id,id,"view");await _service.Event(body.Id,id,body.Kind);return Ok(ApiResponse<object>.Ok(true));}
}
