namespace SagaOrchestrator.Contract;

public record ReserveInventory
{
    public Guid OrderId { get; init; }
    public List<OrderItemContract> Items { get; init; } = new();
}

public record InventoryReserved { public Guid OrderId { get; init; } }
public record InventoryFailed { public Guid OrderId { get; init; } public string Reason { get; init; } = string.Empty; }
public record ProcessPayment { public Guid OrderId { get; init; } public decimal Amount { get; init; } }
public record PaymentProcessed { public Guid OrderId { get; init; } }
public record PaymentFailed { public Guid OrderId { get; init; } public string Reason { get; init; } = string.Empty; }
public record ReleaseInventory { public Guid OrderId { get; init; } }
