namespace Shop.Application.Checkout;
public sealed class PromotionRule {
 public int Id {get;set;} public int Version {get;set;} public bool Automatic {get;set;} public decimal MinimumSubtotal {get;set;} public decimal? MaximumDiscount {get;set;} public int? TotalLimit {get;set;} public int? PerCustomerLimit {get;set;}
 public void Validate(){if(Id<1||Version<0||MinimumSubtotal<0||MaximumDiscount is <=0||TotalLimit is <=0||PerCustomerLimit is <=0)throw new InvalidOperationException("Enter valid promotion limits.");}
}
public sealed record PromotionSelection(int DiscountId,decimal Amount,string? Message=null,int RuleVersion=0);
public interface ICheckoutPromotions {
 Task<PromotionSelection> Resolve(string? code,decimal subtotal,int? customerId,CancellationToken ct);
 Task<bool> Reserve(PromotionSelection selection,string orderNumber,int? customerId,string? visitor,CancellationToken ct);
}
public static class PromotionPolicy {
 public static decimal Amount(DiscountSnapshot snapshot,PromotionRule rule,decimal subtotal,int used,int customerUses,bool loggedIn,DateTime now){
 if(subtotal<rule.MinimumSubtotal||rule.TotalLimit.HasValue&&used>=rule.TotalLimit||rule.PerCustomerLimit.HasValue&&(!loggedIn||customerUses>=rule.PerCustomerLimit))return 0;
 var amount=DiscountPolicy.Calculate(snapshot,subtotal,now).Amount;
 return Math.Max(0,Math.Min(amount,rule.MaximumDiscount??decimal.MaxValue));
 }
}

public sealed class PromotionContentionException:Exception{}
