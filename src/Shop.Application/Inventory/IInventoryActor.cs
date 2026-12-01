namespace Shop.Application.Inventory;

/// <summary>Trusted server identity for inventory audit snapshots.</summary>
public interface IInventoryActor
{
    string Id { get; }
    string Name { get; }
    string Role { get; }
}
