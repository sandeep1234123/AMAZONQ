# 🏗️ Enterprise SAGA Architecture Implementation

A **complete, production-ready SAGA Architecture** implementation using .NET 8, MassTransit, RabbitMQ, and PostgreSQL. This project demonstrates distributed transaction management in microservices using the **Orchestration pattern**.

## 🎯 What You'll Learn

- **SAGA Pattern Implementation** - Orchestration vs Choreography
- **Distributed Transaction Management** - Maintaining consistency across services
- **Compensation Logic** - Handling failures and rollbacks
- **Event-Driven Architecture** - Asynchronous communication patterns
- **State Machine Design** - Managing complex business workflows
- **Enterprise Monitoring** - Debugging and observability
- **Microservices Best Practices** - Real-world patterns and practices

## 🏛️ System Architecture

```
┌─────────────────┐    ┌──────────────────┐    ┌─────────────────┐
│   React UI      │    │   API Gateway    │    │   Auth Service  │
│   (Port 3000)   │    │   (Port 7000)    │    │   (Port 7005)   │
└─────────────────┘    └──────────────────┘    └─────────────────┘
         │                       │                       │
         └───────────────────────┼───────────────────────┘
                                 │
    ┌────────────────────────────┼────────────────────────────┐
    │                            │                            │
┌─────────────────┐    ┌──────────────────┐    ┌─────────────────┐
│  Order Service  │    │ SAGA Orchestrator│    │Inventory Service│
│   (Port 7001)   │    │   (Port 7003)    │    │   (Port 7002)   │
└─────────────────┘    └──────────────────┘    └─────────────────┘
         │                       │                       │
         └───────────────────────┼───────────────────────┘
                                 │
                    ┌─────────────────┐
                    │ Payment Service │
                    │   (Port 7004)   │
                    └─────────────────┘
                                 │
    ┌────────────────────────────┼────────────────────────────┐
    │                            │                            │
┌─────────────────┐    ┌──────────────────┐    ┌─────────────────┐
│   PostgreSQL    │    │    RabbitMQ      │    │     Logs        │
│   (Port 5432)   │    │   (Port 5672)    │    │   (Files)       │
└─────────────────┘    └──────────────────┘    └─────────────────┘
```

## 🚀 Quick Start

