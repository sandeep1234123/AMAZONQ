# Technical Specifications - ProductApp

## System Overview

### Application Type
- **Backend**: RESTful Web API (.NET 10)
- **Frontend**: Single Page Application (React 18 + TypeScript)
- **Database**: PostgreSQL 13+ with Entity Framework Core
- **Authentication**: JWT Bearer Token
- **Architecture**: Clean Architecture with Repository Pattern

## .NET 10 API Specifications

### Framework Details
```
Framework: .NET 10.0
Runtime: .NET Core Runtime 10.0
Language: C# 12.0
Target Framework: net10.0
```

### Package Dependencies
```xml
<PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.0" />
<PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="10.0.0" />
<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.0" />
<PackageReference Include="Serilog.AspNetCore" Version="9.0.0" />
<PackageReference Include="Serilog.Sinks.PostgreSQL" Version="2.3.0" />
<PackageReference Include="NSwag.AspNetCore" Version="14.1.0" />
```

### Performance Specifications
- **Startup Time**: < 3 seconds
- **Memory Usage**: 50-100 MB baseline
- **Request Throughput**: 1000+ requests/second
- **Database Connections**: Pool size 20-100
- **Response Time**: < 200ms for CRUD operations

### Security Features
```csharp
// JWT Configuration
TokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuer = false,
    ValidateAudience = false,
    ValidateIssuerSigningKey = true,
    IssuerSigningKey = new SymmetricSecurityKey(key),
    ClockSkew = TimeSpan.Zero
};

// Password Hashing
PBKDF2 with SHA256, 10000 iterations, 32-byte salt
```

## React UI Specifications

### Framework Details
```json
{
  "react": "^18.2.0",
  "typescript": "^5.0.2",
  "vite": "^5.0.8",
  "@types/react": "^18.2.43",
  "@types/react-dom": "^18.2.17"
}
```

### Build Configuration
```typescript
// vite.config.ts
export default defineConfig({
  plugins: [react()],
  server: {
    port: 3000,
    host: true
  },
  build: {
    target: 'es2022',
    outDir: 'dist',
    sourcemap: true
  }
});
```

### Performance Metrics
- **Bundle Size**: < 500KB gzipped
- **First Contentful Paint**: < 1.5s
- **Time to Interactive**: < 3s
- **Lighthouse Score**: 90+ (Performance, Accessibility, Best Practices)

## Database Schema Specifications

### PostgreSQL Configuration
```sql
-- Version: PostgreSQL 13+
-- Encoding: UTF8
-- Collation: en_US.UTF-8
-- Connection Pool: 20-100 connections
```

### Table Structures
```sql
-- Products Table
CREATE TABLE "Products" (
    "Id" SERIAL PRIMARY KEY,
    "Name" VARCHAR(255) NOT NULL,
    "Description" TEXT,
    "Price" DECIMAL(18,2) NOT NULL,
    "ImageUrl" VARCHAR(500),
    "ImageBase64" TEXT,
    "CreatedAt" TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- Users Table
CREATE TABLE "Users" (
    "Id" SERIAL PRIMARY KEY,
    "Username" VARCHAR(100) UNIQUE NOT NULL,
    "Email" VARCHAR(255) UNIQUE NOT NULL,
    "PasswordHash" VARCHAR(255) NOT NULL,
    "IsActive" BOOLEAN DEFAULT TRUE,
    "CreatedAt" TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- Roles Table
CREATE TABLE "Roles" (
    "Id" SERIAL PRIMARY KEY,
    "Name" VARCHAR(100) UNIQUE NOT NULL,
    "Description" VARCHAR(500)
);

-- UserRoles Junction Table
CREATE TABLE "UserRoles" (
    "UserId" INTEGER REFERENCES "Users"("Id") ON DELETE CASCADE,
    "RoleId" INTEGER REFERENCES "Roles"("Id") ON DELETE CASCADE,
    PRIMARY KEY ("UserId", "RoleId")
);

-- AuditLogs Table
CREATE TABLE "AuditLogs" (
    "Id" SERIAL PRIMARY KEY,
    "UserId" INTEGER REFERENCES "Users"("Id") ON DELETE SET NULL,
    "Action" VARCHAR(50) NOT NULL,
    "EntityName" VARCHAR(100) NOT NULL,
    "EntityId" VARCHAR(50) NOT NULL,
    "OldValues" JSONB,
    "NewValues" JSONB,
    "Timestamp" TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- AppLogs Table
CREATE TABLE "AppLogs" (
    "Id" SERIAL PRIMARY KEY,
    "Level" VARCHAR(20) NOT NULL,
    "Message" TEXT NOT NULL,
    "Exception" TEXT,
    "Timestamp" TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    "Properties" JSONB
);
```

