using MassTransit;
using SagaOrchestrator.Contract;
using SagaOrchestrator.Entity;

public class OrderSagaStateMachine : MassTransitStateMachine<OrderSagaState>
{
    public OrderSagaStateMachine()
    {
        InstanceState(x => x.CurrentState);

        Event(() => OrderSubmitted, x => x.CorrelateById(m => m.Message.OrderId));
        Event(() => InventoryReserved, x => x.CorrelateById(m => m.Message.OrderId));
        Event(() => InventoryFailed, x => x.CorrelateById(m => m.Message.OrderId));
        Event(() => PaymentProcessed, x => x.CorrelateById(m => m.Message.OrderId));
        Event(() => PaymentFailed, x => x.CorrelateById(m => m.Message.OrderId));

        Initially(
            When(OrderSubmitted)
                .Then(context =>
                {
                    context.Saga.CustomerId = context.Message.CustomerId;
                    context.Saga.TotalAmount = context.Message.TotalAmount;
                    context.Saga.CreatedAt = DateTime.UtcNow;
                    context.Saga.UpdatedAt = DateTime.UtcNow;

                    Log.Information("[{SagaId}] OrderSubmitted - Order started for Customer {CustomerId}",
                        context.Saga.CorrelationId, context.Message.CustomerId);
                })
                .Publish(context => new ReserveInventory
                {
                    OrderId = context.Message.OrderId,
                    Items = context.Message.Items
                })
                .TransitionTo(InventoryReservation)
        );

        During(InventoryReservation,
            When(InventoryReserved)
                .Then(context =>
                {
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                    Log.Information("[{SagaId}] InventoryReserved - Inventory reserved", context.Saga.CorrelationId);
                })
                .Publish(context => new ProcessPayment
                {
                    OrderId = context.Message.OrderId,
                    Amount = context.Saga.TotalAmount
                })
                .TransitionTo(PaymentProcessing),

            When(InventoryFailed)
                .Then(context =>
                {
                    context.Saga.FailureReason = context.Message.Reason;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                    Log.Warning("[{SagaId}] InventoryFailed - {Reason}", context.Saga.CorrelationId, context.Message.Reason);
                })
                .TransitionTo(Cancelled)
        );

        During(PaymentProcessing,
            When(PaymentProcessed)
                .Then(context =>
                {
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                    Log.Information("[{SagaId}] PaymentProcessed - Payment completed", context.Saga.CorrelationId);
                })
                .Finalize(),

            When(PaymentFailed)
                .Then(context =>
                {
                    context.Saga.FailureReason = context.Message.Reason;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                    Log.Warning("[{SagaId}] PaymentFailed - {Reason}", context.Saga.CorrelationId, context.Message.Reason);
                })
                .Publish(context => new ReleaseInventory { OrderId = context.Message.OrderId })
                .TransitionTo(Cancelled)
        );

        SetCompletedWhenFinalized();
    }

    public State InventoryReservation { get; private set; } = null!;
    public State PaymentProcessing { get; private set; } = null!;
    public State Cancelled { get; private set; } = null!;

    public Event<OrderSubmitted> OrderSubmitted { get; private set; } = null!;
    public Event<InventoryReserved> InventoryReserved { get; private set; } = null!;
    public Event<InventoryFailed> InventoryFailed { get; private set; } = null!;
    public Event<PaymentProcessed> PaymentProcessed { get; private set; } = null!;
    public Event<PaymentFailed> PaymentFailed { get; private set; } = null!;
}