### Prerequisites
- **.NET 8 SDK** - [Download here](https://dotnet.microsoft.com/download/dotnet/8.0)
- **PostgreSQL** - Running on localhost:5432
- **RabbitMQ** - Running on localhost:5672
- **Node.js** - For React frontend (optional)

### 1. Clone and Build
```bash
cd "D:\AMAZONQ1\DOTNET\Architecture - Design Pattern\Saga Architecture\SagaArchitectureComplete"
dotnet build SagaArchitecture.sln
```

### 2. Setup Database
```sql
-- Connect to PostgreSQL as superuser
CREATE DATABASE "SagaDemoDb";
-- Database will be auto-created by services
```

### 3. Start Services (5 Terminals)

**Terminal 1 - SAGA Orchestrator**
```bash
cd src\Services\SagaOrchestrator
dotnet run
# 🌐 https://localhost:7003
```

**Terminal 2 - Order Service**
```bash
cd src\Services\OrderService
dotnet run
# 🌐 https://localhost:7001
```

**Terminal 3 - Inventory Service**
```bash
cd src\Services\InventoryService
dotnet run
# 🌐 https://localhost:7002
```

**Terminal 4 - Payment Service**
```bash
cd src\Services\PaymentService
dotnet run
# 🌐 https://localhost:7004
```

**Terminal 5 - Auth Service**
```bash
cd src\Services\AuthService
dotnet run
# 🌐 https://localhost:7005
```

### 4. Test the System

**Create an Order (Happy Path)**
```bash
curl -X POST https://localhost:7001/api/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerId": "123e4567-e89b-12d3-a456-426614174000",
    "customerEmail": "customer@example.com",
    "items": [
      {
        "productId": "550e8400-e29b-41d4-a716-446655440000",
        "productName": "Laptop",
        "quantity": 1,
        "unitPrice": 999.99
      }
    ]
  }'
```

**Monitor SAGA Progress**
```bash
# Get SAGA health report
curl https://localhost:7003/api/sagamonitoring/health

# Get specific SAGA details
curl https://localhost:7003/api/sagamonitoring/sagas/{orderId}
```

## 📊 Monitoring & Debugging

### 1. Swagger UIs
- **SAGA Orchestrator**: https://localhost:7003
- **Order Service**: https://localhost:7001
- **Inventory Service**: https://localhost:7002
- **Payment Service**: https://localhost:7004
- **Auth Service**: https://localhost:7005

### 2. RabbitMQ Management
- **URL**: http://localhost:15672
- **Credentials**: guest/guest
- **Monitor**: Queues, exchanges, message flow

### 3. Database Monitoring
```sql
-- View all SAGA states
SELECT * FROM "OrderSagaStates" ORDER BY "CreatedAt" DESC;

-- Find long-running SAGAs
SELECT 
    "CorrelationId",
    "CurrentState",
    "CreatedAt",
    EXTRACT(EPOCH FROM (NOW() - "CreatedAt"))/60 as minutes_running
FROM "OrderSagaStates"
WHERE "CompletedAt" IS NULL 
  AND "CancelledAt" IS NULL
ORDER BY "CreatedAt";

-- Failure analysis
SELECT 
    "FailureReason",
    COUNT(*) as count,
    MIN("CancelledAt") as first_failure
FROM "OrderSagaStates"
WHERE "FailureReason" IS NOT NULL
GROUP BY "FailureReason";
```

## 🔄 SAGA Flow Explained

### Happy Path Flow
1. **Customer** creates order via Order Service
2. **Order Service** publishes `OrderSubmitted` event
3. **SAGA Orchestrator** receives event and starts state machine
4. **SAGA** sends `ReserveInventory` command to Inventory Service
5. **Inventory Service** reserves items and publishes `InventoryReserved`
6. **SAGA** sends `ProcessPayment` command to Payment Service
7. **Payment Service** processes payment and publishes `PaymentProcessed`
8. **SAGA** publishes `OrderCompleted` event
9. **Order Service** updates order status to Completed

### Failure & Compensation Flow
1. **Payment fails** - Payment Service publishes `PaymentFailed`
2. **SAGA** transitions to Compensating state
3. **SAGA** sends `ReleaseInventory` command (compensation)
4. **Inventory Service** releases reserved items
5. **SAGA** publishes `OrderCancelled` event
6. **Order Service** updates order status to Cancelled

## 🧪 Testing Scenarios

### 1. Happy Path Test
```bash
# Create successful order
POST /api/orders
{
  "customerId": "guid",
  "customerEmail": "test@example.com", 
  "items": [{"productId": "guid", "productName": "Test", "quantity": 1, "unitPrice": 10.00}]
}
```

### 2. Inventory Failure Test
```bash
# Create order with unavailable product
POST /api/orders
{
  "items": [{"productId": "00000000-0000-0000-0000-000000000000", "quantity": 999}]
}
```

### 3. Payment Failure Test
```bash
# Create order that will fail payment (simulated)
POST /api/orders
{
  "customerEmail": "fail@payment.com",
  "items": [{"productName": "Expensive Item", "unitPrice": 99999.99}]
}
```

### 4. Timeout Test
```bash
# Stop a service during processing to test timeout handling
# Monitor SAGA state transitions
```

## 🔒 Security Features

### JWT Authentication
- **Issuer**: Auth Service
- **Expiry**: 1 hour
- **Refresh**: 7 days
- **Roles**: Admin, User

### API Security
- **HTTPS** enforced
- **CORS** configured
- **Rate limiting** implemented
- **Input validation** with FluentValidation

## 📈 Performance & Scalability

### Database Optimization
- **Indexes** on correlation IDs and states
- **Connection pooling** configured
- **Query optimization** for monitoring

### Message Processing
- **Concurrent consumers** for parallel processing
- **Retry policies** with exponential backoff
- **Circuit breakers** for resilience
- **Dead letter queues** for failed messages

## 🚨 Error Handling

### Retry Policies
- **Exponential Backoff**: 1s → 2s → 4s
- **Max Retries**: 3 attempts
- **Circuit Breaker**: Trips after 15 failures

### Timeout Handling
- **SAGA Timeout**: 30 minutes
- **Message Timeout**: 5 minutes
- **Database Timeout**: 30 seconds

### Compensation Scenarios
1. **Payment Declined** → Release Inventory → Cancel Order
2. **Inventory Unavailable** → Cancel Order
3. **Service Timeout** → Automatic Compensation
4. **Manual Cancellation** → Admin Compensation

## 📚 Key Learning Points

### 1. SAGA Pattern Benefits
- ✅ **Data Consistency** without distributed transactions
- ✅ **Fault Tolerance** with compensation logic
- ✅ **Scalability** through async processing
- ✅ **Observability** with state tracking

### 2. Orchestration vs Choreography
- **Orchestration** (This Implementation): Central coordinator
- **Choreography**: Decentralized event-driven

### 3. State Machine Design
- **States**: Clear business states
- **Events**: Trigger state transitions
- **Actions**: Business logic execution
- **Compensation**: Rollback logic

### 4. Enterprise Patterns
- **Event Sourcing** concepts
- **CQRS** separation
- **Domain-Driven Design**
- **Microservices Architecture**

## 🔧 Configuration

### Database Connection
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=SagaDemoDb;Username=postgres;Password=root"
  }
}
```

### RabbitMQ Configuration
```json
{
  "Messaging": {
    "Host": "localhost",
    "Port": 5672,
    "Username": "guest",
    "Password": "guest",
    "RetryLimit": 3
  }
}
```

## 🐛 Troubleshooting

### Common Issues

**Services won't start**
- Check if ports are available
- Verify PostgreSQL and RabbitMQ are running
- Check connection strings

**SAGA stuck in processing**
- Check RabbitMQ queues for unprocessed messages
- Verify all services are running
- Check database for SAGA state

**Database connection errors**
- Verify PostgreSQL service is running
- Check connection string
- Ensure database exists

## 🎓 Next Steps

### Extend the Implementation
1. **Add more services** (Shipping, Notification)
2. **Implement React UI** for visual monitoring
3. **Add API Gateway** for unified access
4. **Implement Event Sourcing** for full audit trail
5. **Add Containerization** with Docker
6. **Implement Distributed Tracing** with OpenTelemetry

### Production Considerations
1. **Load Balancing** for high availability
2. **Database Clustering** for scalability
3. **Message Broker Clustering** for reliability
4. **Monitoring & Alerting** with Prometheus/Grafana
5. **CI/CD Pipeline** for automated deployment

## 📖 Additional Resources

- [SAGA Pattern Documentation](docs/SAGA_ARCHITECTURE_GUIDE.md)
- [MassTransit Documentation](https://masstransit-project.com/)
- [Microservices Patterns Book](https://microservices.io/patterns/data/saga.html)
- [Event-Driven Architecture Patterns](https://martinfowler.com/articles/201701-event-driven.html)

---

**🎯 This implementation serves as a comprehensive learning resource for building enterprise-grade distributed systems using the SAGA pattern.**