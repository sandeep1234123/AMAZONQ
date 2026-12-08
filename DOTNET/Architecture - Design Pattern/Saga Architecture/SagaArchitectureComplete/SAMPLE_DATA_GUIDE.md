# 🏗️ SAGA Architecture Demo - E-Commerce Order Processing

## 📋 Overview

This is a **complete SAGA Architecture implementation** demonstrating distributed transaction management in an e-commerce order processing system. The application automatically creates sample data to help you understand how SAGA patterns work in real-world scenarios.

## 🎯 What is SAGA Pattern?

The SAGA pattern manages distributed transactions across multiple services by breaking them into a series of smaller, local transactions. Each transaction updates data within a single service and publishes events to trigger the next transaction step. If any step fails, the SAGA executes compensating transactions to undo the impact of the preceding transactions.

## 📊 Sample Data Created

### 👥 Customers (5 sample customers)
```
1. John Smith (john.smith@email.com)
2. Sarah Johnson (sarah.johnson@email.com)  
3. Mike Brown (mike.brown@email.com)
4. Emily Davis (emily.davis@email.com)
5. David Wilson (david.wilson@email.com)
```

### 🛍️ Products (10 sample products)
```
Electronics Category:
- Gaming Laptop ($1,299.99) - Stock: 15
- Wireless Mouse ($29.99) - Stock: 50
- Mechanical Keyboard ($89.99) - Stock: 25
- 4K Monitor ($399.99) - Stock: 12
- USB-C Hub ($49.99) - Stock: 30
- Webcam HD ($79.99) - Stock: 20
- Bluetooth Headphones ($199.99) - Stock: 18
- Smartphone ($899.99) - Stock: 8
- Tablet ($329.99) - Stock: 22
- Smart Watch ($249.99) - Stock: 16
```

## 🔄 SAGA Workflow Demonstration

### Happy Path Flow
```
1. 🛒 Order Submitted
   ↓
2. 📦 Inventory Reserved (90% success rate)
   ↓
3. 💳 Payment Processed (80% success for normal orders, 60% for expensive >$1000)
   ↓
4. ✅ Order Completed
```

### Compensation Flow (When Failures Occur)
```
1. ❌ Payment Failed
   ↓
2. 🔄 Release Reserved Inventory
   ↓
3. ❌ Cancel Order
```

## 🧪 Demo Scenarios

### 1. Laptop Order (High Success Rate)
- **Endpoint**: `POST /api/demo/laptop-order`
- **Product**: Gaming Laptop ($1,299.99)
- **Success Rate**: ~72% (90% inventory × 80% payment)
- **Purpose**: Demonstrates successful SAGA completion

### 2. Bulk Order (Medium Success Rate)  
- **Endpoint**: `POST /api/demo/bulk-order`
- **Products**: Multiple items (2 each)
- **Success Rate**: ~72% (90% inventory × 80% payment)
- **Purpose**: Shows handling multiple inventory items

### 3. Expensive Order (Higher Failure Rate)
- **Endpoint**: `POST /api/demo/expensive-order`
- **Products**: Most expensive items
- **Success Rate**: ~54% (90% inventory × 60% payment for expensive orders)
- **Purpose**: Demonstrates compensation logic when payment fails

## 📈 Monitoring Endpoints

### Dashboard
- **Endpoint**: `GET /api/dashboard`
- **Shows**: Order statistics, success rates, revenue, recent orders

### SAGA Tracking
- **All SAGAs**: `GET /api/sagas`
- **Specific SAGA**: `GET /api/sagas/{orderId}`
- **Shows**: Current state, timeline, customer info, items

### Data Endpoints
- **Products**: `GET /api/products`
- **Customers**: `GET /api/customers`
- **Orders**: `GET /api/orders`

## 🎮 How to Test

### 1. Automatic Setup
The application automatically:
- ✅ Creates PostgreSQL database (`SagaDemoDb`)
- ✅ Creates all required tables
- ✅ Seeds sample customers and products
- ✅ Opens Chrome browser to Swagger UI

### 2. Quick Test Commands

**Option A: Use Swagger UI**
1. Open https://localhost:7003
2. Try the demo endpoints under `/api/demo/`
3. Monitor results in `/api/sagas` and `/api/dashboard`

**Option B: Use Test Script**
```bash
# Run the automated test script
test-saga.bat
```

**Option C: Manual cURL Commands**
```bash
# Create a laptop order
curl -X POST "https://localhost:7003/api/demo/laptop-order"

# Check dashboard
curl -X GET "https://localhost:7003/api/dashboard"

# View all SAGAs
curl -X GET "https://localhost:7003/api/sagas"
```

## 🔍 Understanding the Results

### SAGA States
- **Submitted**: Order received, starting inventory reservation
- **InventoryReserved**: Items reserved, processing payment
- **PaymentProcessed**: Payment successful, completing order
- **Completed**: Order successfully completed ✅
- **Compensating**: Failure occurred, rolling back changes
- **Cancelled**: Order cancelled after compensation ❌

### Console Output
Watch the console for real-time SAGA progress:
```
🎯 Demo Order created: Order abc123 for John Smith - $1299.99
📦 Inventory Service: Reserving items for Order abc123
✅ Inventory Service: Items reserved for Order abc123
💳 Payment Service: Processing $1299.99 for Order abc123
✅ Payment Service: Payment processed for Order abc123
🎉 SUCCESS! Order abc123 completed successfully! Revenue: $1299.99
```

### Database Changes
- **Stock Quantities**: Decrease when reserved, increase when released
- **Reserved Quantities**: Track temporarily held inventory
- **Sold Quantities**: Track completed sales
- **SAGA States**: Persist workflow progress

## 🏗️ Architecture Benefits Demonstrated

### 1. **Data Consistency**
- No partial orders (either complete success or full rollback)
- Inventory accurately tracked across all scenarios
- Payment and inventory always synchronized

### 2. **Fault Tolerance**
- Automatic compensation when payment fails
- Inventory released if order cannot complete
- System recovers gracefully from failures

### 3. **Observability**
- Complete audit trail of all SAGA steps
- Real-time monitoring of order progress
- Detailed failure analysis and reporting

### 4. **Scalability**
- Each service can be scaled independently
- Asynchronous processing doesn't block other orders
- Database optimized for concurrent access

## 🎓 Learning Outcomes

After running this demo, you'll understand:

1. **SAGA Pattern Implementation**: How to coordinate distributed transactions
2. **Compensation Logic**: How to handle failures and rollbacks
3. **State Management**: How to track complex workflow states
4. **Event-Driven Architecture**: How services communicate asynchronously
5. **Enterprise Monitoring**: How to observe and debug distributed systems

## 🔧 Technical Implementation

### Database Schema
- **OrderSagaStates**: Tracks SAGA workflow progress
- **Orders**: Business order information
- **Products**: Inventory with stock tracking
- **Customers**: Customer information

### Key Features
- **Automatic Database Creation**: No manual setup required
- **Sample Data Seeding**: Realistic e-commerce data
- **Real-time Updates**: Live inventory and state tracking
- **Comprehensive Logging**: Detailed console output
- **REST API**: Full CRUD operations with Swagger UI

## 🚀 Next Steps

1. **Experiment**: Try different scenarios and observe outcomes
2. **Monitor**: Watch how inventory changes with each order
3. **Analyze**: Study the compensation logic when orders fail
4. **Extend**: Add new products, customers, or failure scenarios
5. **Scale**: Consider how this would work with real message queues

This demo provides a solid foundation for understanding how SAGA patterns solve real-world distributed transaction challenges in microservices architectures.