using System.ComponentModel.DataAnnotations;
namespace Shop.Application.Marketing;
public sealed class MarketingDocument{
 public int Version{get;set;}public DateTime? UpdatedAtUtc{get;set;}
 public List<CampaignDraft> Campaigns{get;set;}=new();public List<MarketingSuppression> Suppressions{get;set;}=new();
}
public sealed class CampaignDraft{
 public string Id{get;set;}="";public string Name{get;set;}="";public string Subject{get;set;}="";public string Body{get;set;}="";public string Segment{get;set;}="all";public int LapsedDays{get;set;}=90;public string CouponCode{get;set;}="";public string State{get;set;}="Draft";
}
public sealed class MarketingSuppression{public string Email{get;set;}="";public string Reason{get;set;}="";}
public sealed record MarketingCustomer(int Id,string Email,bool Consent,int DeliveredOrders,DateTime? LastDeliveredAt);
public sealed record AudienceMember(string Email,string Source,int DeliveredOrders,DateTime? LastDeliveredAt);
public static class MarketingPolicy{
 public static readonly string[] Segments={"all","customers","newsletter","repeat","no-purchases","lapsed"};
 public static string Email(string value)=>value.Trim().ToLowerInvariant();
 public static bool ValidEmail(string? value)=>!string.IsNullOrWhiteSpace(value)&&value.Length<=200&&new EmailAddressAttribute().IsValid(value)&&!value.Contains('\r')&&!value.Contains('\n');
 public static void Validate(MarketingDocument doc){
  if(doc.Version<0||doc.Campaigns is null||doc.Suppressions is null||doc.Campaigns.Count>100||doc.Suppressions.Count>1000)throw new InvalidOperationException("Use at most 100 campaign drafts and 1000 suppressed emails.");
  if(doc.Campaigns.Any(c=>c is null||!Guid.TryParse(c.Id,out var id)||id==Guid.Empty||string.IsNullOrWhiteSpace(c.Name)||c.Name.Length>100||string.IsNullOrWhiteSpace(c.Subject)||c.Subject.Length>180||c.Subject.Contains('\r')||c.Subject.Contains('\n')||c.Body is null||c.Body.Length>10000||!Segments.Contains(c.Segment)||c.LapsedDays is <7 or >365||c.State is not ("Draft" or "Archived")||c.CouponCode is null||c.CouponCode.Length>50)||doc.Campaigns.GroupBy(c=>Guid.Parse(c.Id)).Any(g=>g.Count()>1))throw new InvalidOperationException("Check campaign name, subject, body, audience and draft status.");
  if(doc.Suppressions.Any(s=>s is null||!ValidEmail(s.Email)||s.Reason is null||s.Reason.Length>200)||doc.Suppressions.GroupBy(s=>Email(s.Email)).Any(g=>g.Count()>1))throw new InvalidOperationException("Use unique valid suppressed emails with a reason up to 200 characters.");
 }
 public static IReadOnlyList<AudienceMember> Audience(IEnumerable<MarketingCustomer> customers,IEnumerable<string> newsletter,IEnumerable<string> suppressions,string segment,int days,DateTime now){
  var people=customers.Where(c=>ValidEmail(c.Email)).GroupBy(c=>Email(c.Email)).ToDictionary(g=>g.Key,g=>g.ToList());var subscribers=newsletter.Where(ValidEmail).Select(Email).ToHashSet(StringComparer.Ordinal);var blocked=suppressions.Select(Email).ToHashSet(StringComparer.Ordinal);var result=new List<AudienceMember>();
  foreach(var email in people.Keys.Concat(subscribers).Distinct(StringComparer.Ordinal)){
   var rows=people.GetValueOrDefault(email);bool customer=rows is not null,signup=subscribers.Contains(email);
   if(blocked.Contains(email)||customer&&rows!.Any(c=>!c.Consent)||!signup&&!customer)continue;
   int count=rows?.Sum(c=>c.DeliveredOrders)??0;DateTime? last=rows?.Max(c=>c.LastDeliveredAt);
   bool include=segment switch{"all"=>true,"customers"=>customer,"newsletter"=>signup,"repeat"=>customer&&count>=2,"no-purchases"=>customer&&count==0,"lapsed"=>customer&&last.HasValue&&last<=now.AddDays(-days),_=>false};
   if(include)result.Add(new(email,customer&&signup?"Both":customer?"Customer":"Newsletter",count,last));
  }
  return result.OrderBy(c=>c.Email,StringComparer.Ordinal).ToList();
 }
}
