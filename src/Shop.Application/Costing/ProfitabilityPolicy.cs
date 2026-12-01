namespace Shop.Application.Costing;

public sealed record CostLine(int Id, int ProductId, int? VariantId, string Name, string? Size, string? Color,
    int Quantity, decimal? UnitCost, string? CostCurrency, DateTime? CapturedAtUtc);
public sealed record CostReturn(int ItemId, int Quantity, bool Restocked, string State, decimal RefundAmount);
public sealed record ProfitOrder(int Id, string Number, DateTime PlacedAt, string Currency, decimal Subtotal,
    decimal Discount, decimal Tax, IReadOnlyList<CostLine> Lines, IReadOnlyList<CostReturn> Returns);
public sealed record ProfitLine(int Id, int ProductId, int? VariantId, string Name, string? Size, string? Color,
    int Quantity, int RestockedQuantity, decimal? UnitCost, string? CostCurrency, DateTime? CapturedAtUtc, decimal? CostOfGoods);
public sealed record ProfitOrderResult(int Id, string OrderNumber, DateTime PlacedAt, string CurrencyCode,
    decimal MerchandiseSales, decimal RecordedRefunds, decimal? NetSales, decimal? CostOfGoods,
    decimal? GrossProfit, decimal? MarginPercent, int Units, int CostKnownUnits, string[] Reasons, IReadOnlyList<ProfitLine> Items);
public sealed record ProfitSummary(int DeliveredOrders, decimal MerchandiseSales, decimal RecordedRefunds,
    decimal? NetSales, decimal? CostOfGoods, decimal? GrossProfit, decimal? MarginPercent,
    int IncompleteOrders, int KnownProfitOrders, decimal KnownProfitSubtotal, int Units, int CostKnownUnits);

/// <summary>Merchandise gross margin only; no cash, tax/refund allocation or overhead estimates.</summary>
public static class ProfitabilityPolicy
{
    public static ProfitOrderResult Calculate(ProfitOrder order)
    {
        var reasons = new HashSet<string>(); var lines = new List<ProfitLine>();
        decimal sales = order.Subtotal - order.Discount;
        decimal refunds = order.Returns.Where(r => r.State == "Completed").Sum(r => r.RefundAmount);
        if (order.Returns.Any(r => r.State == "Received")) reasons.Add("return-settlement-pending");
        bool taxRefund = order.Tax != 0 && refunds != 0;
        if (taxRefund) reasons.Add("refund-tax-allocation-unknown");
        if (sales < 0 || refunds < 0 || (order.Tax == 0 && refunds > sales)) reasons.Add("invalid-sales-data");
        foreach (var item in order.Lines)
        {
            int returned = order.Returns.Where(r => r.ItemId == item.Id && r.Restocked && r.State is "Received" or "Completed").Sum(r => r.Quantity);
            bool known = item.CapturedAtUtc.HasValue && item.UnitCost.HasValue && item.UnitCost >= 0 && item.CostCurrency == order.Currency;
            if (!item.CapturedAtUtc.HasValue || !item.UnitCost.HasValue) reasons.Add("historical-cost-unknown");
            else if (item.CostCurrency != order.Currency) reasons.Add("cost-currency-mismatch");
            else if (item.UnitCost < 0) reasons.Add("invalid-cost-data");
            if (item.Quantity <= 0 || returned < 0 || returned > item.Quantity) { reasons.Add("invalid-return-quantity"); known = false; }
            lines.Add(new(item.Id, item.ProductId, item.VariantId, item.Name, item.Size, item.Color, item.Quantity, returned,
                item.UnitCost, item.CostCurrency, item.CapturedAtUtc, known ? item.UnitCost!.Value * (item.Quantity - returned) : null));
        }
        decimal? netSales = taxRefund ? null : sales - refunds;
        decimal? cost = lines.All(l => l.CostOfGoods.HasValue) && lines.Count > 0 ? lines.Sum(l => l.CostOfGoods!.Value) : null;
        if (lines.Count == 0) reasons.Add("historical-cost-unknown");
        decimal? profit = reasons.Count == 0 ? netSales - cost : null;
        return new(order.Id, order.Number, order.PlacedAt, order.Currency, sales, refunds, netSales, cost, profit,
            profit.HasValue && netSales > 0 ? decimal.Round(profit.Value / netSales.Value * 100, 2) : null,
            lines.Sum(l => l.Quantity), lines.Where(l => l.CostOfGoods.HasValue).Sum(l => l.Quantity), reasons.OrderBy(r => r).ToArray(), lines);
    }
    public static ProfitSummary Summarize(IReadOnlyList<ProfitOrderResult> rows)
    {
        decimal? sales = rows.All(r => r.NetSales.HasValue) ? rows.Sum(r => r.NetSales!.Value) : null;
        decimal? cost = rows.All(r => r.CostOfGoods.HasValue) ? rows.Sum(r => r.CostOfGoods!.Value) : null;
        decimal? profit = rows.All(r => r.GrossProfit.HasValue) ? rows.Sum(r => r.GrossProfit!.Value) : null;
        return new(rows.Count, rows.Sum(r => r.MerchandiseSales), rows.Sum(r => r.RecordedRefunds), sales, cost, profit,
            profit.HasValue && sales > 0 ? decimal.Round(profit.Value / sales.Value * 100,2) : null,
            rows.Count(r => !r.GrossProfit.HasValue), rows.Count(r => r.GrossProfit.HasValue), rows.Sum(r => r.GrossProfit ?? 0), rows.Sum(r => r.Units), rows.Sum(r => r.CostKnownUnits));
    }
}
