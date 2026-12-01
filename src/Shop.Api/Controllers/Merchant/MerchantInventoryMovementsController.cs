using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Contracts.Merchant;
using Shop.BLL.Response_VM;
using Shop.DAL.Data;
using Shop.DAL.ViewModels;
namespace Shop.Api.Controllers.Merchant;

[ApiController, Authorize(Roles = "Merchant"), Route("api/merchant/inventory/movements")]
public sealed class MerchantInventoryMovementsController : ControllerBase
{
    public static readonly string[] Kinds = { "Opening", "CatalogAdjustment", "CatalogRemoval", "OrderDeducted", "OrderCancelled", "ReturnRestocked" };
    [HttpGet]
    public async Task<IActionResult> Get([FromServices] ShopContext db, int page = 1, int pageSize = 20,
        string? search = null, string? kind = null, int? productId = null, int? variantId = null,
        DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";
        if (search?.Length > 100 || (!string.IsNullOrEmpty(kind) && !Kinds.Contains(kind)) || productId is <= 0 || variantId is <= 0 ||
            (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date) || toDate?.Date == DateTime.MaxValue.Date)
            return BadRequest(ApiResponse<object>.Fail("Invalid inventory filters.", 400));
        (page, pageSize) = PagingHelper.Clamp(page, pageSize);
        if ((long)(page - 1) * pageSize > int.MaxValue) return BadRequest(ApiResponse<object>.Fail("Invalid inventory filters.", 400));
        var query = db.InventoryMovements.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) { string term = search.Trim().ToLowerInvariant();
            query = query.Where(m => m.ProductName.ToLower().Contains(term) || m.VariantLabel.ToLower().Contains(term) || m.Sku.ToLower().Contains(term) || m.OrderNumber.ToLower().Contains(term) || m.ActorName.ToLower().Contains(term) || m.Reason.ToLower().Contains(term)); }
        if (!string.IsNullOrEmpty(kind)) query = query.Where(m => m.Kind == kind);
        if (productId.HasValue) query = query.Where(m => m.ProductId == productId);
        if (variantId.HasValue) query = query.Where(m => m.VariantId == variantId);
        if (fromDate.HasValue) query = query.Where(m => m.CreatedAtUtc >= fromDate.Value.Date);
        if (toDate.HasValue) { var end = toDate.Value.Date.AddDays(1); query = query.Where(m => m.CreatedAtUtc < end); }
        int total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderByDescending(m => m.CreatedAtUtc).ThenByDescending(m => m.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return Ok(ApiResponse<PagedResultVM<InventoryMovementResponse>>.Ok(new() { Page = page, PageSize = pageSize, TotalCount = total,
            Items = rows.Select(m => new InventoryMovementResponse(m.Id, m.ProductId, m.VariantId, m.ProductName, m.VariantLabel, m.Sku,
                m.QuantityBefore, m.Change, m.QuantityAfter, m.Kind, m.Reason, m.ActorId, m.ActorName, m.ActorRole, m.OrderId, m.OrderNumber, m.Reference,
                DateTime.SpecifyKind(m.CreatedAtUtc, DateTimeKind.Utc))).ToList() }));
    }
}
