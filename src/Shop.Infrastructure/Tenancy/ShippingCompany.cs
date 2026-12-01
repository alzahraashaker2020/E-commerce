namespace Shop.Api.Tenancy;

public sealed class ShippingCompany
{
    public string Id { get; set; }=Guid.NewGuid().ToString("N");
    public string Name { get; set; }="";
    public string Username { get; set; }="";
    public string PasswordHash { get; set; }="";
    public string Phone { get; set; }="";
    public string Email { get; set; }="";
    public string Coverage { get; set; }="";
    public bool IsActive { get; set; }=true;
    public int Version { get; set; }=1;
    public string SecurityStamp { get; set; }=Guid.NewGuid().ToString("N");
}
