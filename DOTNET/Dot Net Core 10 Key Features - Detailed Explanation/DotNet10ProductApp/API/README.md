# ProductApp API - .NET 10

## Overview
.NET 10 Web API with JWT authentication, PostgreSQL database, and comprehensive audit logging.

## Quick Start
```bash
dotnet restore
dotnet ef database update
dotnet run
```

## API Endpoints
- **Swagger UI**: https://localhost:7092/swagger
- **Base URL**: https://localhost:7092/api/v1

## Authentication
```bash
curl -X POST "https://localhost:7092/api/v1/auth/login" \
  -H "Content-Type: application/json" \
  -d '{"username": "admin", "password": "admin@123"}'
```

## Key Features
- ✅ JWT Authentication with role-based access
- ✅ PostgreSQL with Entity Framework Core
- ✅ Complete audit logging system
- ✅ OpenAPI/Swagger documentation
- ✅ Clean Architecture pattern
- ✅ Global exception handling

## Default Credentials
- Username: `admin`
- Password: `admin@123`
- Role: Administrator

## Database
- **Provider**: PostgreSQL
- **Connection**: `Host=localhost;Port=5432;Database=productmanager;Username=postgres;Password=root`
- **Migrations**: Auto-applied on startup