### Indexing Strategy
```sql
-- Performance Indexes
CREATE INDEX "IX_Products_Name" ON "Products" ("Name");
CREATE INDEX "IX_Products_Price" ON "Products" ("Price");
CREATE INDEX "IX_Users_Username" ON "Users" ("Username");
CREATE INDEX "IX_Users_Email" ON "Users" ("Email");
CREATE INDEX "IX_AuditLogs_UserId" ON "AuditLogs" ("UserId");
CREATE INDEX "IX_AuditLogs_EntityName" ON "AuditLogs" ("EntityName");
CREATE INDEX "IX_AuditLogs_Timestamp" ON "AuditLogs" ("Timestamp");
CREATE INDEX "IX_AppLogs_Level" ON "AppLogs" ("Level");
CREATE INDEX "IX_AppLogs_Timestamp" ON "AppLogs" ("Timestamp");

-- JSONB Indexes for Properties
CREATE INDEX "IX_AppLogs_Properties" ON "AppLogs" USING GIN ("Properties");
```

## API Endpoint Specifications

### Authentication Endpoints
```
POST /api/v1/auth/login
Content-Type: application/json
Request: { username: string, password: string }
Response: { token: string, username: string }
Status Codes: 200 (Success), 401 (Unauthorized)
```

### Product Endpoints
```
GET /api/v1/products
Authorization: None (Public)
Response: ApiResponse<ProductListDto>
Status Codes: 200 (Success)

GET /api/v1/products/{id}
Authorization: Bearer Token
Response: ApiResponse<ProductDto>
Status Codes: 200 (Success), 404 (Not Found)

POST /api/v1/products
Authorization: Bearer Token
Content-Type: application/json
Request: ProductCreateDto
Response: ApiResponse<ProductDto>
Status Codes: 201 (Created), 400 (Bad Request)

PUT /api/v1/products/{id}
Authorization: Bearer Token
Content-Type: application/json
Request: ProductUpdateDto
Response: ApiResponse<ProductDto>
Status Codes: 200 (Success), 404 (Not Found)

DELETE /api/v1/products/{id}
Authorization: Bearer Token
Response: ApiResponse<boolean>
Status Codes: 200 (Success), 404 (Not Found)
```

### Admin Endpoints
```
GET /api/users
Authorization: Bearer Token (Admin Role)
Response: ApiResponse<UserDto[]>

GET /api/roles
Authorization: Bearer Token (Admin Role)
Response: ApiResponse<RoleDto[]>

GET /api/logs/app-logs
Authorization: Bearer Token (Admin Role)
Query Parameters: page, pageSize, level
Response: PagedResponse<AppLogDto>

GET /api/logs/audit-logs
Authorization: Bearer Token (Admin Role)
Query Parameters: page, pageSize, entityName, userId
Response: PagedResponse<AuditLogDto>
```

## Data Transfer Objects (DTOs)

### Product DTOs
```csharp
public record ProductDto(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    string? ImageUrl,
    string? ImageBase64,
    DateTime CreatedAt
);

public record ProductCreateDto(
    string Name,
    string? Description,
    decimal Price,
    string? ImageUrl,
    string? ImageBase64
);

public record ProductUpdateDto(
    string Name,
    string? Description,
    decimal Price,
    string? ImageUrl,
    string? ImageBase64
);
```

### User DTOs
```csharp
public record UserDto(
    int Id,
    string Username,
    string Email,
    bool IsActive,
    DateTime CreatedAt,
    List<string> Roles
);

public record LoginDto(
    string Username,
    string Password
);

public record AuthResponseDto(
    string Token,
    string Username
);
```

## Error Handling Specifications

