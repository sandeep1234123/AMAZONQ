# ProductApp Setup Manual

## Prerequisites

### Required Software
- **.NET 10 SDK** - Download from Microsoft
- **PostgreSQL 13+** - Database server
- **Node.js 18+** - JavaScript runtime
- **Git** - Version control
- **Visual Studio Code** - Recommended IDE

### System Requirements
- **OS**: Windows 10/11, macOS, Linux
- **RAM**: 8GB minimum, 16GB recommended
- **Storage**: 5GB free space
- **Network**: Internet connection for packages

## Database Setup

### 1. Install PostgreSQL
```bash
# Windows (using Chocolatey)
choco install postgresql

# macOS (using Homebrew)
brew install postgresql

# Ubuntu/Debian
sudo apt-get install postgresql postgresql-contrib
```

### 2. Create Database
```sql
-- Connect to PostgreSQL
psql -U postgres

-- Create database
CREATE DATABASE productmanager;

-- Create user (optional)
CREATE USER productapp WITH PASSWORD 'your_password';
GRANT ALL PRIVILEGES ON DATABASE productmanager TO productapp;
```

### 3. Configure Connection String
```json
// appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=productmanager;Username=postgres;Password=root"
  }
}
```

## API Setup (.NET 10)

### 1. Navigate to API Directory
```bash
cd "D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\API"
```

### 2. Restore Packages
```bash
dotnet restore ProductApp.API.csproj
```

### 3. Update Database
```bash
dotnet ef database update
```

### 4. Run API
```bash
dotnet run --project ProductApp.API.csproj
```

### 5. Verify API
- **Swagger UI**: https://localhost:7092/swagger
- **Health Check**: https://localhost:7092/health
- **Version**: https://localhost:7092/api/version

## React UI Setup

### 1. Navigate to React Directory
```bash
cd "D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\React\product-app-ui"
```

### 2. Install Dependencies
```bash
npm install
```

### 3. Start Development Server
```bash
npm run dev
```

### 4. Verify React App
- **URL**: http://localhost:3000
- **Login**: admin / admin@123

## Production Deployment

### API Deployment

#### 1. Build for Production
```bash
dotnet publish -c Release -o ./publish
```

#### 2. Configure Production Settings
```json
// appsettings.Production.json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Host=prod-server;Database=productmanager_prod;Username=prod_user;Password=secure_password"
  }
}
```

#### 3. Deploy to Server
```bash
# Copy files to server
scp -r ./publish user@server:/var/www/productapp

# Set environment
export ASPNETCORE_ENVIRONMENT=Production

# Run application
dotnet ProductApp.API.dll
```

### React Deployment

#### 1. Build for Production
```bash
npm run build
```

#### 2. Configure API Base URL
```typescript
// Update API base URL for production
const API_BASE_URL = 'https://your-api-domain.com/api/v1';
```

#### 3. Deploy to Web Server
```bash
# Copy dist folder to web server
scp -r ./dist user@server:/var/www/html/productapp
```

## Docker Deployment

### API Dockerfile
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY ./publish .
EXPOSE 80
ENTRYPOINT ["dotnet", "ProductApp.API.dll"]
```

### React Dockerfile
```dockerfile
FROM node:18-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm install
COPY . .
RUN npm run build

FROM nginx:alpine
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
```

### Docker Compose
```yaml
version: '3.8'
services:
  api:
    build: ./API
    ports:
      - "5000:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
    depends_on:
      - postgres
  
  ui:
    build: ./React/product-app-ui
    ports:
      - "3000:80"
  
  postgres:
    image: postgres:13
    environment:
      POSTGRES_DB: productmanager
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: root
    volumes:
      - postgres_data:/var/lib/postgresql/data

volumes:
  postgres_data:
```

## Troubleshooting

### Common API Issues

#### Database Connection Failed
```bash
# Check PostgreSQL service
sudo systemctl status postgresql

# Test connection
psql -h localhost -U postgres -d productmanager

# Update connection string
# Verify credentials and database name
```

#### Port Already in Use
```bash
# Find process using port
netstat -ano | findstr :7092

# Kill process
taskkill /PID <process_id> /F

# Or change port in launchSettings.json
```

#### SSL Certificate Issues
```bash
# Trust development certificate
dotnet dev-certs https --trust

# Or disable HTTPS in development
# Remove https URL from launchSettings.json
```

### Common React Issues

#### Node Modules Issues
```bash
# Clear cache and reinstall
rm -rf node_modules package-lock.json
npm cache clean --force
npm install
```

#### API Connection Issues
```bash
# Check API is running
curl https://localhost:7092/api/version

# Verify CORS settings in API
# Check network tab in browser dev tools
```

#### Build Failures
```bash
# Check TypeScript errors
npm run type-check

# Clear Vite cache
rm -rf node_modules/.vite
npm run dev
```

## Environment Configuration

### Development Environment
```bash
# API
ASPNETCORE_ENVIRONMENT=Development
ASPNETCORE_URLS=https://localhost:7092;http://localhost:5092

# React
VITE_API_BASE_URL=https://localhost:7092/api/v1
```

### Production Environment
```bash
# API
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=https://0.0.0.0:443;http://0.0.0.0:80

# React
VITE_API_BASE_URL=https://your-api-domain.com/api/v1
```

## Security Configuration

### JWT Configuration
```json
{
  "Jwt": {
    "SecretKey": "your-256-bit-secret-key-here-minimum-32-characters",
    "ExpirationMinutes": 60,
    "Issuer": "ProductApp",
    "Audience": "ProductApp-Users"
  }
}
```

### CORS Configuration
```csharp
services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "https://your-domain.com")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
```

## Performance Tuning

### API Optimizations
```csharp
// Connection pooling
services.AddDbContext<ProductAppDbContext>(options =>
    options.UseNpgsql(connectionString, npgsqlOptions =>
        npgsqlOptions.CommandTimeout(30)));

// Response compression
services.AddResponseCompression();

// Output caching
services.AddOutputCache();
```

### React Optimizations
```typescript
// Code splitting
const Dashboard = lazy(() => import('./components/Dashboard'));

// Memoization
const ProductCard = memo(({ product, onEdit, onDelete }) => {
  // Component implementation
});

// Virtual scrolling for large lists
import { FixedSizeList as List } from 'react-window';
```

## Monitoring & Logging

### API Logging
```json
{
  "Serilog": {
    "MinimumLevel": "Information",
    "WriteTo": [
      {
        "Name": "Console"
      },
      {
        "Name": "PostgreSQL",
        "Args": {
          "connectionString": "connection_string",
          "tableName": "AppLogs"
        }
      }
    ]
  }
}
```

### React Error Tracking
```typescript
// Error boundary
class ErrorBoundary extends Component {
  componentDidCatch(error, errorInfo) {
    // Log to monitoring service
    console.error('React Error:', error, errorInfo);
  }
}

// Global error handler
window.addEventListener('unhandledrejection', event => {
  console.error('Unhandled promise rejection:', event.reason);
});
```