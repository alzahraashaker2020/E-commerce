using Shop.Application.Checkout;using Xunit;
namespace Shop.Application.Tests.Checkout;
public class PromotionPolicyTests{
 [Fact]public void Limits_minimum_customer_identity_and_cap_are_independent(){var r=new PromotionRule{Id=1,MinimumSubtotal=100,MaximumDiscount=12,TotalLimit=5,PerCustomerLimit=1};var d=new DiscountSnapshot(true,null,null,true,20);var now=DateTime.UtcNow;Assert.Equal(12,PromotionPolicy.Amount(d,r,100,0,0,true,now));Assert.Equal(0,PromotionPolicy.Amount(d,r,99,0,0,true,now));Assert.Equal(0,PromotionPolicy.Amount(d,r,100,5,0,true,now));Assert.Equal(0,PromotionPolicy.Amount(d,r,100,0,1,true,now));Assert.Equal(0,PromotionPolicy.Amount(d,r,100,0,0,false,now));}
 [Fact]public void Expired_discount_and_invalid_limits_are_not_usable(){var r=new PromotionRule{Id=1};Assert.Equal(0,PromotionPolicy.Amount(new(true,null,DateTime.UtcNow.AddDays(-1),false,20),r,100,0,0,true,DateTime.UtcNow));r.TotalLimit=0;Assert.Throws<InvalidOperationException>(()=>r.Validate());}
}
