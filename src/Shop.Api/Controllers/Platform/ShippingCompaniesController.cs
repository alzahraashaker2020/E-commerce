using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Tenancy;
using Shop.BLL.Response_VM;
using Shop.BLL.Security;
using Shop.DAL.Data;

namespace Shop.Api.Controllers.Platform;
[ApiController,Authorize(Roles="PlatformAdmin"),Route("api/platform/shipping-companies")]
public sealed class ShippingCompaniesController : ControllerBase
{
    private readonly PlatformContext _db;private readonly IPasswordHasherService _passwords;
    public ShippingCompaniesController(PlatformContext db,IPasswordHasherService passwords){_db=db;_passwords=passwords;}
    [HttpGet]public async Task<IActionResult> List()=>Ok(ApiResponse<object>.Ok(await _db.ShippingCompanies.AsNoTracking().OrderBy(c=>c.Name).Select(c=>new{c.Id,c.Name,c.Username,c.Phone,c.Email,c.Coverage,c.IsActive,c.Version}).ToListAsync()));
    [HttpPost]public async Task<IActionResult> Create(CompanyRequest r)
    {
        if(string.IsNullOrWhiteSpace(r.Password)||r.Password.Length<12)return BadRequest(ApiResponse<object>.Fail("Use a password of at least 12 characters.",400));
        var c=new ShippingCompany{Name=r.Name.Trim(),Username=r.Username.Trim().ToLowerInvariant(),PasswordHash=_passwords.Hash(r.Password),Phone=r.Phone.Trim(),Email=r.Email.Trim(),Coverage=r.Coverage.Trim()};
        if(c.Name.Length==0||c.Username.Length==0)return BadRequest(ApiResponse<object>.Fail("Enter company name and username.",400));
        _db.ShippingCompanies.Add(c);
        try{await _db.SaveChangesAsync();}catch(DbUpdateException ex)when(SqlServerSupport.Duplicate(ex)||ex.InnerException is Microsoft.Data.Sqlite.SqliteException {SqliteErrorCode:19}){return Conflict(ApiResponse<object>.Fail("Company username already exists.",409));}
        return Ok(ApiResponse<object>.Ok(new{c.Id,c.Name,c.Username,c.Version,c.IsActive}));
    }
    [HttpPut("{id}")]public async Task<IActionResult> Update(string id,CompanyRequest r)
    {
        var c=await _db.ShippingCompanies.FindAsync(id);if(c is null)return NotFound();
        if(c.Version!=r.Version)return Conflict(ApiResponse<object>.Fail("Company changed. Refresh and try again.",409));
        if(r.Password.Length>0&&r.Password.Length<12)return BadRequest(ApiResponse<object>.Fail("Use a password of at least 12 characters.",400));
        if(string.IsNullOrWhiteSpace(r.Name))return BadRequest(ApiResponse<object>.Fail("Enter company name and username.",400));
        c.Name=r.Name.Trim();c.Phone=r.Phone.Trim();c.Email=r.Email.Trim();c.Coverage=r.Coverage.Trim();c.IsActive=r.IsActive;c.Version++;c.SecurityStamp=Guid.NewGuid().ToString("N");
        if(r.Password.Length>0)c.PasswordHash=_passwords.Hash(r.Password);
        try{await _db.SaveChangesAsync();}catch(DbUpdateConcurrencyException){return Conflict(ApiResponse<object>.Fail("Company changed. Refresh and try again.",409));}
        return Ok(ApiResponse<object>.Ok(new{c.Id,c.Version}));
    }
    public sealed class CompanyRequest
    {
        [Required,MaxLength(160)]public string Name{get;set;}="";
        [Required,MaxLength(100)]public string Username{get;set;}="";
        [MaxLength(200)]public string Password{get;set;}="";
        [MaxLength(80)]public string Phone{get;set;}="";
        [MaxLength(200)]public string Email{get;set;}="";
        [MaxLength(500)]public string Coverage{get;set;}="";
        public bool IsActive{get;set;}=true;public int Version{get;set;}
    }
}
