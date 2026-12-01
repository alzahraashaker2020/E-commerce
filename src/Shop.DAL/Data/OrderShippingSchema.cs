namespace Shop.DAL.Data;

/// <summary>Additive per-store schema, reused by the existing provider-specific upgrade paths.</summary>
public static class OrderShippingSchema
{
    public const string Sqlite = """
        CREATE TABLE IF NOT EXISTS "OrderShipments" ("OrderId" INTEGER PRIMARY KEY REFERENCES "Orders"("Id") ON DELETE CASCADE,
          "CarrierName" TEXT NOT NULL, "TrackingNumber" TEXT NOT NULL, "ShippingCost" TEXT NOT NULL, "Version" INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS "OrderShippingEvents" ("Id" TEXT PRIMARY KEY, "OrderId" INTEGER NOT NULL REFERENCES "Orders"("Id") ON DELETE CASCADE,
          "RequestKey" TEXT NOT NULL, "RequestHash" TEXT NOT NULL, "Kind" TEXT NOT NULL, "Amount" TEXT NOT NULL, "Fees" TEXT NOT NULL,
          "Reference" TEXT NOT NULL, "Notes" TEXT NOT NULL, "ReversesEventId" TEXT NOT NULL, "CarrierName" TEXT NOT NULL,
          "TrackingNumber" TEXT NOT NULL, "ShippingCost" TEXT NOT NULL, "Actor" TEXT NOT NULL, "CreatedAtUtc" TEXT NOT NULL);
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_OrderShippingEvents_OrderId_RequestKey" ON "OrderShippingEvents" ("OrderId","RequestKey");
        CREATE INDEX IF NOT EXISTS "IX_OrderShippingEvents_OrderId_CreatedAtUtc" ON "OrderShippingEvents" ("OrderId","CreatedAtUtc");
        """;
    public const string Postgres = """
        CREATE TABLE "OrderShipments" ("OrderId" integer PRIMARY KEY REFERENCES "Orders"("Id") ON DELETE CASCADE,
          "CarrierName" varchar(160) NOT NULL, "TrackingNumber" varchar(160) NOT NULL, "ShippingCost" numeric(18,2) NOT NULL, "Version" integer NOT NULL);
        CREATE TABLE "OrderShippingEvents" ("Id" varchar(32) PRIMARY KEY, "OrderId" integer NOT NULL REFERENCES "Orders"("Id") ON DELETE CASCADE,
          "RequestKey" varchar(36) NOT NULL, "RequestHash" varchar(64) NOT NULL, "Kind" varchar(40) NOT NULL, "Amount" numeric(18,2) NOT NULL, "Fees" numeric(18,2) NOT NULL,
          "Reference" varchar(200) NOT NULL, "Notes" varchar(1000) NOT NULL, "ReversesEventId" varchar(32) NOT NULL, "CarrierName" varchar(160) NOT NULL,
          "TrackingNumber" varchar(160) NOT NULL, "ShippingCost" numeric(18,2) NOT NULL, "Actor" varchar(200) NOT NULL, "CreatedAtUtc" timestamp with time zone NOT NULL);
        CREATE UNIQUE INDEX "IX_OrderShippingEvents_OrderId_RequestKey" ON "OrderShippingEvents" ("OrderId","RequestKey");
        CREATE INDEX "IX_OrderShippingEvents_OrderId_CreatedAtUtc" ON "OrderShippingEvents" ("OrderId","CreatedAtUtc");
        """;
    public static string SqlServer(string schema)
    {
        if(schema!="dbo")SqlServerTenantScope.Validate(schema);
        string q=SqlServerTenantScope.Q(schema);
        return $"""
          IF OBJECT_ID(N'{schema}.OrderShipments',N'U') IS NULL
            CREATE TABLE {q}.[OrderShipments] ([OrderId] int PRIMARY KEY REFERENCES {q}.[Orders]([Id]) ON DELETE CASCADE,
              [CarrierName] nvarchar(160) NOT NULL,[TrackingNumber] nvarchar(160) NOT NULL,[ShippingCost] decimal(18,2) NOT NULL,[Version] int NOT NULL);
          IF OBJECT_ID(N'{schema}.OrderShippingEvents',N'U') IS NULL BEGIN
            CREATE TABLE {q}.[OrderShippingEvents] ([Id] nvarchar(32) PRIMARY KEY,[OrderId] int NOT NULL REFERENCES {q}.[Orders]([Id]) ON DELETE CASCADE,
              [RequestKey] nvarchar(36) NOT NULL,[RequestHash] nvarchar(64) NOT NULL,[Kind] nvarchar(40) NOT NULL,[Amount] decimal(18,2) NOT NULL,[Fees] decimal(18,2) NOT NULL,
              [Reference] nvarchar(200) NOT NULL,[Notes] nvarchar(1000) NOT NULL,[ReversesEventId] nvarchar(32) NOT NULL,[CarrierName] nvarchar(160) NOT NULL,
              [TrackingNumber] nvarchar(160) NOT NULL,[ShippingCost] decimal(18,2) NOT NULL,[Actor] nvarchar(200) NOT NULL,[CreatedAtUtc] datetime2 NOT NULL);
            CREATE UNIQUE INDEX [IX_OrderShippingEvents_OrderId_RequestKey] ON {q}.[OrderShippingEvents] ([OrderId],[RequestKey]);
            CREATE INDEX [IX_OrderShippingEvents_OrderId_CreatedAtUtc] ON {q}.[OrderShippingEvents] ([OrderId],[CreatedAtUtc]);
          END;
          """;
    }
}
