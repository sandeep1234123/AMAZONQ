using Shared.Common.Models;

namespace OrderService.Models;

/// <summary>
/// Order entity - represents a customer order in the system
/// This is the aggregate root for the Order bounded context
/// </summary>
public class Order : BaseEntity
{
    public Guid CustomerId { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal TotalAmount { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    
    // Navigation properties
    public List<OrderItem> Items { get; set; } = new();
    public List<OrderStatusHistory> StatusHistory { get; set; } = new();
}

/// <summary>
/// Order item - represents individual products in an order
/// </summary>
public class OrderItem : BaseEntity
{
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice => Quantity * UnitPrice;
    
    // Navigation property
    public Order Order { get; set; } = null!;
}

/// <summary>
/// Order status history - tracks all status changes for audit purposes
/// </summary>
public class OrderStatusHistory : BaseEntity
{
    public Guid OrderId { get; set; }
    public OrderStatus FromStatus { get; set; }
    public OrderStatus ToStatus { get; set; }
    public string? Reason { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation property
    public Order Order { get; set; } = null!;
}

/// <summary>
/// Order status enumeration
/// Maps to SAGA states but provides business-friendly names
/// </summary>
public enum OrderStatus
{
    Pending = 0,           // Order created, waiting for processing
    Processing = 1,        // SAGA started, inventory reservation in progress
    InventoryReserved = 2, // Inventory reserved, payment processing
    PaymentProcessed = 3,  // Payment completed, order fulfillment
    Completed = 4,         // Order fully completed
    Cancelled = 5,         // Order cancelled (due to failure or manual cancellation)
    Failed = 6             // Order failed (technical failure)
}