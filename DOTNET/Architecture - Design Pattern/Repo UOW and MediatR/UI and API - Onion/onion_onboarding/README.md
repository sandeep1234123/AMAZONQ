# Onion Architecture - Repository + UnitOfWork + MediatR v11 + Audit Logging

This project implements a clean Onion Architecture with ASP.NET Core API and React UI, featuring Repository pattern, Unit of Work, MediatR v11, and comprehensive audit logging.

## Architecture

- **Domain**: Core entities (Consumer, Meter, MeterInstallation, AuditLog) and interfaces
- **Application**: MediatR commands, queries, handlers, and DTOs
- **Infrastructure**: EF Core DbContext, Repository and UnitOfWork implementations
- **Api**: ASP.NET Core Web API with controllers
- **UI**: React application for frontend

## Technology Stack

- .NET 8
- Entity Framework Core 8 with PostgreSQL (Npgsql)
- MediatR v11.1.0
- Swashbuckle (Swagger)
- React 18 with React Router
- Docker Compose for PostgreSQL

## Prerequisites

- .NET 8 SDK
- Node.js 18+ and npm
- Docker Desktop (for PostgreSQL)
- dotnet-ef tool: `dotnet tool install --global dotnet-ef --version 8.0.0`

## Database Setup

### Option 1: Using Docker Compose (Recommended)

```bash
# From the repository root
docker-compose up -d
```

This starts PostgreSQL on localhost:5432 with:
- Database: Asset
- Username: postgres
- Password: root

### Option 2: Local PostgreSQL

Ensure PostgreSQL is running locally and create the database:
```sql
CREATE DATABASE "Asset";
```

## Running the API

```bash
# Navigate to API folder
cd Api

# Restore packages
dotnet restore

# Apply migrations (creates tables automatically)
dotnet ef database update --project ../Infrastructure/Infrastructure.csproj

# Run the API
dotnet run
```

The API will start on https://localhost:7001 (or http://localhost:5001)

**Note**: The API automatically runs `Database.Migrate()` on startup, so tables will be created if they don't exist.

### Swagger UI

Access Swagger at: https://localhost:7001/swagger

## Running the React UI

```bash
# Navigate to React app folder
cd ui/react-app

# Install dependencies
npm install

# Start development server
npm start
```

The UI will start on http://localhost:3000

## API Endpoints

### Consumers
- **POST** `/api/consumers` - Create a consumer
  ```json
  {
    "name": "Alice",
    "address": "123 Main St",
    "mobile": "1234567890",
    "userId": "system"
  }
  ```

### Meters
- **POST** `/api/meters` - Create a meter
  ```json
  {
    "serialNumber": "SN-001",
    "model": "M1",
    "userId": "system"
  }
  ```

### Installations
- **POST** `/api/installations` - Install a meter
  ```json
  {
    "meterId": "<guid>",
    "consumerId": "<guid>",
    "installedOn": "2025-01-01T00:00:00Z",
    "userId": "system"
  }
  ```

### Audit Logs
- **GET** `/api/audit` - Get all audit logs

## Validation Steps

### 1. Start PostgreSQL
```bash
docker-compose up -d
```

### 2. Run API
```bash
cd Api
dotnet run
```

### 3. Test via Swagger (https://localhost:7001/swagger)

**Step 1**: Create a Consumer
```json
POST /api/consumers
{
  "name": "Alice",
  "address": "123 Main St",
  "mobile": "1234567890",
  "userId": "system"
}
```
Response: `201 Created` with `{ "id": "<consumer-guid>" }`

**Step 2**: Create a Meter
```json
POST /api/meters
{
  "serialNumber": "SN-001",
  "model": "M1",
  "userId": "system"
}
```
Response: `201 Created` with `{ "id": "<meter-guid>" }`

**Step 3**: Install Meter
```json
POST /api/installations
{
  "meterId": "<meter-guid-from-step-2>",
  "consumerId": "<consumer-guid-from-step-1>",
  "installedOn": "2025-01-01T00:00:00Z",
  "userId": "system"
}
```
Response: `201 Created` with `{ "id": "<installation-guid>" }`

