# SAGA Architecture Implementation - Complete Guide

## 🏗️ Architecture Overview

This implementation demonstrates a **complete enterprise-grade SAGA Architecture** using the **Orchestration pattern** with .NET 8, MassTransit, RabbitMQ, and PostgreSQL.

### What is SAGA Pattern?

The SAGA pattern is a design pattern for managing distributed transactions across multiple microservices. It ensures data consistency in a distributed system without using traditional ACID transactions.

**Key Benefits:**
- ✅ Maintains data consistency across services
- ✅ Handles partial failures gracefully
- ✅ Provides compensation mechanisms
- ✅ Enables long-running business processes
- ✅ Scales better than distributed transactions

## 🎯 Business Scenario

**E-Commerce Order Processing System**

When a customer places an order, the system must:
1. **Reserve Inventory** - Ensure products are available
2. **Process Payment** - Charge the customer
3. **Complete Order** - Fulfill the order

If any step fails, the system must **compensate** (undo) previous steps.

## 🏛️ Architecture Components

### 1. SAGA Orchestrator Service (Port: 7003)
- **Purpose**: Central coordinator for distributed transactions
- **Responsibilities**:
  - Manages SAGA state machine
  - Coordinates service interactions
  - Handles compensation logic
  - Provides monitoring and debugging

### 2. Order Service (Port: 7001)
- **Purpose**: Manages customer orders
- **Responsibilities**:
  - Creates orders
  - Initiates SAGA by publishing OrderSubmitted event
  - Tracks order status
  - Handles order completion/cancellation

### 3. Inventory Service (Port: 7002)
- **Purpose**: Manages product inventory
- **Responsibilities**:
  - Reserves inventory for orders
  - Releases inventory (compensation)
  - Tracks inventory levels
  - Handles reservation timeouts

### 4. Payment Service (Port: 7004)
- **Purpose**: Processes payments
- **Responsibilities**:
  - Processes credit card payments
  - Handles payment failures
  - Processes refunds (compensation)
  - Integrates with payment gateways

### 5. Auth Service (Port: 7005)
- **Purpose**: Authentication and authorization
- **Responsibilities**:
  - JWT token generation
  - User authentication
  - Role-based access control
  - User management

## 🔄 SAGA Flow Diagram

```
┌─────────────────┐    ┌──────────────────┐    ┌─────────────────┐
│   Order Service │    │ SAGA Orchestrator│    │Inventory Service│
└─────────────────┘    └──────────────────┘    └─────────────────┘
         │                       │                       │
         │ 1. OrderSubmitted     │                       │
         ├──────────────────────►│                       │
         │                       │ 2. ReserveInventory   │
         │                       ├──────────────────────►│
         │                       │                       │
         │                       │ 3. InventoryReserved  │
         │                       │◄──────────────────────┤
         │                       │                       │
         │                       │    ┌─────────────────┐│
         │                       │    │ Payment Service ││
         │                       │    └─────────────────┘│
         │                       │ 4. ProcessPayment     │
         │                       ├──────────────────────►│
         │                       │                       │
         │                       │ 5. PaymentProcessed   │
         │                       │◄──────────────────────┤
         │                       │                       │
         │ 6. OrderCompleted     │                       │
         │◄──────────────────────┤                       │
```

## 🔧 SAGA State Machine

### States
1. **Submitted** - Order received, starting inventory reservation
2. **InventoryReserved** - Inventory reserved, starting payment
3. **PaymentProcessed** - Payment completed, order successful
4. **Completed** - Order fully completed
5. **Compensating** - Failure occurred, running compensation
6. **Cancelled** - Order cancelled after compensation

### Events
- `OrderSubmitted` - Triggers SAGA start
- `InventoryReserved` - Inventory successfully reserved
- `InventoryReservationFailed` - Inventory reservation failed
- `PaymentProcessed` - Payment successfully processed
- `PaymentFailed` - Payment processing failed
- `InventoryReleased` - Inventory released (compensation)

### Compensation Logic
```
Payment Failed → Release Inventory → Cancel Order
Inventory Failed → Cancel Order
Timeout → Cancel Order (with cleanup)
```

