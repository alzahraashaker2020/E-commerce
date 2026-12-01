using System.ComponentModel.DataAnnotations;using Microsoft.AspNetCore.Mvc;using Microsoft.AspNetCore.RateLimiting;using Microsoft.EntityFrameworkCore;using Shop.Infrastructure.Marketing;using Shop.BLL.Response_VM;
namespace Shop.Api.Controllers;
[ApiController,Route("api/staff-invitations"),EnableRateLimiting("AccountRegistration")]
public sealed class StaffInvitationsController:ControllerBase{
 readonly StaffInvitationService _service;public StaffInvitationsController(StaffInvitationService service)=>_service=service;
 public sealed class AcceptBody{[Required,StringLength(43,MinimumLength=43)]public string Token{get;set;}="";[Required,RegularExpression(@"^[a-zA-Z0-9_.-]{3,80}$")]public string Username{get;set;}="";[Required,MinLength(12),MaxLength(128)]public string Password{get;set;}="";}
 [HttpPost("accept")]public async Task<IActionResult> Accept(AcceptBody body){Response.Headers.CacheControl="no-store";Response.Headers["Referrer-Policy"]="no-referrer";try{if(!await _service.Accept(body.Token,body.Username,body.Password))return BadRequest(ApiResponse<object>.Fail("Invitation is invalid, expired or already used. Ask the owner for a new invitation.",400));return Ok(ApiResponse<object>.Ok(true));}catch(InvalidOperationException e){return BadRequest(ApiResponse<object>.Fail(e.Message,400));}catch(DbUpdateException){return Conflict(ApiResponse<object>.Fail("Could not accept invitation. Choose another username or ask for a new link.",409));}}
}
