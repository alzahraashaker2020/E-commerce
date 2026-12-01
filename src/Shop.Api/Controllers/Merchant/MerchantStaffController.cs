using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Security;
using Shop.BLL.Response_VM;
using Shop.BLL.Security;
using Shop.DAL.Data;
using Shop.DAL.Models;
namespace Shop.Api.Controllers.Merchant;

[ApiController, Authorize(Roles = "Merchant"), Route("api/merchant/staff")]
public sealed class MerchantStaffController : ControllerBase
{
    private readonly ShopContext _db; private readonly MerchantAccess _access; private readonly IPasswordHasherService _passwords;
    public MerchantStaffController(ShopContext db, MerchantAccess access, IPasswordHasherService passwords) { _db = db; _access = access; _passwords = passwords; }
    private IActionResult Fail(string message, int status = 400) => StatusCode(status, ApiResponse<object>.Fail(message, status));
    private async Task<bool> Owner() => (await _access.Read())?.IsOwner == true;
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        if (!await Owner()) return Fail("Owner access required.", 403);
        Response.Headers.CacheControl = "no-store";
        var roles = await _db.MerchantStaffRoles.AsNoTracking().OrderBy(r => r.Name).ToListAsync();
        var members = await _db.MerchantStaffMembers.AsNoTracking().Include(m => m.AdminUser).OrderBy(m => m.AdminUser.Username).ToListAsync();
        var owners = await _db.AdminUsers.AsNoTracking().Where(a => a.Role!.Name == "Admin" || a.Role.Name == "Merchant").Select(a => new { a.Id, a.Username, a.IsActive }).ToListAsync();
        return Ok(ApiResponse<object>.Ok(new { permissionCatalog = MerchantAccess.Permissions, owners,
            roles = roles.Select(r => new { r.Id, r.Name, r.Version, permissions = JsonSerializer.Deserialize<string[]>(r.PermissionsJson), memberCount = members.Count(m => m.StaffRoleId == r.Id) }),
            members = members.Select(m => new { id = m.AdminUserId, m.AdminUser.Username, m.AdminUser.Email, m.AdminUser.IsActive, roleId = m.StaffRoleId, revision = m.SecurityStamp }) }));
    }
    public sealed class RoleBody
    {
        [Required, MaxLength(100)] public string Name { get; set; } = "";
        [Required, MaxLength(30)] public string[] Permissions { get; set; } = Array.Empty<string>();
        public int Version { get; set; }
    }
    private static bool ValidRole(RoleBody body) => !string.IsNullOrWhiteSpace(body.Name) &&
        !new[] { "owner", "admin", "merchant", "merchantstaff", "مالك", "المالك" }.Contains(body.Name.Trim().ToLowerInvariant()) &&
        body.Permissions.Length > 0 && body.Permissions.All(p => MerchantAccess.Permissions.Contains(p, StringComparer.Ordinal));
    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole(RoleBody body) => await SaveRole(null, body);
    [HttpPut("roles/{id}")]
    public async Task<IActionResult> UpdateRole(string id, RoleBody body) => await SaveRole(id, body);
    private async Task<IActionResult> SaveRole(string? id, RoleBody body)
    {
        if (!await Owner()) return Fail("Owner access required.", 403);
        if (!ValidRole(body)) return Fail("Select a role name and valid permissions.");
        string name = body.Name.Trim();
        if (await _db.MerchantStaffRoles.AnyAsync(r => r.Id != id && r.Name.ToLower() == name.ToLower())) return Fail("Role name already exists.", 409);
        var role = id is null ? new MerchantStaffRole() : await _db.MerchantStaffRoles.SingleOrDefaultAsync(r => r.Id == id);
        if (role is null) return NotFound();
        if (id is not null && role.Version != body.Version) return Fail("Role changed. Reload before saving.", 409);
        role.Name = name; role.PermissionsJson = JsonSerializer.Serialize(MerchantAccess.Normalize(body.Permissions));
        if (id is null) _db.MerchantStaffRoles.Add(role);
        else {
            role.Version++;
            foreach (var member in await _db.MerchantStaffMembers.Where(m => m.StaffRoleId == id).ToListAsync()) member.SecurityStamp = Guid.NewGuid().ToString("N");
        }
        return await Save();
    }
    [HttpDelete("roles/{id}")]
    public async Task<IActionResult> DeleteRole(string id, [FromQuery] int version)
    {
        if (!await Owner()) return Fail("Owner access required.", 403);
        var role = await _db.MerchantStaffRoles.FindAsync(id); if (role is null) return NotFound();
        if (role.Version != version) return Fail("Role changed. Reload before saving.", 409);
        if (await _db.MerchantStaffMembers.AnyAsync(m => m.StaffRoleId == id)) return Fail("Role is assigned to employees. Reassign them first.", 409);
        _db.MerchantStaffRoles.Remove(role); return await Save();
    }
    public sealed class CreateMemberBody
    {
        [Required, RegularExpression(@"^[a-zA-Z0-9_.-]{3,80}$")] public string Username { get; set; } = "";
        [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = "";
        [Required, MinLength(12), MaxLength(128)] public string Password { get; set; } = "";
        [Required, StringLength(32, MinimumLength = 32)] public string RoleId { get; set; } = "";
    }
    [HttpPost("members")]
    public async Task<IActionResult> CreateMember(CreateMemberBody body)
    {
        if (!await Owner()) return Fail("Owner access required.", 403);
        if (!await _db.MerchantStaffRoles.AnyAsync(r => r.Id == body.RoleId)) return Fail("Select a valid staff role.");
        string username = body.Username.Trim().ToLowerInvariant();
        if (await _db.AdminUsers.AnyAsync(a => a.Username.ToLower() == username)) return Fail("Username already exists.", 409);
        var systemRole = await _db.Roles.SingleOrDefaultAsync(r => r.Name == "MerchantStaff");
        if (systemRole is null) { systemRole = new Role { Name = "MerchantStaff" }; _db.Roles.Add(systemRole); }
        var user = new AdminUser { Username = username, Email = body.Email.Trim(), IsActive = true, Role = systemRole, PasswordHash = _passwords.Hash(body.Password) };
        _db.MerchantStaffMembers.Add(new MerchantStaffMember { AdminUser = user, StaffRoleId = body.RoleId });
        return await Save();
    }
    public sealed class UpdateMemberBody
    {
        [Required, StringLength(32, MinimumLength = 32)] public string RoleId { get; set; } = "";
        [Required, StringLength(32, MinimumLength = 32)] public string Revision { get; set; } = "";
        public bool IsActive { get; set; }
        [MaxLength(128)] public string? NewPassword { get; set; }
    }
    [HttpPut("members/{id:int}")]
    public async Task<IActionResult> UpdateMember(int id, UpdateMemberBody body)
    {
        if (!await Owner()) return Fail("Owner access required.", 403);
        // Owners are never membership rows; this API cannot edit or disable one.
        var member = await _db.MerchantStaffMembers.Include(m => m.AdminUser).ThenInclude(a => a.Role).SingleOrDefaultAsync(m => m.AdminUserId == id && m.AdminUser.Role!.Name == "MerchantStaff");
        if (member is null) return NotFound();
        if (member.SecurityStamp != body.Revision) return Fail("Employee changed. Reload before saving.", 409);
        if (!await _db.MerchantStaffRoles.AnyAsync(r => r.Id == body.RoleId)) return Fail("Select a valid staff role.");
        if (!string.IsNullOrEmpty(body.NewPassword) && (body.NewPassword.Length < 12 || string.IsNullOrWhiteSpace(body.NewPassword))) return Fail("Use a password of at least 12 characters.");
        member.StaffRoleId = body.RoleId; member.AdminUser.IsActive = body.IsActive;
        if (!string.IsNullOrEmpty(body.NewPassword)) member.AdminUser.PasswordHash = _passwords.Hash(body.NewPassword);
        member.SecurityStamp = Guid.NewGuid().ToString("N"); return await Save();
    }
    private async Task<IActionResult> Save()
    {
        try { await _db.SaveChangesAsync(); return Ok(ApiResponse<object>.Ok(new { saved = true })); }
        catch (DbUpdateException) { return Fail("The record changed or conflicts with another record. Reload and try again.", 409); }
    }
}