## 🗄️ Database Schema

### SAGA State Table (PostgreSQL)
```sql
CREATE TABLE "OrderSagaStates" (
    "CorrelationId" uuid PRIMARY KEY,
    "CurrentState" varchar(50) NOT NULL,
    "CustomerId" uuid NOT NULL,
    "CustomerEmail" varchar(255) NOT NULL,
    "TotalAmount" decimal(18,2) NOT NULL,
    "OrderItemsJson" jsonb,
    "ReservedItemsJson" jsonb,
    "PaymentId" uuid,
    "TransactionId" varchar(100),
    "FailureReason" varchar(1000),
    "RetryCount" int DEFAULT 0,
    "CreatedAt" timestamp DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" timestamp DEFAULT CURRENT_TIMESTAMP,
    "InventoryReservedAt" timestamp,
    "PaymentProcessedAt" timestamp,
    "CompletedAt" timestamp,
    "CancelledAt" timestamp
);

-- Indexes for performance
CREATE INDEX "IX_OrderSagaStates_CurrentState" ON "OrderSagaStates" ("CurrentState");
CREATE INDEX "IX_OrderSagaStates_CustomerId" ON "OrderSagaStates" ("CustomerId");
CREATE INDEX "IX_OrderSagaStates_CreatedAt" ON "OrderSagaStates" ("CreatedAt");
```

## 🚀 Setup Instructions

### Prerequisites
1. **.NET 8 SDK** - Download from Microsoft
2. **PostgreSQL** - Running on localhost:5432
3. **RabbitMQ** - Running on localhost:5672
4. **Node.js** - For React frontend

### Database Setup
```sql
-- Connect to PostgreSQL and create database
CREATE DATABASE "SagaDemoDb";
CREATE USER saga_user WITH PASSWORD 'saga_password';
GRANT ALL PRIVILEGES ON DATABASE "SagaDemoDb" TO saga_user;
```

### RabbitMQ Setup
```bash
# Enable management plugin
rabbitmq-plugins enable rabbitmq_management

# Access management UI at http://localhost:15672
# Default credentials: guest/guest
```

### Build and Run Services

1. **Build Solution**
```bash
cd "D:\AMAZONQ1\DOTNET\Architecture - Design Pattern\Saga Architecture\SagaArchitectureComplete"
dotnet build
```

2. **Run SAGA Orchestrator** (Terminal 1)
```bash
cd src\Services\SagaOrchestrator
dotnet run
# Available at: https://localhost:7003
```

3. **Run Order Service** (Terminal 2)
```bash
cd src\Services\OrderService
dotnet run
# Available at: https://localhost:7001
```

4. **Run Inventory Service** (Terminal 3)
```bash
cd src\Services\InventoryService
dotnet run
# Available at: https://localhost:7002
```

5. **Run Payment Service** (Terminal 4)
```bash
cd src\Services\PaymentService
dotnet run
# Available at: https://localhost:7004
```

6. **Run Auth Service** (Terminal 5)
```bash
cd src\Services\AuthService
dotnet run
# Available at: https://localhost:7005
```

## 🖥️ React Frontend

The React UI provides:
- **Order Creation** - Submit new orders
- **SAGA Monitoring** - Real-time SAGA status
- **Admin Dashboard** - System health and metrics
- **Role-based Access** - Different views for users/admins

### Run Frontend
```bash
cd src\Frontend\react-saga-ui
npm install
npm start
# Available at: http://localhost:3000
```

## 📊 Monitoring & Debugging

### 1. SAGA Health Dashboard
- **URL**: https://localhost:7003/api/sagamonitoring/health
- **Metrics**: Active SAGAs, completion rates, failure analysis

### 2. RabbitMQ Management
- **URL**: http://localhost:15672
- **Monitor**: Queues, exchanges, message flow

### 3. Database Queries

