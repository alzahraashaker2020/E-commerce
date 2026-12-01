using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Shop.Api.Controllers.Merchant;
using Shop.Api.Security;
using Shop.Application.Orders;
using Shop.BLL.Response_VM;
using Shop.BLL.Security;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Xunit;
namespace Shop.RegressionTests;

public sealed class MerchantStaffTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private ShopContext _db = null!;
    private readonly PasswordHasherService _passwords = new();
    private int _ownerId;
    public async Task InitializeAsync() {
        await _connection.OpenAsync(); _db = new(new DbContextOptionsBuilder<ShopContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync(); _ownerId = await _db.AdminUsers.Where(a => a.Role!.Name == "Admin" || a.Role.Name == "Merchant").Select(a => a.Id).FirstAsync();
    }
    public async Task DisposeAsync() { await _db.DisposeAsync(); await _connection.DisposeAsync(); }
    private MerchantAccess Access(int id, string? stamp = null) {
        var claims = new List<Claim> { new(ClaimTypes.Role, "Merchant"), new("actor_id", id.ToString()) };
        if (stamp is not null) claims.Add(new("merchant_staff_stamp", stamp));
        return new(_db, new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) } });
    }
    private MerchantStaffController Owner() => new(_db, Access(_ownerId), _passwords) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
    private async Task<MerchantStaffMember> Create(string[] permissions) {
        Assert.IsType<OkObjectResult>(await Owner().CreateRole(new() { Name = "Test role", Permissions = permissions }));
        string id = await _db.MerchantStaffRoles.Select(r => r.Id).SingleAsync();
        Assert.IsType<OkObjectResult>(await Owner().CreateMember(new() { Username = "employee", Email = "employee@example.invalid", Password = "Staff-Test-Password-123", RoleId = id }));
        return await _db.MerchantStaffMembers.Include(m => m.AdminUser).ThenInclude(a => a.Role).Include(m => m.StaffRole).SingleAsync();
    }
    [Fact]
    public async Task Existing_owner_keeps_access_and_staff_creation_never_creates_an_owner_or_returns_passwords() {
        Assert.True((await Access(_ownerId).Read())!.IsOwner);
        var member = await Create(new[] { "catalog.manage" });
        Assert.Equal("MerchantStaff", member.AdminUser.Role!.Name); Assert.True(_passwords.Verify(member.AdminUser.PasswordHash, "Staff-Test-Password-123"));
        var access = await Access(member.AdminUserId, member.SecurityStamp).Read(); Assert.NotNull(access); Assert.False(access!.IsOwner);
        Assert.True(MerchantAccess.Allows(access, "catalog.view")); Assert.False(MerchantAccess.Allows(access, "finance.view"));
        var response = Assert.IsType<OkObjectResult>(await Owner().Get()); var json = JsonSerializer.Serialize(response.Value);
        Assert.DoesNotContain("PasswordHash", json); Assert.DoesNotContain("Staff-Test-Password", json);
        Assert.IsType<NotFoundResult>(await Owner().UpdateMember(_ownerId, new() { RoleId = member.StaffRoleId, Revision = member.SecurityStamp, IsActive = false }));
        Assert.True((await _db.AdminUsers.FindAsync(_ownerId))!.IsActive);
    }
    [Fact]
    public async Task Permission_change_disable_and_reenable_revoke_existing_staff_sessions() {
        var member = await Create(new[] { "catalog.manage" }); string old = member.SecurityStamp;
        Assert.IsType<OkObjectResult>(await Owner().UpdateRole(member.StaffRoleId, new() { Name = "Test role", Permissions = new[] { "catalog.view" }, Version = 1 }));
        Assert.Null(await Access(member.AdminUserId, old).Read());
        string updated = member.SecurityStamp;
        Assert.False(MerchantAccess.Allows(await Access(member.AdminUserId, updated).Read(), "catalog.manage"));
        Assert.IsType<OkObjectResult>(await Owner().UpdateMember(member.AdminUserId, new() { RoleId = member.StaffRoleId, Revision = updated, IsActive = false }));
        Assert.Null(await Access(member.AdminUserId, updated).Read()); string disabled = member.SecurityStamp;
        Assert.IsType<OkObjectResult>(await Owner().UpdateMember(member.AdminUserId, new() { RoleId = member.StaffRoleId, Revision = disabled, IsActive = true }));
        Assert.Null(await Access(member.AdminUserId, disabled).Read()); Assert.Null(await Access(member.AdminUserId, old).Read());
        Assert.NotNull(await Access(member.AdminUserId, member.SecurityStamp).Read());
    }
    [Fact]
    public async Task Staff_cannot_manage_team_or_promote_itself_and_missing_membership_is_not_owner() {
        var member = await Create(new[] { "catalog.view" });
        var controller = new MerchantStaffController(_db, Access(member.AdminUserId, member.SecurityStamp), _passwords);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await controller.CreateRole(new() { Name = "Escalation", Permissions = MerchantAccess.Permissions })).StatusCode);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await controller.Get()).StatusCode);
        _db.MerchantStaffMembers.Remove(member); await _db.SaveChangesAsync();
        Assert.Null(await Access(member.AdminUserId).Read());
        Assert.False((await Access(_ownerId).Read()) is null);
    }
    [Fact]
    public async Task Global_filter_denies_manual_writes_finance_uploads_and_unknown_actions_for_read_only_staff() {
        var member = await Create(new[] { "catalog.view" });
        async Task<bool> Allowed(string controller, string action, string method, object? command = null) {
            var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, "Merchant"), new Claim("actor_id", member.AdminUserId.ToString()), new Claim("merchant_staff_stamp", member.SecurityStamp) }, "Test")) };
            http.Request.Method = method; http.Request.Path = "/api/merchant/test";
            http.RequestServices = new ServiceCollection().AddSingleton(Access(member.AdminUserId, member.SecurityStamp)).BuildServiceProvider();
            var actionContext = new ActionContext(http, new RouteData(), new ControllerActionDescriptor { ControllerName = controller, ActionName = action, ControllerTypeInfo = typeof(MerchantProductsController).GetTypeInfo() });
            var filters = new List<IFilterMetadata>(); var arguments = new Dictionary<string, object?>(); if (command is not null) arguments["command"] = command;
            var executing = new ActionExecutingContext(actionContext, filters, arguments, new object()); bool invoked = false;
            await new MerchantPermissionFilter().OnActionExecutionAsync(executing, () => { invoked = true; return Task.FromResult(new ActionExecutedContext(actionContext, filters, new object())); });
            if (!invoked) Assert.Equal(403, Assert.IsType<ObjectResult>(executing.Result).StatusCode); return invoked;
        }
        Assert.True(await Allowed("MerchantProducts", "GetAll", "GET"));
        Assert.False(await Allowed("MerchantProducts", "Create", "POST"));
        Assert.False(await Allowed("MerchantUploads", "Upload", "POST"));
        Assert.False(await Allowed("MerchantSales", "GetOverview", "GET"));
        Assert.False(await Allowed("MerchantStaff", "Get", "GET"));
        Assert.False(await Allowed("NewUnmappedController", "Get", "GET"));
        Assert.False(await Allowed("MerchantShipping", "Apply", "POST", new ShippingCommand(1, "test", "Direct")));
        Assert.Equal(new[] { "shipping.manage" }, MerchantPermissionFilter.ShippingPermission(" Shipment "));
        Assert.Null(MerchantPermissionFilter.ShippingPermission("Unknown"));
        Assert.Null(MerchantPermissionFilter.Required("MerchantShipping", "NewWriteAction", false));
        Assert.Null(MerchantPermissionFilter.Required("MerchantCustomers", "Create", false));
    }
    [Fact]
    public async Task Role_conflicts_and_owner_or_unknown_permissions_fail_without_mutating_the_role() {
        var member = await Create(new[] { "catalog.view" });
        Assert.Equal(400, Assert.IsType<ObjectResult>(await Owner().CreateRole(new() { Name = "Owner", Permissions = new[] { "catalog.view" } })).StatusCode);
        Assert.Equal(400, Assert.IsType<ObjectResult>(await Owner().CreateRole(new() { Name = "Unknown", Permissions = new[] { "staff.manage" } })).StatusCode);
        Assert.Equal(409, Assert.IsType<ObjectResult>(await Owner().UpdateRole(member.StaffRoleId, new() { Name = "Changed", Version = 99, Permissions = new[] { "finance.manage" } })).StatusCode);
        Assert.Equal(409, Assert.IsType<ObjectResult>(await Owner().DeleteRole(member.StaffRoleId, 1)).StatusCode);
        Assert.Equal("Test role", (await _db.MerchantStaffRoles.SingleAsync()).Name);
    }
    [Fact]
    public async Task Additive_schema_is_idempotent_and_preserves_existing_owner_and_product_data() {
        int users = await _db.AdminUsers.CountAsync(), products = await _db.Products.CountAsync();
        await _db.Database.ExecuteSqlRawAsync("DROP TABLE MerchantStaffMembers; DROP TABLE MerchantStaffRoles;");
        await _db.Database.ExecuteSqlRawAsync(MerchantStaffSchema.Sql("Sqlite"));
        await _db.Database.ExecuteSqlRawAsync(MerchantStaffSchema.Sql("Sqlite"));
        Assert.Equal(users, await _db.AdminUsers.CountAsync()); Assert.Equal(products, await _db.Products.CountAsync());
        Assert.Empty(await _db.MerchantStaffMembers.ToListAsync()); Assert.True((await Access(_ownerId).Read())!.IsOwner);
    }
    [Fact]
    public void PostgreSql_staff_upgrade_generates_additive_SQL_without_connecting_to_a_database() {
        using var db = new ShopContext(new DbContextOptionsBuilder<ShopContext>().UseNpgsql("Host=127.0.0.1;Database=not_opened;Username=test;Password=not_used").Options);
        var script = db.GetService<IMigrator>().GenerateScript("20261115020000_CarrierDispatch", "20261117000000_MerchantStaff", MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("MerchantStaffMembers", script); Assert.Contains("MerchantStaffRoles", script);
        Assert.DoesNotContain("DROP TABLE", script, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<InvalidOperationException>(() => MerchantStaffSchema.Sql("SqlServer", "tenant_bad;DROP"));
    }
}
