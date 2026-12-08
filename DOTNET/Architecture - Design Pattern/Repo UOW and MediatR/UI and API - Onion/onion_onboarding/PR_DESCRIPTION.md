# Pull Request: Onion Architecture with Repository + UnitOfWork + MediatR v11 + Audit Logging

## Summary

This PR implements a complete Onion Architecture solution with ASP.NET Core API and React UI, featuring:
- Repository and Unit of Work patterns
- MediatR v11 for CQRS
- Comprehensive audit logging
- Automatic database migration on startup
- PostgreSQL database with Docker Compose support

## Implementation Choices

### Architecture Layers

**Domain Layer**
- Pure entities: `Consumer`, `Meter`, `MeterInstallation`, `AuditLog`
- Interfaces: `IRepository<T>`, `IUnitOfWork`
- No dependencies on other layers
- ImplicitUsings enabled for cleaner code

**Application Layer**
- MediatR v11.1.0 commands and queries
- Command handlers with business logic
- DTOs for data transfer
- Handlers use IUnitOfWork for data access

**Infrastructure Layer**
- EF Core 8 with PostgreSQL (Npgsql)
- Generic `Repository<T>` implementation
- `UnitOfWork` wraps DbContext and exposes repositories
- Lazy initialization of repositories
- EF migrations stored here

**API Layer**
- ASP.NET Core 8 Web API
- Minimal controllers delegating to MediatR
- Swagger/OpenAPI enabled
- CORS configured for React UI
- `Database.Migrate()` runs on startup

**UI Layer**
- React 18 with functional components and hooks
- React Router for navigation
- Axios for API calls
- Minimal styling, focus on functionality
- Proxy configured to API

### Key Packages

- **MediatR v11.1.0**: Latest stable version with simplified registration
- **MediatR.Extensions.Microsoft.DependencyInjection v11.1.0**: DI integration
- **Npgsql.EntityFrameworkCore.PostgreSQL 8.0.11**: PostgreSQL provider
- **Swashbuckle.AspNetCore 10.0.1**: Swagger/OpenAPI
- **FluentValidation.AspNetCore 11.3.1**: Validation (Application layer)

### Audit Logging Implementation

- Every CREATE operation logs to `AuditLog` table
- Audit entries include:
  - `TableName`: Entity table name
  - `Action`: Operation type (CREATE)
  - `UserId`: User performing the action
  - `Timestamp`: UTC timestamp
  - `Details`: JSON serialized entity data
- Audit logs are part of the same UnitOfWork transaction
- Rollback on error ensures audit consistency

### UnitOfWork Pattern

- Single `CompleteAsync()` method commits all changes atomically
- Repositories are lazily initialized
- Implements `IDisposable` for proper resource cleanup
- Ensures transactional consistency across multiple operations

### Database Migration Strategy

- EF migrations generated in Infrastructure project
- `Database.Migrate()` runs automatically on API startup
- Creates database and tables if they don't exist
- No manual migration steps required for deployment
- Migration files committed to source control

### MediatR v11 Registration

```csharp
builder.Services.AddMediatR(typeof(CreateConsumerCommand).Assembly);
```

Simplified registration compared to v10, no need for `cfg =>` lambda.

## Folder Structure

```
onion_onboarding/
├── Api/                          # Web API
│   ├── Controllers/              # Minimal controllers
│   ├── Program.cs                # Startup with auto-migration
│   └── appsettings.json          # Configuration
├── Application/                  # CQRS layer
│   ├── Commands/                 # MediatR commands
│   ├── Queries/                  # MediatR queries
│   ├── Handlers/                 # Command/Query handlers
│   └── DTOs/                     # Data Transfer Objects
├── Domain/                       # Core domain
│   ├── Entities/                 # Domain entities
│   └── Interfaces/               # Repository interfaces
├── Infrastructure/               # Data access
│   ├── Data/                     # DbContext
│   ├── Repositories/             # Repository implementations
│   └── Migrations/               # EF migrations
├── ui/react-app/                 # React frontend
├── docker-compose.yml            # PostgreSQL container
└── README.md                     # Documentation
```