**Find Long-Running SAGAs**
```sql
SELECT 
    "CorrelationId",
    "CurrentState",
    "CreatedAt",
    EXTRACT(EPOCH FROM (NOW() - "CreatedAt"))/60 as minutes_running
FROM "OrderSagaStates"
WHERE "CompletedAt" IS NULL 
  AND "CancelledAt" IS NULL
  AND "CreatedAt" < NOW() - INTERVAL '30 minutes'
ORDER BY "CreatedAt";
```

**SAGA Failure Analysis**
```sql
SELECT 
    "FailureReason",
    COUNT(*) as failure_count,
    MIN("CancelledAt") as first_failure,
    MAX("CancelledAt") as last_failure
FROM "OrderSagaStates"
WHERE "FailureReason" IS NOT NULL
GROUP BY "FailureReason"
ORDER BY failure_count DESC;
```

## 🔒 Security Features

### JWT Authentication
- **Token Expiry**: 1 hour
- **Refresh Tokens**: 7 days
- **Roles**: Admin, User
- **Claims**: UserId, Email, Roles

### API Security
- **HTTPS Only** in production
- **CORS** configured for React app
- **Rate Limiting** on all endpoints
- **Input Validation** with FluentValidation

## 🚨 Error Handling & Resilience

### Retry Policies
- **Exponential Backoff**: 1s, 2s, 4s intervals
- **Circuit Breaker**: Trips after 15 failures
- **Timeout Handling**: 30-minute SAGA timeout

### Compensation Scenarios
1. **Payment Declined**: Release inventory, cancel order
2. **Inventory Unavailable**: Cancel order immediately
3. **Service Timeout**: Automatic compensation
4. **Manual Cancellation**: Admin-triggered compensation

## 📈 Performance Considerations

### Database Optimization
- **Indexes** on frequently queried columns
- **Connection Pooling** for high throughput
- **Read Replicas** for reporting queries

### Message Processing
- **Concurrent Consumers** for parallel processing
- **Message Prefetch** optimization
- **Dead Letter Queues** for failed messages

## 🧪 Testing Scenarios

### Happy Path Test
```bash
# 1. Create order
POST https://localhost:7001/api/orders
{
  "customerId": "guid",
  "customerEmail": "test@example.com",
  "items": [...]
}

# 2. Monitor SAGA progress
GET https://localhost:7003/api/sagamonitoring/sagas/{orderId}

# 3. Verify completion
GET https://localhost:7001/api/orders/{orderId}
```

### Failure Scenarios
1. **Insufficient Inventory**: Create order with unavailable products
2. **Payment Failure**: Use invalid payment details
3. **Service Downtime**: Stop a service during processing
4. **Network Issues**: Simulate network partitions

## 🔍 Troubleshooting Guide

### Common Issues

**SAGA Stuck in Processing**
- Check RabbitMQ queues for unprocessed messages
- Verify service health endpoints
- Check database connections

**Database Connection Errors**
- Verify PostgreSQL is running
- Check connection string configuration
- Ensure database exists and user has permissions

**RabbitMQ Connection Issues**
- Verify RabbitMQ service is running
- Check firewall settings
- Validate credentials in configuration

## 📚 Learning Resources

### Key Concepts Demonstrated
1. **SAGA Orchestration Pattern**
2. **Event-Driven Architecture**
3. **Distributed Transaction Management**
4. **Compensation Logic**
5. **Microservices Communication**
6. **State Machine Design**
7. **Enterprise Monitoring**

### Real-World Applications
- **E-commerce Order Processing**
- **Banking Transaction Processing**
- **Travel Booking Systems**
- **Supply Chain Management**
- **Insurance Claims Processing**

## 🎓 Enterprise Readiness

This implementation includes:
- ✅ **Production-Ready Logging** with Serilog
- ✅ **Health Checks** for all services
- ✅ **Metrics and Monitoring**
- ✅ **Error Handling and Resilience**
- ✅ **Security Best Practices**
- ✅ **Database Migrations**
- ✅ **API Documentation** with Swagger
- ✅ **Configuration Management**
- ✅ **Containerization Ready**

This SAGA implementation serves as a comprehensive learning resource and a solid foundation for building enterprise-grade distributed systems.