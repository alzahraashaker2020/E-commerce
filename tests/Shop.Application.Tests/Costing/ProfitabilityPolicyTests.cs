using Shop.Application.Costing;
using Xunit;
namespace Shop.Application.Tests.Costing;

public class ProfitabilityPolicyTests
{
    private static ProfitOrder Order(decimal? cost=30, string? currency="EGP", bool captured=true,
        decimal discount=20, decimal tax=0, params CostReturn[] returns) => new(1,"COST-1",DateTime.UtcNow,"EGP",200,discount,tax,
        new[]{new CostLine(7,11,12,"Original product","M","Red",2,cost,currency,captured?DateTime.UtcNow:null)}, returns);

    [Fact] public void Discounts_reduce_sales_and_historical_cost_drives_gross_margin()
    {
        var row=ProfitabilityPolicy.Calculate(Order());
        Assert.Equal(180m,row.NetSales); Assert.Equal(60m,row.CostOfGoods); Assert.Equal(120m,row.GrossProfit);
        Assert.Equal(66.67m,row.MarginPercent); Assert.Empty(row.Reasons);
    }
    [Theory] [InlineData(null,"EGP",true,"historical-cost-unknown")]
    [InlineData(30,"EGP",false,"historical-cost-unknown")]
    [InlineData(30,"USD",true,"cost-currency-mismatch")]
    [InlineData(-1,"EGP",true,"invalid-cost-data")]
    public void Unknown_or_invalid_historical_cost_never_becomes_zero(int? cost,string currency,bool captured,string reason)
    {
        var row=ProfitabilityPolicy.Calculate(Order(cost,currency,captured));
        Assert.Null(row.GrossProfit); Assert.Null(row.CostOfGoods); Assert.Contains(reason,row.Reasons);
    }
    [Fact] public void Explicit_zero_is_known_and_losses_are_negative()
    {
        Assert.Equal(180m,ProfitabilityPolicy.Calculate(Order(0)).GrossProfit);
        Assert.Equal(-20m,ProfitabilityPolicy.Calculate(Order(100)).GrossProfit);
    }
    [Theory] [InlineData(true,30,60)] [InlineData(false,60,30)]
    public void Completed_refund_reduces_sales_but_only_actual_restock_reduces_cost(bool restocked,decimal cost,decimal profit)
    {
        var row=ProfitabilityPolicy.Calculate(Order(returns:new CostReturn(7,1,restocked,"Completed",90)));
        Assert.Equal(90m,row.NetSales); Assert.Equal(cost,row.CostOfGoods); Assert.Equal(profit,row.GrossProfit);
    }
    [Fact] public void Received_return_blocks_margin_until_settled_and_tax_refund_is_not_guessed()
    {
        var pending=ProfitabilityPolicy.Calculate(Order(returns:new CostReturn(7,1,true,"Received",0)));
        Assert.Equal(30m,pending.CostOfGoods); Assert.Null(pending.GrossProfit); Assert.Contains("return-settlement-pending",pending.Reasons);
        var taxed=ProfitabilityPolicy.Calculate(Order(tax:28,returns:new CostReturn(7,1,true,"Completed",100)));
        Assert.Null(taxed.NetSales); Assert.Null(taxed.GrossProfit); Assert.Contains("refund-tax-allocation-unknown",taxed.Reasons);
    }
    [Fact] public void Pending_rejected_and_cancelled_returns_do_not_change_sales_or_cost()
    {
        foreach(var state in new[]{"Requested","Approved","Rejected","Cancelled"})
        {
            var row=ProfitabilityPolicy.Calculate(Order(returns:new CostReturn(7,1,true,state,90)));
            Assert.Equal(180m,row.NetSales); Assert.Equal(60m,row.CostOfGoods); Assert.Equal(120m,row.GrossProfit);
        }
    }
    [Fact] public void Full_restock_and_refund_zero_margin_denominator_and_invalid_quantity_are_safe()
    {
        var row=ProfitabilityPolicy.Calculate(Order(returns:new CostReturn(7,2,true,"Completed",180)));
        Assert.Equal(0m,row.NetSales); Assert.Equal(0m,row.CostOfGoods); Assert.Equal(0m,row.GrossProfit); Assert.Null(row.MarginPercent);
        var invalid=ProfitabilityPolicy.Calculate(Order(returns:new CostReturn(7,3,true,"Completed",180)));
        Assert.Null(invalid.GrossProfit); Assert.Contains("invalid-return-quantity",invalid.Reasons);
    }
    [Fact] public void Aggregate_marks_missing_orders_and_labels_only_complete_subset()
    {
        var summary=ProfitabilityPolicy.Summarize(new[]{ProfitabilityPolicy.Calculate(Order()),ProfitabilityPolicy.Calculate(Order(null))});
        Assert.Equal(2,summary.DeliveredOrders); Assert.Equal(1,summary.IncompleteOrders); Assert.Null(summary.GrossProfit); Assert.Null(summary.CostOfGoods);
        Assert.Equal(120m,summary.KnownProfitSubtotal); Assert.Equal(1,summary.KnownProfitOrders); Assert.Equal(2,summary.CostKnownUnits); Assert.Equal(4,summary.Units);
        var empty=ProfitabilityPolicy.Summarize(Array.Empty<ProfitOrderResult>()); Assert.Equal(0m,empty.GrossProfit); Assert.Null(empty.MarginPercent);
    }
}
