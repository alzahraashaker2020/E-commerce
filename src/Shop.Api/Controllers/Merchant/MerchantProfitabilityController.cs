using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.BLL.Response_VM;
using Shop.DAL.ViewModels;
using Shop.Infrastructure.Costing;
namespace Shop.Api.Controllers.Merchant;

[ApiController,Authorize(Roles="Merchant"),Route("api/merchant/profitability")]
public sealed class MerchantProfitabilityController:ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromServices]ProfitabilityReader reader,int page=1,int pageSize=20,string? currency=null,
        DateTime? fromDate=null,DateTime? toDate=null,string? search=null,CancellationToken cancellationToken=default){
        Response.Headers.CacheControl="no-store";(page,pageSize)=PagingHelper.Clamp(page,pageSize);
        DateTime today=DateTime.UtcNow.Date;var from=fromDate?.Date??new DateTime(today.Year,today.Month,1);var to=toDate?.Date??today;
        if(search?.Length>100||currency?.Length>10||from>to||to==DateTime.MaxValue.Date||(long)(page-1)*pageSize>int.MaxValue)return BadRequest(ApiResponse<object>.Fail("Invalid profitability filters.",400));
        return Ok(ApiResponse<ProfitReport>.Ok(await reader.ReadAsync(page,pageSize,currency,from,to,search,cancellationToken)));
    }
}
