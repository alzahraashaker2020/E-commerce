using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Security;
using Shop.BLL.Response_VM;
using Shop.DAL.ViewModels;
using Shop.Infrastructure.Customers;
namespace Shop.Api.Controllers.Merchant;

[ApiController,Authorize(Roles="Merchant"),Route("api/merchant/customers/{customerId:int}")]
public sealed class MerchantCustomerProfileController:ControllerBase
{
    private readonly CustomerProfileService _service;private readonly MerchantAccess _access;
    public MerchantCustomerProfileController(CustomerProfileService service,MerchantAccess access){_service=service;_access=access;}
    private IActionResult Fail(string message,int status)=>StatusCode(status,ApiResponse<object>.Fail(message,status));
    [HttpGet]
    public async Task<IActionResult> Get(int customerId,CancellationToken ct){
        Response.Headers.CacheControl="no-store";var access=await _access.Read();
        var profile=await _service.Profile(customerId,MerchantAccess.Allows(access,"orders.view"),MerchantAccess.Allows(access,"returns.view"),MerchantAccess.Allows(access,"customers.manage"),ct);
        return profile is null?Fail("Customer not found.",404):Ok(ApiResponse<CustomerProfile>.Ok(profile));
    }
    private async Task<IActionResult> Page<T>(int customerId,int page,int pageSize,string? permission,Func<int,int,CancellationToken,Task<ProfilePage<T>>> read,CancellationToken ct){
        Response.Headers.CacheControl="no-store";
        if(permission is not null&&!MerchantAccess.Allows(await _access.Read(),permission))return Fail("You do not have permission for this action.",403);
        if(!await _service.Exists(customerId,ct))return Fail("Customer not found.",404);
        (page,pageSize)=PagingHelper.Clamp(page,pageSize);if((long)(page-1)*pageSize>int.MaxValue)return Fail("Invalid page.",400);
        return Ok(ApiResponse<ProfilePage<T>>.Ok(await read(page,pageSize,ct)));
    }
    [HttpGet("orders")]
    public Task<IActionResult> Orders(int customerId,int page=1,int pageSize=20,CancellationToken ct=default)=>Page(customerId,page,pageSize,"orders.view",(p,s,c)=>_service.Orders(customerId,p,s,c),ct);
    [HttpGet("returns")]
    public Task<IActionResult> Returns(int customerId,int page=1,int pageSize=20,CancellationToken ct=default)=>Page(customerId,page,pageSize,"returns.view",(p,s,c)=>_service.Returns(customerId,p,s,c),ct);
    [HttpGet("notes")]
    public Task<IActionResult> Notes(int customerId,int page=1,int pageSize=20,CancellationToken ct=default)=>Page(customerId,page,pageSize,null,(p,s,c)=>_service.Notes(customerId,p,s,c),ct);
    public sealed class NoteBody{
        public Guid RequestKey{get;set;}
        [Required,StringLength(2000)]public string Text{get;set;}="";
    }
    [HttpPost("notes")]
    public async Task<IActionResult> AddNote(int customerId,NoteBody body,CancellationToken ct){
        Response.Headers.CacheControl="no-store";
        var access=await _access.Read();
        var result=await _service.AddNote(customerId,body.RequestKey,body.Text,User.FindFirstValue("actor_id")??"merchant",access?.Username??"Merchant",ct);
        return result.Status==200?Ok(ApiResponse<CustomerNoteView>.Ok(result.Note!)):Fail(result.Message,result.Status);
    }
}
