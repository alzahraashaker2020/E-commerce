using System.Data.Common;using Microsoft.AspNetCore.Authorization;using Microsoft.AspNetCore.Mvc;using Microsoft.EntityFrameworkCore;using Shop.Api.Tenancy;using Shop.BLL.Response_VM;using Shop.DAL.ViewModels;using Shop.Infrastructure.Users;
namespace Shop.Api.Controllers.Platform;
[ApiController,Authorize(Roles="PlatformAdmin"),Route("api/platform/users")]
public sealed class PlatformUsersController:ControllerBase{
 private readonly PlatformUsersReader _reader;private readonly PlatformContext _db;public PlatformUsersController(PlatformUsersReader reader,PlatformContext db){_reader=reader;_db=db;}
 [HttpGet("options")]public async Task<IActionResult> Options(CancellationToken ct){Response.Headers.CacheControl="no-store";return Ok(ApiResponse<object>.Ok(new{Kinds=PlatformUsersReader.Kinds,Stores=await _db.Stores.AsNoTracking().Where(s=>s.State=="Active"||s.State=="Suspended").OrderBy(s=>s.Name).Select(s=>new{s.Id,s.Name,s.Host,s.State}).ToListAsync(ct)}));}
 [HttpGet]public async Task<IActionResult> List(string kind="operators",string? storeId=null,string? search=null,int page=1,int pageSize=20,CancellationToken ct=default){
  Response.Headers.CacheControl="no-store";(page,pageSize)=PagingHelper.Clamp(page,pageSize);if(search?.Length>100||storeId?.Length>100||(long)(page-1)*pageSize>int.MaxValue)return BadRequest(ApiResponse<object>.Fail("Invalid user directory filters.",400));
  try{return Ok(ApiResponse<UserDirectoryPage>.Ok(await _reader.Read(kind,storeId,search,page,pageSize,ct)));}
  catch(ArgumentException ex){return BadRequest(ApiResponse<object>.Fail(ex.Message,400));}catch(KeyNotFoundException){return NotFound(ApiResponse<object>.Fail("Store not found.",404));}
  catch(Exception ex)when(ex is DbException or InvalidOperationException){return StatusCode(503,ApiResponse<object>.Fail("Selected store data is unavailable. No account changes were made.",503));}
 }
}
