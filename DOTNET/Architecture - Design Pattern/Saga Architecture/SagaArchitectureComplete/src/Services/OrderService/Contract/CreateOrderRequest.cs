namespace OrderService.Services;

/// <summary>
/// API request used by UI / Controller
/// </summary>
public class CreateOrderRequest
{
    public Guid CustomerId { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;

    public List<CreateOrderItemRequest> Items { get; set; } = new();
}

public class CreateOrderItemRequest
{
    public Guid ProductId { get; set; }

    // 🔥 REQUIRED — you were using this already
    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    // 🔥 REQUIRED — you were using this already
    public decimal UnitPrice { get; set; }
}
