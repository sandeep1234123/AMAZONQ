# API Architecture - .NET 10

## Clean Architecture Pattern

```
┌─────────────────────────────────────┐
│         Presentation Layer          │ ← Controllers, Endpoints
├─────────────────────────────────────┤
│         Application Layer           │ ← Services, DTOs, Interfaces
├─────────────────────────────────────┤
│        Infrastructure Layer         │ ← Repositories, DbContext
├─────────────────────────────────────┤
│           Domain Layer              │ ← Entities, Value Objects
└─────────────────────────────────────┘
```

## Technology Stack

### Core Framework
- **.NET 10** - Latest framework with native OpenAPI
- **ASP.NET Core** - Web API framework
- **Entity Framework Core 10** - ORM with PostgreSQL

### Database
- **PostgreSQL 13+** - Primary database
- **Npgsql** - PostgreSQL provider for EF Core
- **Code-First Migrations** - Database schema management

### Authentication & Security
- **JWT Bearer Tokens** - Stateless authentication
- **PBKDF2 Password Hashing** - Secure password storage
- **Role-Based Authorization** - Admin/User permissions
- **CORS Configuration** - Cross-origin resource sharing

### Logging & Monitoring
- **Serilog** - Structured logging
- **PostgreSQL Sink** - Database logging
- **Global Exception Handler** - Centralized error handling
- **Request Logging Middleware** - HTTP request tracking

## Project Structure

```
API/
├── Controllers/           # API Controllers
├── Application/
│   ├── Services/         # Business Logic
│   ├── Interfaces/       # Service Contracts
│   └── DTOs/            # Data Transfer Objects
├── Infrastructure/
│   ├── Persistence/     # DbContext
│   ├── Repositories/    # Data Access
│   └── Services/        # External Services
├── Domain/
│   ├── Entities/        # Domain Models
│   └── Enums/          # Domain Enumerations
├── Common/
│   └── Middleware/      # Custom Middleware
└── Program.cs           # Application Entry Point
```

## Key Components

### Entities
- **Product** - Core business entity
- **User** - Authentication entity
- **Role** - Authorization entity
- **AuditLog** - Change tracking
- **AppLog** - Application logging

### Services
- **AuthService** - JWT authentication
- **ProductService** - Product operations
- **UserService** - User management
- **RoleService** - Role management

### Middleware
- **GlobalExceptionHandler** - Error handling
- **RequestLoggingMiddleware** - Request tracking

## Database Design

### Core Tables
```sql
Products (id, name, description, price, imageUrl, createdAt, updatedAt)
Users (id, username, email, passwordHash, isActive, createdAt, updatedAt)
Roles (id, name, description)
UserRoles (userId, roleId)
AuditLogs (id, userId, action, entityName, entityId, oldValues, newValues, timestamp)
AppLogs (id, level, message, exception, timestamp, properties)
```

### Relationships
- Users ↔ Roles (Many-to-Many)
- AuditLogs → Users (Foreign Key)
- All entities have audit timestamps

## API Endpoints

### Authentication
- `POST /api/v1/auth/login` - User login

### Products (Public/Authenticated)
- `GET /api/v1/products` - List products
- `GET /api/v1/products/{id}` - Get product
- `POST /api/v1/products` - Create product
- `PUT /api/v1/products/{id}` - Update product
- `DELETE /api/v1/products/{id}` - Delete product

### Admin Only
- `GET /api/users` - User management
- `GET /api/roles` - Role management
- `GET /api/logs/app-logs` - Application logs
- `GET /api/logs/audit-logs` - Audit logs

## Security Features

### Authentication Flow
1. User submits credentials
2. Server validates against database
3. JWT token generated with claims
4. Token returned to client
5. Client includes token in requests
6. Server validates token on each request

### Authorization Levels
- **Public** - No authentication required
- **Authenticated** - Valid JWT token required
- **Admin** - Admin role required

### Data Protection
- Password hashing with PBKDF2
- SQL injection prevention
- Input validation
- CORS configuration
- Security headers

## Performance Optimizations

### Database
- Strategic indexing
- Connection pooling
- Async operations
- Pagination for large datasets

### API
- Async/await pattern
- Repository pattern
- DTO mapping
- Proper HTTP status codes