## API Endpoints

- `POST /api/consumers` - Create consumer
- `POST /api/meters` - Create meter
- `POST /api/installations` - Install meter
- `GET /api/audit` - Get audit logs
- `/swagger` - Swagger UI

## Testing Instructions

### 1. Start PostgreSQL
```bash
docker-compose up -d
```

### 2. Run API
```bash
cd Api
dotnet run
```
API starts on https://localhost:7001

### 3. Test via Swagger
1. Navigate to https://localhost:7001/swagger
2. Create a Consumer (POST /api/consumers)
3. Create a Meter (POST /api/meters)
4. Install Meter (POST /api/installations) using IDs from steps 2-3
5. View Audit Logs (GET /api/audit) - should show 3 entries

### 4. Run React UI
```bash
cd ui/react-app
npm install
npm start
```
UI starts on http://localhost:3000

### 5. Verify Transactional Behavior
1. Add `throw new Exception("Test");` in `InstallMeterHandler` after adding installation
2. Try to install a meter via API
3. Verify neither MeterInstallation nor AuditLog were persisted (transaction rolled back)
4. Remove exception and verify normal operation

## Database Schema

**Consumers**
- Id (uuid, PK)
- Name (varchar 200)
- Address (varchar 500)
- Mobile (varchar 20)

**Meters**
- Id (uuid, PK)
- SerialNumber (varchar 100)
- Model (varchar 100)
- CreatedAt (timestamp)

**MeterInstallations**
- Id (uuid, PK)
- MeterId (uuid, FK)
- ConsumerId (uuid, FK)
- InstalledOn (timestamp)

**AuditLogs**
- Id (uuid, PK)
- TableName (varchar 100)
- Action (varchar 50)
- UserId (varchar 100)
- Timestamp (timestamp)
- Details (text, nullable)

## Connection String

```json
"DefaultConnection": "Host=localhost;Port=5432;Database=Asset;Username=postgres;Password=root"
```

## Benefits of This Implementation

1. **Clean Separation of Concerns**: Each layer has a single responsibility
2. **Testability**: Business logic isolated in handlers, easy to unit test
3. **Maintainability**: Changes to one layer don't affect others
4. **Scalability**: Easy to add new entities, commands, and queries
5. **Audit Trail**: Complete history of all CREATE operations
6. **Transaction Safety**: UnitOfWork ensures atomicity
7. **Auto-Migration**: Zero-touch database setup
8. **Type Safety**: Strong typing throughout with nullable reference types

## Future Enhancements (Not Included)

- Update and Delete operations with audit logging
- Authentication and authorization
- Validation using FluentValidation
- Unit tests for handlers
- Integration tests with Testcontainers
- Docker support for API and UI
- CI/CD pipeline
- Logging with Serilog
- Health checks
- API versioning

## Files Changed/Added

- **New**: All Domain entities (Consumer, Meter, MeterInstallation, AuditLog)
- **New**: Repository and UnitOfWork interfaces and implementations
- **New**: MediatR commands, queries, and handlers
- **New**: API controllers
- **Modified**: Program.cs with auto-migration
- **New**: React UI with all pages
- **New**: docker-compose.yml
- **New**: Comprehensive README.md
- **New**: EF migration InitialCreate

## Validation Checklist

- [x] API builds successfully
- [x] EF migration generated
- [x] Docker Compose configured
- [x] React UI created with all required pages
- [x] README with complete instructions
- [x] Audit logging implemented
- [x] UnitOfWork pattern implemented
- [x] MediatR v11 configured
- [x] Auto-migration on startup
- [x] Swagger enabled
- [x] CORS configured

## Run Instructions Summary

```bash
# Start PostgreSQL
docker-compose up -d

# Run API
cd Api && dotnet run

# Run UI (separate terminal)
cd ui/react-app && npm install && npm start

# Access
# API: https://localhost:7001
# Swagger: https://localhost:7001/swagger
# UI: http://localhost:3000
```
