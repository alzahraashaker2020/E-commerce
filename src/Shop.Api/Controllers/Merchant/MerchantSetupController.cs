using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Response_VM;
using Shop.DAL.Data;

namespace Shop.Api.Controllers.Merchant;

[ApiController, Authorize(Roles = "Merchant"), Route("api/merchant/setup")]
public sealed class MerchantSetupController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromServices] ShopContext db, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        // Request-scoped context preserves the existing store resolution boundary.
        // These are basic configuration checks, not a publication or payment certification.
        var categories = await db.Categories.AnyAsync(cancellationToken);
        var products = await db.Products.AnyAsync(p => p.IsActive, cancellationToken);
        var stock = await db.Products.AnyAsync(p => p.IsActive &&
            (p.HasVariants ? p.Variants.Any(v => v.IsActive && v.StockQuantity > 0) : p.StockQuantity > 0), cancellationToken);
        var currencyCode = await db.StoreSettings.Select(s => s.CurrencyCode).FirstOrDefaultAsync(cancellationToken);
        var currency = await db.Currencies.AnyAsync(c => c.IsActive && c.Code == currencyCode, cancellationToken);
        var shipping = currency && await db.DeliveryAreas.AnyAsync(a => a.IsActive && a.Governorate != null &&
            a.Governorate.IsActive && a.CurrencyCode == currencyCode, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { categories, products, stock, currency, shipping }));
    }
}
