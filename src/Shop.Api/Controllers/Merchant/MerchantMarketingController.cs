using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Tenancy;
using Shop.Application.Marketing;
using Shop.BLL.Response_VM;
using Shop.DAL.Data;
using Shop.DAL.ViewModels;
using Shop.Infrastructure.Marketing;
namespace Shop.Api.Controllers.Merchant;
[ApiController,Authorize(Roles="Merchant"),Route("api/merchant/marketing")]
public sealed class MerchantMarketingController:ControllerBase{
 private readonly MarketingService _service;private readonly StoreScope _store;private readonly DeploymentProfile _profile;private readonly ShopContext _db;
 public MerchantMarketingController(MarketingService service,StoreScope store,DeploymentProfile profile,ShopContext db){_service=service;_store=store;_profile=profile;_db=db;}
 [HttpGet]public async Task<IActionResult> Get(CancellationToken ct){Response.Headers.CacheControl="no-store";bool discounts=PlanFeatures.Allows(_profile,_store,"Discounts");var codes=discounts?await _db.Discounts.AsNoTracking().OrderBy(d=>d.Code).Select(d=>d.Code).ToListAsync(ct):new List<string>();return Ok(ApiResponse<object>.Ok(new{Workspace=await _service.Read(ct),DiscountCodes=codes,DiscountsAllowed=discounts,SendingEnabled=false}));}
 [HttpPut]public async Task<IActionResult> Save(MarketingDocument document,CancellationToken ct){Response.Headers.CacheControl="no-store";try{return await _service.Save(document,PlanFeatures.Allows(_profile,_store,"Discounts"),ct)?Ok(ApiResponse<MarketingDocument>.Ok(document)):Conflict(ApiResponse<object>.Fail("Marketing workspace changed. Reload before saving.",409));}catch(InvalidOperationException ex){return BadRequest(ApiResponse<object>.Fail(ex.Message,400));}}
 [HttpGet("audience")]public async Task<IActionResult> Audience(string segment="all",int days=90,int page=1,int pageSize=20,CancellationToken ct=default){Response.Headers.CacheControl="no-store";(page,pageSize)=PagingHelper.Clamp(page,pageSize);if(!MarketingPolicy.Segments.Contains(segment)||days is <7 or >365||(long)(page-1)*pageSize>int.MaxValue)return BadRequest(ApiResponse<object>.Fail("Invalid marketing audience filters.",400));return Ok(ApiResponse<MarketingAudience>.Ok(await _service.Audience(segment,days,page,pageSize,PlanFeatures.Allows(_profile,_store,"Newsletter"),ct)));}
}
