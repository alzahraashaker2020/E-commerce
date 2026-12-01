using Shop.Application.Marketing;using Xunit;
namespace Shop.Application.Tests.Marketing;
public class MarketingPolicyTests{
 [Fact]public void Consent_deduplication_optout_and_exclusions_have_conservative_precedence(){
  var people=new[]{new MarketingCustomer(1,"Buyer@EXAMPLE.invalid",true,2,DateTime.UtcNow),new MarketingCustomer(2,"no@example.invalid",false,0,null)};
  var all=MarketingPolicy.Audience(people,new[]{"buyer@example.invalid","no@example.invalid","signup@example.invalid"},Array.Empty<string>(),"all",90,DateTime.UtcNow);
  Assert.Equal(2,all.Count);Assert.Equal("Both",all.Single(a=>a.Email=="buyer@example.invalid").Source);Assert.DoesNotContain(all,a=>a.Email=="no@example.invalid");
  var blocked=MarketingPolicy.Audience(people,new[]{"buyer@example.invalid"},new[]{"BUYER@example.invalid"},"all",90,DateTime.UtcNow);Assert.Empty(blocked);
 }
 [Fact]public void Segments_use_delivered_history_without_fabricating_purchases(){
  var now=DateTime.UtcNow;var people=new[]{new MarketingCustomer(1,"repeat@example.invalid",true,2,now.AddDays(-100)),new MarketingCustomer(2,"new@example.invalid",true,0,null),new MarketingCustomer(3,"recent@example.invalid",true,1,now)};
  Assert.Equal("repeat@example.invalid",Assert.Single(MarketingPolicy.Audience(people,Array.Empty<string>(),Array.Empty<string>(),"repeat",90,now)).Email);
  Assert.Equal("new@example.invalid",Assert.Single(MarketingPolicy.Audience(people,Array.Empty<string>(),Array.Empty<string>(),"no-purchases",90,now)).Email);
  Assert.Equal("repeat@example.invalid",Assert.Single(MarketingPolicy.Audience(people,Array.Empty<string>(),Array.Empty<string>(),"lapsed",90,now)).Email);
 }
 [Fact]public void Conflicting_customer_consent_and_invalid_emails_never_become_recipients(){
  var p=new[]{new MarketingCustomer(1,"same@example.invalid",true,1,null),new MarketingCustomer(2,"SAME@example.invalid",false,0,null),new MarketingCustomer(3,"invalid",true,0,null)};Assert.Empty(MarketingPolicy.Audience(p,new[]{"same@example.invalid","bad\n@example.invalid"},Array.Empty<string>(),"all",90,DateTime.UtcNow));
 }
 [Fact]public void Draft_validation_rejects_sent_state_header_injection_and_duplicate_suppressions(){
  var d=new MarketingDocument{Campaigns=new(){new(){Id=Guid.NewGuid().ToString(),Name="Test",Subject="Hello",State="Sent"}}};Assert.Throws<InvalidOperationException>(()=>MarketingPolicy.Validate(d));d.Campaigns[0].State="Draft";d.Campaigns[0].Subject="Header\r\nInjection";Assert.Throws<InvalidOperationException>(()=>MarketingPolicy.Validate(d));d.Campaigns.Clear();d.Suppressions=new(){new(){Email="same@example.invalid"},new(){Email="SAME@example.invalid"}};Assert.Throws<InvalidOperationException>(()=>MarketingPolicy.Validate(d));
 }
}
