using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Tenancy;
using Shop.Application.Catalog;
using Shop.BLL.Response_VM;
using Shop.DAL.Data;
using Shop.Infrastructure.Catalog;
namespace Shop.Api.Controllers.Merchant;

[ApiController,Authorize(Roles="Merchant"),Route("api/merchant/catalog-import")]
public sealed class MerchantCatalogImportController:ControllerBase
{
    private readonly ShopContext _db;private readonly CatalogImporter _importer;private readonly StoreScope _store;
    public MerchantCatalogImportController(ShopContext db,CatalogImporter importer,StoreScope store){_db=db;_importer=importer;_store=store;}
    [HttpGet]
    public async Task<IActionResult> Info(CancellationToken ct){
        Response.Headers.CacheControl="no-store";
        return Ok(ApiResponse<object>.Ok(new {headers=CatalogCsv.Headers,currencyCode=await _db.StoreSettings.Select(s=>s.CurrencyCode).FirstAsync(ct),
            categories=await _db.Categories.OrderBy(s=>s.Name).Select(s=>new{s.Id,s.Name}).ToListAsync(ct),
            sizes=await _db.Sizes.Where(s=>s.IsActive).OrderBy(s=>s.DisplayOrder).Select(s=>new{s.Id,s.Name}).ToListAsync(ct),
            colors=await _db.Colors.Where(s=>s.IsActive).OrderBy(s=>s.Name).Select(s=>new{s.Id,s.Name}).ToListAsync(ct),maxRows=200,maxProducts=100}));
    }
    public class PreviewBody{
        [Required,MaxLength(1024*1024)]public string Csv{get;set;}="";
        [Required,MaxLength(10)]public string CurrencyCode{get;set;}="";
    }
    public sealed class CommitBody:PreviewBody{
        public Guid RequestKey{get;set;}
        [Required,StringLength(64,MinimumLength=64)]public string PreviewHash{get;set;}="";
    }
    [HttpPost("preview"),RequestSizeLimit(4*1024*1024)]
    public async Task<IActionResult> Preview(PreviewBody body,CancellationToken ct){
        Response.Headers.CacheControl="no-store";
        return Ok(ApiResponse<ImportPreview>.Ok(await _importer.PreviewAsync(body.Csv,body.CurrencyCode,_store.Subscription?.MaxProducts,_store.StoreId,ct)));
    }
    [HttpPost("commit"),RequestSizeLimit(4*1024*1024)]
    public async Task<IActionResult> Commit(CommitBody body,CancellationToken ct){
        Response.Headers.CacheControl="no-store";
        try{
            var result=await _importer.CommitAsync(body.RequestKey,body.Csv,body.CurrencyCode,body.PreviewHash,_store.Subscription?.MaxProducts,_store.StoreId,ct);
            return StatusCode(result.Status,result.Status==200?ApiResponse<object>.Ok(result.Saved!):new {success=false,message=result.Message,data=result.Preview});
        }catch(Exception ex)when(ex is DbUpdateException or DbException or ProductCapacityException){
            return Conflict(ApiResponse<object>.Fail("Import changed concurrently. Retry with the same file and import key.",409));
        }
    }
}
