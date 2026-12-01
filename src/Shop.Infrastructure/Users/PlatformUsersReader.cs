using Microsoft.EntityFrameworkCore;using Microsoft.Extensions.Configuration;using Microsoft.Data.Sqlite;using Shop.Api.Tenancy;using Shop.DAL.Data;
namespace Shop.Infrastructure.Users;
public sealed record DirectoryUser(string Id,string Kind,string Username,string Name,string Email,string Phone,string State,string Role,string? StoreId,string StoreName,string Host,DateTime? CreatedAtUtc);
public sealed record UserDirectoryPage(IReadOnlyList<DirectoryUser> Items,int TotalCount,int Page,int PageSize,string Kind,string? StoreId);
/// <summary>Explicit store selection; read-only projections, never tenant provisioning or account mutation.</summary>
public sealed class PlatformUsersReader{
 private readonly PlatformContext _platform;private readonly IConfiguration _config;public PlatformUsersReader(PlatformContext platform,IConfiguration config){_platform=platform;_config=config;}
 public static readonly string[] Kinds={"operators","applications","carriers","merchants","staff","customers"};
 private static async Task<UserDirectoryPage> Page(IQueryable<DirectoryUser> query,int page,int size,string kind,string? store,CancellationToken ct){int count=await query.CountAsync(ct);var rows=await query.Skip((page-1)*size).Take(size).ToListAsync(ct);return new(rows.Select(r=>r with{CreatedAtUtc=r.CreatedAtUtc.HasValue?DateTime.SpecifyKind(r.CreatedAtUtc.Value,DateTimeKind.Utc):null}).ToList(),count,page,size,kind,store);}
 public async Task<UserDirectoryPage> Read(string kind,string? storeId,string? search,int page,int size,CancellationToken ct=default){
  string term=(search??"").Trim().ToLowerInvariant();
  if(kind=="operators"){
   var q=_platform.Operators.AsNoTracking();if(term!="")q=q.Where(u=>u.Username.ToLower().Contains(term));
   return await Page(q.OrderBy(u=>u.Username).ThenBy(u=>u.Id).Select(u=>new DirectoryUser(u.Id.ToString(),kind,u.Username,u.Username,"","","Configured","Platform operator",null,"","",null)),page,size,kind,null,ct);
  }
  if(kind=="carriers"){
   var q=_platform.ShippingCompanies.AsNoTracking();if(term!="")q=q.Where(u=>u.Username.ToLower().Contains(term)||u.Name.ToLower().Contains(term)||u.Email.ToLower().Contains(term)||u.Phone.Contains(term));
   return await Page(q.OrderBy(u=>u.Name).ThenBy(u=>u.Id).Select(u=>new DirectoryUser(u.Id,kind,u.Username,u.Name,u.Email,u.Phone,u.IsActive?"Active":"Disabled","Shipping company",null,"","",null)),page,size,kind,null,ct);
  }
  if(kind=="applications"){
   var q=_platform.MerchantApplications.AsNoTracking();if(term!="")q=q.Where(u=>u.Username.ToLower().Contains(term)||u.FullName.ToLower().Contains(term)||u.Email.ToLower().Contains(term)||u.StoreName.ToLower().Contains(term));
   return await Page(q.OrderByDescending(u=>u.CreatedAtUtc).ThenBy(u=>u.Id).Select(u=>new DirectoryUser(u.Id,kind,u.Username,u.FullName,u.Email,u.Phone,u.State,"Applicant",u.StoreId,u.StoreName,"",u.CreatedAtUtc)),page,size,kind,null,ct);
  }
  if(kind is not ("merchants" or "staff" or "customers"))throw new ArgumentException("Select a supported account type.");
  if(string.IsNullOrWhiteSpace(storeId))throw new ArgumentException("Choose a store before viewing its accounts.");
  var store=await _platform.Stores.AsNoTracking().SingleOrDefaultAsync(s=>s.Id==storeId,ct)??throw new KeyNotFoundException("Store not found.");
  if(store.State is not ("Active" or "Suspended"))throw new InvalidOperationException("Choose a ready store.");
  var options=new DbContextOptionsBuilder<ShopContext>();var connection=StoreConnections.Read(_config,store.ConnectionKey);
  if(connection.Provider=="Sqlite")options.UseSqlite(new SqliteConnectionStringBuilder(connection.Connection){Mode=SqliteOpenMode.ReadOnly}.ToString());else StoreConnections.Configure(options,_config,store.ConnectionKey);
  await using var db=new ShopContext(options.Options);
  if(kind=="customers"){
   var q=db.Customers.AsNoTracking();if(term!="")q=q.Where(u=>u.FullName.ToLower().Contains(term)||u.Email.ToLower().Contains(term)||(u.Phone!=null&&u.Phone.Contains(term)));
   return await Page(q.OrderBy(u=>u.Id).Select(u=>new DirectoryUser(u.Id.ToString(),kind,u.Email,u.FullName,u.Email,u.Phone??"",u.IsRegistered?"Registered":"Profile only","Customer",store.Id,store.Name,store.Host,u.CreatedAt)),page,size,kind,store.Id,ct);
  }else{
   var q=db.AdminUsers.AsNoTracking().Where(u=>kind=="staff"?u.Role!.Name=="MerchantStaff":u.Role!.Name=="Admin"||u.Role.Name=="Merchant");
   if(term!="")q=q.Where(u=>u.Username.ToLower().Contains(term)||u.Email.ToLower().Contains(term));
   return await Page(q.OrderBy(u=>u.Username).ThenBy(u=>u.Id).Select(u=>new DirectoryUser(u.Id.ToString(),kind,u.Username,u.Username,u.Email,"",!u.IsActive?"Disabled":kind=="staff"&&u.StaffMembership==null?"Missing membership":"Active",kind=="staff"?(u.StaffMembership==null?"Unassigned":u.StaffMembership.StaffRole.Name):"Owner",store.Id,store.Name,store.Host,null)),page,size,kind,store.Id,ct);
  }
 }
}
