namespace Shared.Contracts.Payment;

/// <summary>
/// Command to process payment for an order
/// Part of the SAGA orchestration - Step 2 after inventory reservation
/// </summary>
public record ProcessPayment
{
    public Guid OrderId { get; init; }
    public Guid CustomerId { get; init; }
    public string CustomerEmail { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public PaymentMethod PaymentMethod { get; init; }
    public string PaymentToken { get; init; } = string.Empty; // Tokenized payment info
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Event published when payment is successfully processed
/// Triggers SAGA completion
/// </summary>
public record PaymentProcessed
{
    public Guid OrderId { get; init; }
    public Guid PaymentId { get; init; }
    public decimal Amount { get; init; }
    public string TransactionId { get; init; } = string.Empty;
    public PaymentMethod PaymentMethod { get; init; }
    public DateTime ProcessedAt { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Event published when payment processing fails
/// Triggers SAGA compensation (Inventory Release + Order Cancellation)
/// </summary>
public record PaymentFailed
{
    public Guid OrderId { get; init; }
    public decimal Amount { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string ErrorCode { get; init; } = string.Empty;
    public PaymentMethod PaymentMethod { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Compensation command to refund a processed payment
/// Used when order needs to be cancelled after payment
/// </summary>
public record RefundPayment
{
    public Guid OrderId { get; init; }
    public Guid PaymentId { get; init; }
    public decimal Amount { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string TransactionId { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Event published when payment refund is completed
/// </summary>
public record PaymentRefunded
{
    public Guid OrderId { get; init; }
    public Guid PaymentId { get; init; }
    public Guid RefundId { get; init; }
    public decimal RefundAmount { get; init; }
    public string RefundTransactionId { get; init; } = string.Empty;
    public DateTime RefundedAt { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Event published when payment refund fails
/// </summary>
public record PaymentRefundFailed
{
    public Guid OrderId { get; init; }
    public Guid PaymentId { get; init; }
    public decimal Amount { get; init; }
    public string Reason { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Supported payment methods
/// </summary>
public enum PaymentMethod
{
    CreditCard,
    DebitCard,
    PayPal,
    BankTransfer,
    DigitalWallet
}