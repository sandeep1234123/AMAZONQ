using MassTransit;

namespace Shared.Contracts.Saga;

/// <summary>
/// Represents the state of an Order SAGA instance
/// This is persisted in the database and tracks the progress of distributed transactions
/// 
/// SAGA States Flow:
/// Submitted -> InventoryReserved -> PaymentProcessed -> Completed
/// 
/// Failure Flow:
/// Any State -> InventoryFailed/PaymentFailed -> Compensating -> Cancelled
/// </summary>
public class OrderSagaState : SagaStateMachineInstance
{
    /// <summary>
    /// Correlation ID - Links all messages in this SAGA instance
    /// This is the OrderId in our case
    /// </summary>
    public Guid CorrelationId { get; set; }

    /// <summary>
    /// Current state of the SAGA
    /// </summary>
    public string CurrentState { get; set; } = string.Empty;

    /// <summary>
    /// Customer information
    /// </summary>
    public Guid CustomerId { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;

    /// <summary>
    /// Order details
    /// </summary>
    public decimal TotalAmount { get; set; }
    public string OrderItemsJson { get; set; } = string.Empty; // Serialized order items

    /// <summary>
    /// Inventory reservation details
    /// </summary>
    public string ReservedItemsJson { get; set; } = string.Empty; // Serialized reserved items
    public DateTime? InventoryReservedAt { get; set; }

    /// <summary>
    /// Payment details
    /// </summary>
    public Guid? PaymentId { get; set; }
    public string? TransactionId { get; set; }
    public DateTime? PaymentProcessedAt { get; set; }

    /// <summary>
    /// Failure tracking
    /// </summary>
    public string? FailureReason { get; set; }
    public int RetryCount { get; set; }
    public DateTime? LastRetryAt { get; set; }

    /// <summary>
    /// Timestamps
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Timeout tracking for long-running operations
    /// </summary>
    public Guid? TimeoutTokenId { get; set; }
}

/// <summary>
/// SAGA States - These represent the possible states of our order processing workflow
/// </summary>
public static class OrderSagaStates
{
    public const string Submitted = nameof(Submitted);
    public const string InventoryReserved = nameof(InventoryReserved);
    public const string PaymentProcessed = nameof(PaymentProcessed);
    public const string Completed = nameof(Completed);
    
    // Failure states
    public const string InventoryFailed = nameof(InventoryFailed);
    public const string PaymentFailed = nameof(PaymentFailed);
    public const string Compensating = nameof(Compensating);
    public const string Cancelled = nameof(Cancelled);
}

/// <summary>
/// Timeout event for handling stuck SAGA instances
/// </summary>
public record SagaTimeout
{
    public Guid OrderId { get; init; }
    public string CurrentState { get; init; } = string.Empty;
    public DateTime TimeoutAt { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Event for SAGA state changes - useful for monitoring and debugging
/// </summary>
public record SagaStateChanged
{
    public Guid OrderId { get; init; }
    public string PreviousState { get; init; } = string.Empty;
    public string NewState { get; init; } = string.Empty;
    public DateTime ChangedAt { get; init; } = DateTime.UtcNow;
    public string? Reason { get; init; }
}