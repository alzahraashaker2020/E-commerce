namespace Shop.DAL.Models;

public sealed class MerchantStaffRole
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string PermissionsJson { get; set; } = "[]";
    public int Version { get; set; } = 1;
}

public sealed class MerchantStaffMember
{
    public int AdminUserId { get; set; }
    public AdminUser AdminUser { get; set; } = null!;
    public string StaffRoleId { get; set; } = "";
    public MerchantStaffRole StaffRole { get; set; } = null!;
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
}
