using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Shop.Application.Orders;
using Shop.BLL.Response_VM;
namespace Shop.Api.Security;

public sealed class MerchantPermissionFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var action = context.ActionDescriptor as ControllerActionDescriptor;
        if (action is null || (!context.HttpContext.Request.Path.StartsWithSegments("/api/merchant") && action.ControllerTypeInfo.Namespace != "Shop.Api.Controllers.Merchant") ||
            (action.ControllerName == "MerchantAuth" && action.ActionName is "Login" or "Handoff")) { await next(); return; }
        if (context.HttpContext.User.Identity?.IsAuthenticated != true || !context.HttpContext.User.IsInRole("Merchant")) { await next(); return; }
        // Resolve the store-scoped context only after confirming a merchant request.
        // Platform/carrier/public controllers deliberately have no tenant database.
        var access = await context.HttpContext.RequestServices.GetRequiredService<MerchantAccess>().Read();
        var required = Required(action.ControllerName, action.ActionName, HttpMethods.IsGet(context.HttpContext.Request.Method));
        if (action.ControllerName == "MerchantShipping" && action.ActionName == "Apply" && context.ActionArguments.TryGetValue("command", out var value) && value is ShippingCommand command)
            required = ShippingPermission(command.Action);
        if (access?.IsOwner == true || (access is not null && action.ControllerName == "MerchantSession" && action.ActionName is "Get" or "Password") ||
            (required is not null && MerchantAccess.Allows(access, required))) { await next(); return; }
        context.Result = new ObjectResult(ApiResponse<object>.Fail("You do not have permission for this action.", 403)) { StatusCode = 403 };
    }
    public static string[]? ShippingPermission(string? action) => action?.Trim() switch {
        "Shipment" or "DeliveryFailed" => new[] { "shipping.manage" },
        "Collect" or "Remit" or "Direct" or "Reverse" => new[] { "finance.manage" },
        _ => null
    };
    public static string[]? Required(string controller, string action, bool read) => controller switch
    {
        "MerchantSession" => Array.Empty<string>(),
        "MerchantProducts" or "MerchantCategories" or "MerchantSizes" or "MerchantColors" => new[] { read ? "catalog.view" : "catalog.manage" },
        "MerchantInventory" or "MerchantInventoryMovements" => read ? new[] { "catalog.view" } : null,
        "MerchantOrders" => new[] { read ? "orders.view" : "orders.manage" },
        "MerchantTrackingAccess" => read ? new[] { "orders.view" } : null,
        "MerchantCustomers" => read ? new[] { "customers.view" } : null,
        "MerchantCustomerProfile" => new[] { read ? "customers.view" : "customers.manage" },
        "MerchantProductCosts" => new[] { read ? "costs.view" : "costs.manage" },
        "MerchantCatalogImport" => new[] { "catalog.manage" },
        "MerchantProfitability" => read ? new[] { "profitability.view" } : null,
        "MerchantSales" or "MerchantSetup" => read ? new[] { "reports.view" } : null,
        "MerchantShipping" => read ? (action == "Collections" ? new[] { "finance.view" } : new[] { "shipping.view", "finance.view" }) : null,
        "MerchantDispatch" => new[] { read ? "shipping.view" : "shipping.manage" },
        "MerchantReturns" => new[] { read ? "returns.view" : "returns.manage" },
        "MerchantPromotions" => new[] { "discounts.manage" },
        "MerchantDiscounts" => new[] { "discounts.manage" },
        "MerchantMarketing" => new[] { "marketing.manage" },
        "MerchantUploads" => new[] { "catalog.manage", "design.manage" },
        "MerchantStorefront" => new[] { "design.manage" },
        "MerchantCurrencies" or "MerchantSettings" => read ? new[] { "settings.view", "catalog.view", "orders.view", "design.manage", "shipping.view", "finance.view" } : new[] { "settings.manage" },
        "MerchantOrderStatuses" => read ? new[] { "orders.view", "settings.view" } : new[] { "settings.manage" },
        "MerchantDelivery" => read ? new[] { "shipping.view", "settings.view", "orders.view" } : new[] { "settings.manage" },
        "MerchantNotifications" => new[] { "notifications.manage" },
        "MerchantActivity" => read ? new[] { "activity.view" } : null,
        _ => null
    };
}