**Step 4**: View Audit Logs
```
GET /api/audit
```
Response: Array of 3 audit log entries with:
- TableName: "Consumers", "Meters", "MeterInstallations"
- Action: "CREATE"
- UserId: "system"
- Timestamp: UTC timestamp
- Details: JSON string with entity data

### 4. Test via React UI

```bash
cd ui/react-app
npm install
npm start
```

1. Navigate to http://localhost:3000
2. Create a Consumer using the form
3. Create a Meter using the form
4. Install a Meter (use the GUIDs from previous steps)
5. View Audit Logs and filter by TableName, Action, or UserId

### 5. Verify Transactional Behavior

To verify UnitOfWork atomicity:

1. Open `Application/Handlers/InstallMeterHandler.cs`
2. Add `throw new Exception("Test rollback");` after `await _unitOfWork.MeterInstallations.AddAsync(installation);`
3. Run the API and try to install a meter via Swagger
4. Verify that neither MeterInstallation nor AuditLog were persisted (transaction rolled back)
5. Remove the exception and verify normal operation resumes

## Project Structure

```
onion_onboarding/
├── Api/                          # ASP.NET Core Web API
│   ├── Controllers/              # API Controllers
│   ├── Migrations/               # EF Core Migrations (in Infrastructure)
│   ├── Program.cs                # Application entry point
│   └── appsettings.json          # Configuration
├── Application/                  # Application layer
│   ├── Commands/                 # MediatR commands
│   ├── Queries/                  # MediatR queries
│   ├── Handlers/                 # Command/Query handlers
│   └── DTOs/                     # Data Transfer Objects
├── Domain/                       # Domain layer
│   ├── Entities/                 # Domain entities
│   └── Interfaces/               # Repository interfaces
├── Infrastructure/               # Infrastructure layer
│   ├── Data/                     # DbContext
│   ├── Repositories/             # Repository implementations
│   └── Migrations/               # EF migrations
├── ui/
│   └── react-app/                # React frontend
│       ├── src/
│       │   ├── pages/            # React pages
│       │   └── App.js            # Main app component
│       └── package.json
├── docker-compose.yml            # PostgreSQL container
└── README.md                     # This file
```

## Implementation Highlights

### UnitOfWork Pattern
- `IUnitOfWork` interface exposes repositories for all entities
- Single `CompleteAsync()` method commits all changes atomically
- Ensures transactional consistency across multiple repository operations

### Repository Pattern
- Generic `IRepository<T>` interface for CRUD operations
- Concrete implementation in `Repository<T>` using EF Core
- Lazy initialization of repositories in UnitOfWork

### MediatR v11
- Commands: `CreateConsumerCommand`, `CreateMeterCommand`, `InstallMeterCommand`
- Queries: `GetAllAuditLogsQuery`
- Handlers implement `IRequestHandler<TRequest, TResponse>`
- Registered using `AddMediatR(assembly)` in Program.cs

### Audit Logging
- Every CREATE operation automatically logs to AuditLog table
- Audit entries include: TableName, Action, UserId, Timestamp, Details (JSON)
- Audit logs are part of the same UnitOfWork transaction
- Rollback on error ensures audit consistency

### Auto-Migration
- `Database.Migrate()` runs on API startup
- Creates database and tables if they don't exist
- No manual migration steps required for deployment

## Migration Commands

```bash
# Add a new migration
cd Infrastructure
dotnet ef migrations add MigrationName --startup-project ../Api/Api.csproj

# Apply migrations
dotnet ef database update --startup-project ../Api/Api.csproj

# Remove last migration
dotnet ef migrations remove --startup-project ../Api/Api.csproj
```

## Troubleshooting

### Port Conflicts
- API default ports: https://7001, http://5001
- React default port: 3000
- PostgreSQL default port: 5432

### Connection Issues
- Verify PostgreSQL is running: `docker ps`
- Check connection string in `Api/appsettings.json`
- Ensure firewall allows port 5432

### Build Errors
- Clean and rebuild: `dotnet clean && dotnet build`
- Restore packages: `dotnet restore`
- Check .NET 8 SDK is installed: `dotnet --version`

## License

This project is for educational purposes.
