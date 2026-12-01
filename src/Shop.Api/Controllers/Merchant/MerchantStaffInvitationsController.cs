using System.ComponentModel.DataAnnotations;using Microsoft.AspNetCore.Authorization;using Microsoft.AspNetCore.Mvc;using Microsoft.AspNetCore.RateLimiting;using Shop.Api.Security;using Shop.Infrastructure.Marketing;using Shop.BLL.Response_VM;
namespace Shop.Api.Controllers.Merchant;
[ApiController,Authorize(Roles="Merchant"),Route("api/merchant/staff/invitations")]
public sealed class MerchantStaffInvitationsController:ControllerBase{
 readonly StaffInvitationService _service;readonly MerchantAccess _access;public MerchantStaffInvitationsController(StaffInvitationService service,MerchantAccess access){_service=service;_access=access;}
 async Task<bool> Owner()=> (await _access.Read())?.IsOwner==true;
 [HttpGet]public async Task<IActionResult> Get(){if(!await Owner())return Forbid();Response.Headers.CacheControl="no-store";return Ok(ApiResponse<object>.Ok(await _service.List()));}
 public sealed class InviteBody{[Required,EmailAddress,MaxLength(254)]public string Email{get;set;}="";[Required,StringLength(32,MinimumLength=32)]public string RoleId{get;set;}="";[Range(1,7)]public int Days{get;set;}=3;}
 [HttpPost,EnableRateLimiting("AccountRegistration")]public async Task<IActionResult> Issue(InviteBody body){if(!await Owner())return Forbid();try{await _service.Issue(body.Email,body.RoleId,body.Days);return Ok(ApiResponse<object>.Ok(new{queued=true}));}catch(InvalidOperationException e){return BadRequest(ApiResponse<object>.Fail(e.Message,400));}}
 [HttpDelete("{id}")]public async Task<IActionResult> Revoke(string id){if(!await Owner())return Forbid();await _service.Revoke(id);return Ok(ApiResponse<object>.Ok(true));}
}
