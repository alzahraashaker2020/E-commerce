using Microsoft.EntityFrameworkCore;
using Shop.DAL.Data;
namespace Shop.Infrastructure.Costing;

public sealed record ProductCostRow(int ProductId, int? VariantId, string ProductName, string VariantLabel, string Sku,
    bool IsActive, decimal SellingPrice, decimal? UnitCost, string? CostCurrencyCode, int Version);
public sealed record ProductCostPage(IReadOnlyList<ProductCostRow> Items, int TotalCount, int Page, int PageSize, string StoreCurrency);
public sealed record CostSaveResult(int Status, string Message);

public sealed class ProductCostService
{
    private readonly ShopContext _db;
    public ProductCostService(ShopContext db) => _db = db;
    public async Task<ProductCostPage> ReadAsync(int page, int pageSize, string? search, int? productId, CancellationToken ct)
    {
        var simple = _db.Products.AsNoTracking().Where(p => !p.HasVariants);
        var variants = _db.ProductVariants.AsNoTracking().Where(v => v.Product!.HasVariants);
        if(productId.HasValue){simple=simple.Where(p=>p.Id==productId);variants=variants.Where(v=>v.ProductId==productId);}
        if(!string.IsNullOrWhiteSpace(search)){
            string term=search.Trim().ToLowerInvariant();simple=simple.Where(p=>p.Name.ToLower().Contains(term));
            variants=variants.Where(v=>v.Product!.Name.ToLower().Contains(term)||(v.Sku!=null&&v.Sku.ToLower().Contains(term))||v.Size!.Name.ToLower().Contains(term)||v.Color!.Name.ToLower().Contains(term));
        }
        // Union only integer keys: SQL Server cannot union nullable text literals
        // with differently sized catalog text columns. Details stay server-paged.
        var keys=simple.Select(p=>new {ProductId=p.Id,VariantId=(int?)null}).Concat(variants.Select(v=>new {v.ProductId,VariantId=(int?)v.Id}));
        int count=await keys.CountAsync(ct);
        var pageKeys=await keys.OrderBy(r=>r.ProductId).ThenBy(r=>r.VariantId).Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);
        var simpleIds=pageKeys.Where(k=>!k.VariantId.HasValue).Select(k=>k.ProductId).ToArray();
        var variantIds=pageKeys.Where(k=>k.VariantId.HasValue).Select(k=>k.VariantId!.Value).ToArray();
        var rows=await simple.Where(p=>simpleIds.Contains(p.Id)).Select(p=>new ProductCostRow(p.Id,null,p.Name,"","",p.IsActive,p.BasePrice,p.UnitCost,p.CostCurrencyCode,p.CostVersion)).ToListAsync(ct);
        var variantRows=await variants.Where(v=>variantIds.Contains(v.Id)).Select(v=>new {v.ProductId,v.Id,Name=v.Product!.Name,Size=v.Size!.Name,Color=v.Color!.Name,v.Sku,Active=v.IsActive&&v.Product.IsActive,v.Price,v.UnitCost,v.CostCurrencyCode,v.CostVersion}).ToListAsync(ct);
        rows.AddRange(variantRows.Select(v=>new ProductCostRow(v.ProductId,v.Id,v.Name,string.Join(" / ",new[]{v.Size,v.Color}.Where(x=>!string.IsNullOrEmpty(x))),v.Sku??"",v.Active,v.Price,v.UnitCost,v.CostCurrencyCode,v.CostVersion)));
        string code = await _db.StoreSettings.Select(s=>s.CurrencyCode).FirstAsync(ct);
        return new(rows.OrderBy(r=>r.ProductId).ThenBy(r=>r.VariantId).ToList(),count,page,pageSize,code);
    }
    public async Task<CostSaveResult> SaveAsync(int productId,int? variantId,decimal? unitCost,string currency,int version,CancellationToken ct)
    {
        if(unitCost is < 0 or > 999999999999.99m || (unitCost.HasValue && decimal.Round(unitCost.Value,2)!=unitCost.Value)) return new(400,"Enter a nonnegative unit cost with at most two decimal places.");
        string code=await _db.StoreSettings.Select(s=>s.CurrencyCode).FirstAsync(ct);
        if(unitCost.HasValue && (currency.Trim().ToUpperInvariant()!=code || !await _db.Currencies.AnyAsync(c=>c.Code==code&&c.IsActive,ct))) return new(409,"The store currency changed or is inactive. Reload before saving cost.");
        var product=await _db.Products.SingleOrDefaultAsync(p=>p.Id==productId,ct);
        if(product is null)return new(404,"Product not found");
        if(product.HasVariants!=variantId.HasValue)return new(400,"Select the product or its exact size/color cost row.");
        if(variantId.HasValue){
            var variant=await _db.ProductVariants.SingleOrDefaultAsync(v=>v.Id==variantId&&v.ProductId==productId,ct);
            if(variant is null)return new(404,"Variant not found");
            if(variant.CostVersion!=version || version==int.MaxValue)return new(409,"Cost changed. Reload before saving.");
            variant.UnitCost=unitCost;variant.CostCurrencyCode=unitCost.HasValue?code:null;variant.CostVersion++;
        }else{
            if(product.CostVersion!=version || version==int.MaxValue)return new(409,"Cost changed. Reload before saving.");
            product.UnitCost=unitCost;product.CostCurrencyCode=unitCost.HasValue?code:null;product.CostVersion++;
        }
        try{await _db.SaveChangesAsync(ct);return new(200,"");}catch(DbUpdateConcurrencyException){return new(409,"Cost or stock changed. Reload before saving.");}
    }
}
