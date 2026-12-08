

using MassTransit;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Models;
using Shared.Common.Models;
using Shared.Common.Results;
using Shared.Contracts.Orders;

using OrderModel = OrderService.Models.Order;
using OrderItemModel = OrderService.Models.OrderItem;
using OrderStatusHistoryModel = OrderService.Models.OrderStatusHistory;
using OrderStatusModel = OrderService.Models.OrderStatus;

namespace OrderService.Services;

/// <summary>
/// Order Service - Manages order lifecycle and initiates SAGA
/// 
/// Key Responsibilities:
/// 1. Create and validate orders
/// 2. Initiate SAGA by publishing OrderSubmitted event
/// 3. Handle SAGA completion/cancellation events
/// 4. Provide order status tracking
/// 
/// SAGA Integration:
/// - Publishes OrderSubmitted to start the distributed transaction
/// - Listens for OrderCompleted/OrderCancelled events to update local state
/// - Maintains order status synchronized with SAGA state
/// </summary>
/// 
#region Interface
public interface IOrderService
{
    Task<Result<Guid>> CreateOrderAsync(CreateOrderRequest request);
    Task<Result<OrderDto>> GetOrderAsync(Guid orderId);
    Task<Result<PagedResponse<OrderDto>>> GetOrdersAsync(Guid customerId, PagedRequest request);
    Task<Result> UpdateOrderStatusAsync(Guid orderId, OrderStatusModel status, string? reason = null);
}
#endregion

public class OrderService : IOrderService
{
    private readonly OrderDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        OrderDbContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<OrderService> logger)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    #region Create Order (Saga Start)
    public async Task<Result<Guid>> CreateOrderAsync(CreateOrderRequest request)
    {
        if (!request.Items.Any())
            return Result.Failure<Guid>("Order must contain at least one item");

        if (request.Items.Any(i => i.Quantity <= 0))
            return Result.Failure<Guid>("Item quantity must be greater than zero");

        var order = new OrderModel
        {
            Id = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            CustomerEmail = request.CustomerEmail,
            Status = OrderStatusModel.Processing,
            TotalAmount = request.Items.Sum(i => i.Quantity * i.UnitPrice),
            CreatedAt = DateTime.UtcNow,

            Items = request.Items.Select(i => new OrderItemModel
            {
                Id = Guid.NewGuid(),
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };

        // Initial status history
        order.StatusHistory.Add(new OrderStatusHistoryModel
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            FromStatus = OrderStatusModel.Pending,
            ToStatus = OrderStatusModel.Processing,
            Reason = "Order created and Saga started",
            ChangedAt = DateTime.UtcNow
        });

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Order {OrderId} created", order.Id);

        // 🔥 Publish Saga Start Event
        await _publishEndpoint.Publish(new OrderSubmitted
        {
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            CustomerEmail = order.CustomerEmail,
            TotalAmount = order.TotalAmount,
            Items = order.Items.Select(i => new Shared.Contracts.Orders.OrderItem
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        });

        return Result.Success(order.Id);
    }
    #endregion

    #region Get Single Order
    public async Task<Result<OrderDto>> GetOrderAsync(Guid orderId)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null)
            return Result.Failure<OrderDto>("Order not found");

        // ✔ Order history sorting MUST be done in memory
        order.StatusHistory = order.StatusHistory
            .OrderByDescending(h => h.ChangedAt)
            .ToList();

        return Result.Success(MapToDto(order));
    }
    #endregion

    #region Get Orders (Paged)
    public async Task<Result<PagedResponse<OrderDto>>> GetOrdersAsync(Guid customerId, PagedRequest request)
    {
        var query = _context.Orders
            .Include(o => o.Items)
            .Where(o => o.CustomerId == customerId)
            .AsNoTracking();

        query = request.SortBy.ToLower() switch
        {
            "status" => request.SortDescending ? query.OrderByDescending(o => o.Status) : query.OrderBy(o => o.Status),
            "totalamount" => request.SortDescending ? query.OrderByDescending(o => o.TotalAmount) : query.OrderBy(o => o.TotalAmount),
            _ => request.SortDescending ? query.OrderByDescending(o => o.CreatedAt) : query.OrderBy(o => o.CreatedAt)
        };

        var totalCount = await query.CountAsync();

        var orders = await query
            .Skip(request.Skip)
            .Take(request.PageSize)
            .ToListAsync();

        return Result.Success(new PagedResponse<OrderDto>
        {
            Items = orders.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        });
    }
    #endregion

    #region Update Order Status (Saga Callbacks)
    public async Task<Result> UpdateOrderStatusAsync(Guid orderId, OrderStatusModel status, string? reason = null)
    {
        var order = await _context.Orders
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null)
            return Result.Failure("Order not found");

        var previousStatus = order.Status;
        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;

        if (status == OrderStatusModel.Completed)
            order.CompletedAt = DateTime.UtcNow;

        if (status is OrderStatusModel.Cancelled or OrderStatusModel.Failed)
        {
            order.CancelledAt = DateTime.UtcNow;
            order.CancellationReason = reason;
        }

        order.StatusHistory.Add(new OrderStatusHistoryModel
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            FromStatus = previousStatus,
            ToStatus = status,
            Reason = reason,
            ChangedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        return Result.Success();
    }
    #endregion

    #region Mapping
    private static OrderDto MapToDto(OrderModel order)
    {
        return new OrderDto
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            CustomerEmail = order.CustomerEmail,
            Status = order.Status.ToString(),
            TotalAmount = order.TotalAmount,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,
            CompletedAt = order.CompletedAt,
            CancelledAt = order.CancelledAt,
            CancellationReason = order.CancellationReason,

            Items = order.Items.Select(i => new OrderItemDto
            {
                Id = i.Id,
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                TotalPrice = i.Quantity * i.UnitPrice
            }).ToList(),

            StatusHistory = order.StatusHistory.Select(h => new OrderStatusHistoryDto
            {
                FromStatus = h.FromStatus.ToString(),
                ToStatus = h.ToStatus.ToString(),
                Reason = h.Reason,
                ChangedAt = h.ChangedAt
            }).ToList()
        };
    }
    #endregion
}
