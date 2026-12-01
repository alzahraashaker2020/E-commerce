using Microsoft.EntityFrameworkCore;
namespace Shop.Api.Tenancy;

public static class CarrierRegistrySchema
{
    public static void Apply(PlatformContext db)
    {
        if(db.Database.IsSqlServer())db.Database.ExecuteSqlRaw("""
            IF OBJECT_ID(N'dbo.ShippingCompanies',N'U') IS NULL BEGIN
              CREATE TABLE dbo.ShippingCompanies(Id nvarchar(32) PRIMARY KEY,Name nvarchar(160) NOT NULL,Username nvarchar(100) NOT NULL,
                PasswordHash nvarchar(1000) NOT NULL,Phone nvarchar(80) NOT NULL,Email nvarchar(200) NOT NULL,Coverage nvarchar(500) NOT NULL,
                IsActive bit NOT NULL,Version int NOT NULL,SecurityStamp nvarchar(32) NOT NULL);
              CREATE UNIQUE INDEX IX_ShippingCompanies_Username ON dbo.ShippingCompanies(Username);
            END;
            """);
        else db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS ShippingCompanies(Id TEXT PRIMARY KEY,Name TEXT NOT NULL,Username TEXT NOT NULL,PasswordHash TEXT NOT NULL,
              Phone TEXT NOT NULL,Email TEXT NOT NULL,Coverage TEXT NOT NULL,IsActive INTEGER NOT NULL,Version INTEGER NOT NULL,SecurityStamp TEXT NOT NULL);
            CREATE UNIQUE INDEX IF NOT EXISTS IX_ShippingCompanies_Username ON ShippingCompanies(Username);
            """);
    }
}
