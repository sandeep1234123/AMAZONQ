using MassTransit;
using SagaDemo.Messages;
using SagaDemo.Saga;
using SagaDemo.Consumers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add MassTransit with SAGA
builder.Services.AddMassTransit(x =>
{
    x.AddSagaStateMachine<OrderSagaStateMachine, OrderSagaState>()
        .InMemoryRepository();
    
    x.AddConsumer<InventoryConsumer>();
    x.AddConsumer<PaymentConsumer>();
    x.AddConsumer<ReleaseInventoryConsumer>();
    
    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host("localhost", "/", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });
        cfg.ConfigureEndpoints(context);
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

// Test endpoint to create orders
app.MapPost("/api/orders", async (IPublishEndpoint publisher, CreateOrderRequest request) =>
{
    var orderId = Guid.NewGuid();
    
    await publisher.Publish(new OrderSubmitted
    {
        OrderId = orderId,
        CustomerId = request.CustomerId,
        CustomerEmail = request.CustomerEmail,
        TotalAmount = request.TotalAmount,
        Items = request.Items
    });
    
    return Results.Ok(new { OrderId = orderId, Message = "Order submitted, SAGA started!" });
});

Console.WriteLine("🚀 SAGA Demo running at https://localhost:5000");
Console.WriteLine("📊 Swagger UI: https://localhost:5000/swagger");
Console.WriteLine("🧪 Test endpoint: POST https://localhost:5000/api/orders");

app.Run("https://localhost:5000");

namespace SagaDemo.Messages
{
    public record OrderSubmitted
    {
        public Guid OrderId { get; init; }
        public Guid CustomerId { get; init; }
        public string CustomerEmail { get; init; } = string.Empty;
        public decimal TotalAmount { get; init; }
        public List<OrderItem> Items { get; init; } = new();
    }

    public record ReserveInventory
    {
        public Guid OrderId { get; init; }
        public List<OrderItem> Items { get; init; } = new();
    }

    public record InventoryReserved
    {
        public Guid OrderId { get; init; }
    }

    public record ProcessPayment
    {
        public Guid OrderId { get; init; }
        public decimal Amount { get; init; }
    }

    public record PaymentProcessed
    {
        public Guid OrderId { get; init; }
    }

    public record PaymentFailed
    {
        public Guid OrderId { get; init; }
        public string Reason { get; init; } = string.Empty;
    }

    public record ReleaseInventory
    {
        public Guid OrderId { get; init; }
    }

    public record InventoryReleased
    {
        public Guid OrderId { get; init; }
    }

    public record OrderCompleted
    {
        public Guid OrderId { get; init; }
    }

    public record OrderCancelled
    {
        public Guid OrderId { get; init; }
    }

    public record OrderItem
    {
        public Guid ProductId { get; init; }
        public string ProductName { get; init; } = string.Empty;
        public int Quantity { get; init; }
        public decimal UnitPrice { get; init; }
    }

    public record CreateOrderRequest
    {
        public Guid CustomerId { get; init; }
        public string CustomerEmail { get; init; } = string.Empty;
        public decimal TotalAmount { get; init; }
        public List<OrderItem> Items { get; init; } = new();
    }
}

namespace SagaDemo.Saga
{
    // SAGA State Machine
    public class OrderSagaStateMachine : MassTransitStateMachine<OrderSagaState>
    {
        public OrderSagaStateMachine()
        {
            InstanceState(x => x.CurrentState);
            
            Event(() => OrderSubmitted, x => x.CorrelateById(m => m.Message.OrderId));
            Event(() => InventoryReserved, x => x.CorrelateById(m => m.Message.OrderId));
            Event(() => PaymentProcessed, x => x.CorrelateById(m => m.Message.OrderId));
            Event(() => PaymentFailed, x => x.CorrelateById(m => m.Message.OrderId));
            Event(() => InventoryReleased, x => x.CorrelateById(m => m.Message.OrderId));
            
            Initially(
                When(OrderSubmitted)
                    .Then(context =>
                    {
                        context.Saga.CustomerId = context.Message.CustomerId;
                        context.Saga.TotalAmount = context.Message.TotalAmount;
                        Console.WriteLine($"🎯 SAGA Started for Order: {context.Message.OrderId}");
                    })
                    .Send(context => new ReserveInventory
                    {
                        OrderId = context.Message.OrderId,
                        Items = context.Message.Items
                    })
                    .TransitionTo(InventoryReservation)
            );
            
            During(InventoryReservation,
                When(InventoryReserved)
                    .Then(context => Console.WriteLine($"✅ Inventory Reserved for Order: {context.Message.OrderId}"))
                    .Send(context => new ProcessPayment
                    {
                        OrderId = context.Message.OrderId,
                        Amount = context.Saga.TotalAmount
                    })
                    .TransitionTo(PaymentProcessing)
            );
            
            During(PaymentProcessing,
                When(PaymentProcessed)
                    .Then(context => Console.WriteLine($"💳 Payment Processed for Order: {context.Message.OrderId}"))
                    .Publish(context => new OrderCompleted { OrderId = context.Message.OrderId })
                    .Finalize(),
                    
                When(PaymentFailed)
                    .Then(context => Console.WriteLine($"❌ Payment Failed for Order: {context.Message.OrderId}"))
                    .Send(context => new ReleaseInventory { OrderId = context.Message.OrderId })
                    .TransitionTo(Compensating)
            );
            
            During(Compensating,
                When(InventoryReleased)
                    .Then(context => Console.WriteLine($"🔄 Compensation Complete for Order: {context.Message.OrderId}"))
                    .Publish(context => new OrderCancelled { OrderId = context.Message.OrderId })
                    .Finalize()
            );
            
            SetCompletedWhenFinalized();
        }
        
        public State InventoryReservation { get; private set; } = null!;
        public State PaymentProcessing { get; private set; } = null!;
        public State Compensating { get; private set; } = null!;
        
        public Event<OrderSubmitted> OrderSubmitted { get; private set; } = null!;
        public Event<InventoryReserved> InventoryReserved { get; private set; } = null!;
        public Event<PaymentProcessed> PaymentProcessed { get; private set; } = null!;
        public Event<PaymentFailed> PaymentFailed { get; private set; } = null!;
        public Event<InventoryReleased> InventoryReleased { get; private set; } = null!;
    }

    // SAGA State
    public class OrderSagaState : SagaStateMachineInstance
    {
        public Guid CorrelationId { get; set; }
        public string CurrentState { get; set; } = string.Empty;
        public Guid CustomerId { get; set; }
        public decimal TotalAmount { get; set; }
    }
}

namespace SagaDemo.Consumers
{
    // Consumers (simulate other services)
    public class InventoryConsumer : IConsumer<ReserveInventory>
    {
        public async Task Consume(ConsumeContext<ReserveInventory> context)
        {
            Console.WriteLine($"📦 Reserving inventory for Order: {context.Message.OrderId}");
            
            await Task.Delay(1000); // Simulate processing
            
            // 90% success rate
            if (new Random().NextDouble() > 0.1)
            {
                await context.Publish(new InventoryReserved { OrderId = context.Message.OrderId });
            }
            else
            {
                Console.WriteLine($"❌ Inventory reservation failed for Order: {context.Message.OrderId}");
            }
        }
    }

    public class PaymentConsumer : IConsumer<ProcessPayment>
    {
        public async Task Consume(ConsumeContext<ProcessPayment> context)
        {
            Console.WriteLine($"💳 Processing payment for Order: {context.Message.OrderId}, Amount: ${context.Message.Amount}");
            
            await Task.Delay(2000); // Simulate payment processing
            
            // 80% success rate
            if (new Random().NextDouble() > 0.2)
            {
                await context.Publish(new PaymentProcessed { OrderId = context.Message.OrderId });
            }
            else
            {
                await context.Publish(new PaymentFailed 
                { 
                    OrderId = context.Message.OrderId, 
                    Reason = "Payment declined" 
                });
            }
        }
    }

    public class ReleaseInventoryConsumer : IConsumer<ReleaseInventory>
    {
        public async Task Consume(ConsumeContext<ReleaseInventory> context)
        {
            Console.WriteLine($"🔄 Releasing inventory for Order: {context.Message.OrderId}");
            
            await Task.Delay(500);
            
            await context.Publish(new InventoryReleased { OrderId = context.Message.OrderId });
        }
    }
}