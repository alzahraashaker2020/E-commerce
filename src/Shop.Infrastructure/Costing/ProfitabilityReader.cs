using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Shop.Application.Costing;
using Shop.DAL.Data;
using Shop.DAL.Models;
namespace Shop.Infrastructure.Costing;

public sealed record ProfitReport(IReadOnlyList<ProfitOrderResult> Items,int TotalCount,int Page,int PageSize,string CurrencyCode,
    DateTime FromDate,DateTime ToDate,IReadOnlyList<string> Currencies,ProfitSummary Summary,DateTime GeneratedAtUtc);
public sealed class ProfitabilityReader
{
    private readonly ShopContext _db;
    public ProfitabilityReader(ShopContext db)=>_db=db;
    public async Task<ProfitReport> ReadAsync(int page,int pageSize,string? currency,DateTime fromDate,DateTime toDate,string? search,CancellationToken ct)
    {
        string current=await _db.StoreSettings.Select(s=>s.CurrencyCode).FirstAsync(ct);
        string code=string.IsNullOrWhiteSpace(currency)?current:currency.Trim().ToUpperInvariant();
        var currencies=await _db.Orders.AsNoTracking().Where(o=>o.Status==OrderStatus.Delivered).Select(o=>o.CurrencyCode).Distinct().ToListAsync(ct);
        if(!currencies.Contains(current))currencies.Add(current);currencies.Sort(StringComparer.Ordinal);
        var from=DateTime.SpecifyKind(fromDate.Date,DateTimeKind.Utc);var end=DateTime.SpecifyKind(toDate.Date.AddDays(1),DateTimeKind.Utc);
        var query=_db.Orders.AsNoTracking().Include(o=>o.Items).Where(o=>o.Status==OrderStatus.Delivered&&o.CurrencyCode==code&&o.PlacedAt>=from&&o.PlacedAt<end);
        if(!string.IsNullOrWhiteSpace(search)){string term=search.Trim().ToLowerInvariant();query=query.Where(o=>o.OrderNumber.ToLower().Contains(term));}
        var orders=await query.OrderByDescending(o=>o.PlacedAt).ThenByDescending(o=>o.Id).ToListAsync(ct);
        var returns=new Dictionary<int,List<CostReturn>>();
        await _db.Database.OpenConnectionAsync(ct);
        try{
            using var command=_db.Database.GetDbConnection().CreateCommand();
            command.CommandText="SELECT r.\"OrderId\",r.\"OrderItemId\",r.\"Quantity\",r.\"Restocked\",r.\"State\",r.\"RefundAmount\" FROM \"ReturnRequests\" r JOIN \"Orders\" o ON o.\"Id\"=r.\"OrderId\" WHERE o.\"CurrencyCode\"=@currency AND o.\"Status\"=@status AND o.\"PlacedAt\">=@from AND o.\"PlacedAt\"<@end";
            foreach(var pair in new (string,object)[]{("currency",code),("status",(int)OrderStatus.Delivered),("from",from),("end",end)}){var p=command.CreateParameter();p.ParameterName=pair.Item1;p.Value=pair.Item2;command.Parameters.Add(p);}
            using var reader=await command.ExecuteReaderAsync(ct);
            while(await reader.ReadAsync(ct)){int id=reader.GetInt32(0);if(!returns.TryGetValue(id,out var list))returns[id]=list=new();list.Add(new(reader.GetInt32(1),reader.GetInt32(2),reader.GetInt32(3)==1,reader.GetString(4),decimal.Parse(reader.GetString(5),CultureInfo.InvariantCulture)));}
        }finally{await _db.Database.CloseConnectionAsync();}
        var rows=orders.Select(o=>ProfitabilityPolicy.Calculate(new(o.Id,o.OrderNumber,DateTime.SpecifyKind(o.PlacedAt,DateTimeKind.Utc),o.CurrencyCode,o.Subtotal,o.DiscountTotal,o.Tax,
            o.Items.OrderBy(i=>i.Id).Select(i=>new CostLine(i.Id,i.ProductId,i.VariantId,i.ProductNameSnapshot,i.SizeSnapshot,i.ColorSnapshot,i.Quantity,i.UnitCostSnapshot,i.CostCurrencySnapshot,i.CostCapturedAtUtc.HasValue?DateTime.SpecifyKind(i.CostCapturedAtUtc.Value,DateTimeKind.Utc):null)).ToList(),
            returns.GetValueOrDefault(o.Id)??new()))).ToList();
        return new(rows.Skip((page-1)*pageSize).Take(pageSize).ToList(),rows.Count,page,pageSize,code,fromDate.Date,toDate.Date,currencies,ProfitabilityPolicy.Summarize(rows),DateTime.UtcNow);
    }
}
