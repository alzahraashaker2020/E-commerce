using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Application.Marketing;
using Shop.DAL.Data;
using Shop.DAL.Models;
namespace Shop.Infrastructure.Marketing;
public sealed record MarketingAudience(IReadOnlyList<AudienceMember> Items,int TotalCount,int Page,int PageSize,int ConsentedCustomers,int NewsletterSignups,int Suppressed,string Segment,bool NewsletterIncluded,DateTime GeneratedAtUtc);
public sealed class MarketingService{
 private readonly ShopContext _db;private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);public MarketingService(ShopContext db)=>_db=db;
 public async Task<MarketingDocument> Read(CancellationToken ct=default){
  await _db.Database.OpenConnectionAsync(ct);try{using var cmd=_db.Database.GetDbConnection().CreateCommand();cmd.CommandText="SELECT \"Version\",\"Document\" FROM \"MarketingWorkspace\" WHERE \"Id\"=1";using var r=await cmd.ExecuteReaderAsync(ct);if(!await r.ReadAsync(ct))return new();var doc=JsonSerializer.Deserialize<MarketingDocument>(r.GetString(1),Json)!;doc.Version=r.GetInt32(0);return doc;}finally{await _db.Database.CloseConnectionAsync();}
 }
 public async Task<bool> Save(MarketingDocument doc,bool discounts,CancellationToken ct=default){
  MarketingPolicy.Validate(doc);var codes=doc.Campaigns.Where(c=>c.State=="Draft"&&c.CouponCode!="").Select(c=>c.CouponCode.Trim().ToLower()).Distinct().ToArray();
  if(codes.Length>0&&(!discounts||await _db.Discounts.CountAsync(d=>codes.Contains(d.Code.ToLower()),ct)!=codes.Length))throw new InvalidOperationException("Choose discount codes belonging to this store and included in its plan.");
  foreach(var s in doc.Suppressions)s.Email=MarketingPolicy.Email(s.Email);foreach(var c in doc.Campaigns)c.CouponCode=c.CouponCode.Trim();
  int old=doc.Version;if(old==int.MaxValue)throw new InvalidOperationException("Reload the marketing workspace.");doc.Version++;doc.UpdatedAtUtc=DateTime.UtcNow;
  string json=JsonSerializer.Serialize(doc,Json);int changed=old==0?await _db.Database.ExecuteSqlRawAsync(SqlServerSupport.InsertMissing(_db,"MarketingWorkspace","Id,Version,Document","1,{0},{1}","Id=1","INSERT INTO \"MarketingWorkspace\" VALUES (1,{0},{1}) ON CONFLICT (\"Id\") DO NOTHING"),new object[]{doc.Version,json},ct):await _db.Database.ExecuteSqlRawAsync("UPDATE \"MarketingWorkspace\" SET \"Version\"={0},\"Document\"={1} WHERE \"Id\"=1 AND \"Version\"={2}",new object[]{doc.Version,json,old},ct);return changed==1;
 }
 public async Task<MarketingAudience> Audience(string segment,int days,int page,int size,bool newsletter,CancellationToken ct=default){
  var workspace=await Read(ct);var customers=await _db.Customers.AsNoTracking().Select(c=>new{c.Id,c.Email,c.MarketingConsent}).ToListAsync(ct);
  var purchase=await _db.Orders.AsNoTracking().Where(o=>o.CustomerId.HasValue&&o.Status==OrderStatus.Delivered).GroupBy(o=>o.CustomerId!.Value).Select(g=>new{Id=g.Key,Count=g.Count(),Last=g.Max(o=>o.PlacedAt)}).ToListAsync(ct);var byId=purchase.ToDictionary(p=>p.Id);var subscribers=new List<string>();
  if(newsletter){await _db.Database.OpenConnectionAsync(ct);try{using var cmd=_db.Database.GetDbConnection().CreateCommand();cmd.CommandText="SELECT \"Email\" FROM \"StorefrontSubscribers\"";using var r=await cmd.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))subscribers.Add(r.GetString(0));}finally{await _db.Database.CloseConnectionAsync();}}
  var people=customers.Select(c=>new MarketingCustomer(c.Id,c.Email,c.MarketingConsent,byId.GetValueOrDefault(c.Id)?.Count??0,byId.TryGetValue(c.Id,out var p)?DateTime.SpecifyKind(p.Last,DateTimeKind.Utc):null)).ToList();var blocked=workspace.Suppressions.Select(s=>s.Email).ToArray();var now=DateTime.UtcNow;
  var all=MarketingPolicy.Audience(people,subscribers,blocked,segment,days,now);return new(all.Skip((page-1)*size).Take(size).ToList(),all.Count,page,size,people.Count(c=>c.Consent&&MarketingPolicy.ValidEmail(c.Email)),subscribers.Select(MarketingPolicy.Email).Distinct().Count(),blocked.Length,segment,newsletter,now);
 }
}
