using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Shop.Application.Catalog;
using Shop.Application.Inventory;
using Shop.DAL.Data;
namespace Shop.Infrastructure.Catalog;

public sealed record ImportPreview(string Hash,string CurrencyCode,int RowCount,IReadOnlyList<ImportProduct> Products,IReadOnlyList<ImportIssue> Errors,bool CanImport);
public sealed record ImportSaved(int CreatedCount,int[] ProductIds);
public sealed record ImportOutcome(int Status,string Message,ImportSaved? Saved=null,ImportPreview? Preview=null);
public sealed class CatalogImporter
{
    private readonly ShopContext _db;private readonly IInventoryActor? _actor;
    public CatalogImporter(ShopContext db,IInventoryActor? actor=null){_db=db;_actor=actor;}
    private static string Hash(string csv,string currency)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("catalog-create-v1\n"+currency+"\n"+csv)));
    public async Task<ImportPreview> PreviewAsync(string csv,string currency,int? limit,string storeId,CancellationToken ct=default){
        var draft=CatalogCsv.Parse(csv);var errors=draft.Errors;
        string current=await _db.StoreSettings.Select(s=>s.CurrencyCode).FirstAsync(ct);
        if(currency!=current||!await _db.Currencies.AnyAsync(c=>c.Code==current&&c.IsActive,ct))errors.Add(new(0,"The store currency changed or is inactive. Preview the file again."));
        if(limit.HasValue&&(long)await _db.Products.CountAsync(ct)+draft.Products.Count>limit.Value)errors.Add(new(0,"The file exceeds the product limit for your subscription."));
        var categories=(await _db.Categories.Select(c=>c.Id).ToListAsync(ct)).ToHashSet();
        var sizes=(await _db.Sizes.Where(s=>s.IsActive).Select(s=>s.Id).ToListAsync(ct)).ToHashSet();
        var colors=(await _db.Colors.Where(s=>s.IsActive).Select(s=>s.Id).ToListAsync(ct)).ToHashSet();
        var keys=draft.Products.Select(p=>p.Key.ToLower()).ToArray();
        var existing=(await _db.Products.Where(p=>keys.Contains(p.Slug.ToLower())).Select(p=>p.Slug.ToLower()).ToListAsync(ct)).ToHashSet();
        var skus=draft.Products.SelectMany(p=>p.Product.Variants).Where(v=>v.Sku!=null).Select(v=>v.Sku!.ToLower()).ToArray();
        var usedSkus=(await _db.ProductVariants.Where(v=>v.Sku!=null&&skus.Contains(v.Sku.ToLower())).Select(v=>v.Sku!.ToLower()).ToListAsync(ct)).ToHashSet();
        bool Image(string url)=> (Uri.TryCreate(url,UriKind.Absolute,out var uri)&&uri.Scheme=="https"&&string.IsNullOrEmpty(uri.UserInfo))||
            (url.StartsWith("/uploads/stores/"+storeId+"/",StringComparison.Ordinal)&&!url.Contains("..")&&!url.Contains('%')&&!url.Contains('\\')&&!url.Contains('?')&&!url.Contains('#'));
        foreach(var item in draft.Products){
            void Error(string message)=>errors.Add(new(item.Rows[0],message));var p=item.Product;
            if(existing.Contains(item.Key.ToLower()))Error("Product key already exists. Import creates new products only.");
            if(!categories.Contains(p.CategoryId))Error("Category ID does not belong to this store.");
            foreach(var v in p.Variants){
                if((v.SizeId.HasValue&&!sizes.Contains(v.SizeId.Value))||(v.ColorId.HasValue&&!colors.Contains(v.ColorId.Value)))Error("Size or color ID is missing, inactive or outside this store.");
                if(v.Sku!=null&&usedSkus.Contains(v.Sku.ToLower()))Error("SKU already exists in this store.");
            }
            if(p.ImageUrls!.Concat(p.Variants.SelectMany(v=>v.ImageUrls!)).Any(url=>!Image(url)))Error("Images must use HTTPS URLs or this store's uploaded image paths.");
        }
        return new(Hash(csv,currency),current,draft.RowCount,draft.Products,errors,errors.Count==0);
    }
    public async Task<ImportOutcome> CommitAsync(Guid key,string csv,string currency,string previewHash,int? limit,string storeId,CancellationToken ct=default){
        try{return await CommitCore(key,csv,currency,previewHash,limit,storeId,ct);}
        catch(Exception ex)when(IsConcurrentFailure(ex)){return new(409,"Import changed concurrently. Retry with the same file and import key.");}
    }
    private static bool IsConcurrentFailure(Exception error){
        if(error is System.Data.Common.DbException or DbUpdateException or ProductCapacityException)return true;
        // EF's SQL Server execution strategy can wrap a deadlock two levels deep.
        for(Exception? current=error;current is not null;current=current.InnerException)
            if(SqlServerSupport.Concurrency(current))return true;
        return false;
    }
    private async Task<ImportOutcome> CommitCore(Guid key,string csv,string currency,string previewHash,int? limit,string storeId,CancellationToken ct){
        string hash=Hash(csv,currency);
        if(key==Guid.Empty||hash!=previewHash)return new(400,"Preview the unchanged file before importing.");
        await using var tx=await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        using(var read=_db.Database.GetDbConnection().CreateCommand()){
            read.Transaction=tx.GetDbTransaction();read.CommandText="SELECT \"RequestHash\",\"ResultJson\" FROM \"CatalogImportReceipts\" WHERE \"Id\"=@id";
            var parameter=read.CreateParameter();parameter.ParameterName="id";parameter.Value=key.ToString();read.Parameters.Add(parameter);
            using var reader=await read.ExecuteReaderAsync(ct);
            if(await reader.ReadAsync(ct))return reader.GetString(0)==hash?new(200,"",JsonSerializer.Deserialize<ImportSaved>(reader.GetString(1))!):new(409,"This import key was already used for another file.");
        }
        var preview=await PreviewAsync(csv,currency,limit,storeId,ct);
        if(!preview.CanImport)return new(409,"Import validation changed. Review the errors and preview again.",Preview:preview);
        var store=new EfProductCatalogStore(_db,_actor);var ids=new List<int>();
        foreach(var item in preview.Products){ct.ThrowIfCancellationRequested();ids.Add(store.Save(ProductManagementService.BuildNew(item.Product,DateTime.UtcNow)));}
        var saved=new ImportSaved(ids.Count,ids.ToArray());
        using(var write=_db.Database.GetDbConnection().CreateCommand()){
            write.Transaction=tx.GetDbTransaction();write.CommandText="INSERT INTO \"CatalogImportReceipts\" (\"Id\",\"RequestHash\",\"ResultJson\",\"CreatedAtUtc\") VALUES (@id,@hash,@result,@created)";
            foreach(var (name,value) in new (string,object)[]{("id",key.ToString()),("hash",hash),("result",JsonSerializer.Serialize(saved)),("created",DateTime.UtcNow)}){var p=write.CreateParameter();p.ParameterName=name;p.Value=value;write.Parameters.Add(p);}await write.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);return new(200,"",saved);
    }
}
