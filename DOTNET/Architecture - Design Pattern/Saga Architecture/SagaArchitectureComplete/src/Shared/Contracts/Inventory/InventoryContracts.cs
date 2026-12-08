namespace Shared.Contracts.Inventory;

/// <summary>
/// Command to reserve inventory for an order
/// Part of the SAGA orchestration - Step 1 after order submission
/// </summary>
public record ReserveInventory
{
    public Guid OrderId { get; init; }
    public Guid CustomerId { get; init; }
    public List<InventoryItem> Items { get; init; } = new();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Event published when inventory is successfully reserved
/// Triggers the next step in SAGA (Payment Processing)
/// </summary>
public record InventoryReserved
{
    public Guid OrderId { get; init; }
    public List<ReservedItem> ReservedItems { get; init; } = new();
    public DateTime ReservedAt { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Event published when inventory reservation fails
/// Triggers SAGA compensation (Order Cancellation)
/// </summary>
public record InventoryReservationFailed
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
    public List<string> UnavailableItems { get; init; } = new();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Compensation command to release reserved inventory
/// Used when payment fails or order is cancelled
/// </summary>
public record ReleaseInventory
{
    public Guid OrderId { get; init; }
    public List<Guid> ReservationIds { get; init; } = new();
    public string Reason { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Event published when inventory is released (compensation completed)
/// </summary>
public record InventoryReleased
{
    public Guid OrderId { get; init; }
    public List<Guid> ReleasedReservationIds { get; init; } = new();
    public DateTime ReleasedAt { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Represents an inventory item to be reserved
/// </summary>
public record InventoryItem
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
}

/// <summary>
/// Represents a successfully reserved inventory item
/// </summary>
public record ReservedItem
{
    public Guid ReservationId { get; init; }
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int ReservedQuantity { get; init; }
    public DateTime ReservedAt { get; init; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; init; } = DateTime.UtcNow.AddMinutes(30); // 30-minute reservation timeout
}