### API Error Responses
```csharp
// Validation Error (400)
{
    "title": "Validation Error",
    "status": 400,
    "errors": {
        "Name": ["The Name field is required."],
        "Price": ["The Price field must be greater than 0."]
    }
}

// Unauthorized (401)
{
    "message": "Invalid credentials"
}

// Forbidden (403)
{
    "message": "Access denied. Admin role required."
}

// Not Found (404)
{
    "message": "Product not found"
}

// Internal Server Error (500)
{
    "message": "An error occurred while processing your request"
}
```

### React Error Boundaries
```typescript
interface ErrorBoundaryState {
    hasError: boolean;
    error?: Error;
}

class ErrorBoundary extends Component<PropsWithChildren, ErrorBoundaryState> {
    constructor(props: PropsWithChildren) {
        super(props);
        this.state = { hasError: false };
    }

    static getDerivedStateFromError(error: Error): ErrorBoundaryState {
        return { hasError: true, error };
    }

    componentDidCatch(error: Error, errorInfo: ErrorInfo) {
        console.error('Error caught by boundary:', error, errorInfo);
    }
}
```

## Deployment Specifications

### System Requirements
```
Production Server:
- CPU: 2+ cores
- RAM: 4GB minimum, 8GB recommended
- Storage: 20GB SSD
- OS: Windows Server 2019+, Ubuntu 20.04+, or Docker

Development Environment:
- CPU: 2+ cores
- RAM: 8GB minimum
- Storage: 10GB free space
- OS: Windows 10+, macOS 10.15+, Ubuntu 18.04+
```

### Environment Variables
```bash
# API Environment Variables
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=https://0.0.0.0:443;http://0.0.0.0:80
ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=productmanager;Username=postgres;Password=root"
Jwt__SecretKey="your-256-bit-secret-key"
Jwt__ExpirationMinutes=60

# React Environment Variables
VITE_API_BASE_URL=https://api.yourdomain.com/api/v1
VITE_APP_NAME=ProductApp
VITE_APP_VERSION=1.0.1
```

## Monitoring & Logging Specifications

### Structured Logging Format
```json
{
    "timestamp": "2024-01-01T10:00:00.000Z",
    "level": "Information",
    "message": "User authenticated successfully",
    "properties": {
        "UserId": 1,
        "Username": "admin",
        "RequestPath": "/api/v1/auth/login",
        "RequestMethod": "POST",
        "StatusCode": 200,
        "Duration": 150
    }
}
```

### Performance Metrics
```csharp
// API Metrics
- Request duration histogram
- Request count by endpoint
- Error rate by endpoint
- Database query duration
- Memory usage
- CPU usage

// React Metrics
- Page load time
- Component render time
- API call duration
- Bundle size
- Cache hit rate
```

## Security Specifications

### Authentication Flow
1. User submits credentials to `/api/v1/auth/login`
2. Server validates credentials against database
3. Server generates JWT token with user claims
4. Token returned to client with expiration
5. Client stores token in localStorage
6. Client includes token in Authorization header
7. Server validates token on each request
8. Token expires after configured time

### Authorization Matrix
```
Endpoint                    | Public | Authenticated | Admin
---------------------------|--------|---------------|-------
GET /api/v1/products       |   ✓    |       ✓       |   ✓
GET /api/v1/products/{id}  |   ✗    |       ✓       |   ✓
POST /api/v1/products      |   ✗    |       ✓       |   ✓
PUT /api/v1/products/{id}  |   ✗    |       ✓       |   ✓
DELETE /api/v1/products/{id}|   ✗    |       ✓       |   ✓
GET /api/users             |   ✗    |       ✗       |   ✓
GET /api/roles             |   ✗    |       ✗       |   ✓
GET /api/logs/*            |   ✗    |       ✗       |   ✓
```

### Data Validation Rules
```csharp
// Product Validation
Name: Required, MaxLength(255)
Description: Optional, MaxLength(1000)
Price: Required, Range(0.01, 999999.99)
ImageUrl: Optional, Url, MaxLength(500)

// User Validation
Username: Required, MinLength(3), MaxLength(100), Unique
Email: Required, EmailAddress, MaxLength(255), Unique
Password: Required, MinLength(8), ComplexPassword
```