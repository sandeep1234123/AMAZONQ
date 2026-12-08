# ProductApp Documentation

## Overview
Comprehensive technical documentation for ProductApp - a modern full-stack application built with .NET 10 and React 18.

## Documentation Structure

### 📋 Core Documentation
- **[API_Architecture.md](./API_Architecture.md)** - .NET 10 API architecture, Clean Architecture pattern, technology stack
- **[React_Architecture.md](./React_Architecture.md)** - React 18 frontend architecture, component design, state management
- **[Setup_Manual.md](./Setup_Manual.md)** - Complete installation and configuration guide
- **[Technical_Specifications.md](./Technical_Specifications.md)** - Detailed technical specs, performance metrics, security

### 🎯 Presentation Materials
- **[ProductApp_Presentation.md](./ProductApp_Presentation.md)** - Complete presentation slides with talking points

## Quick Reference

### Technology Stack
- **Backend**: .NET 10, ASP.NET Core, Entity Framework Core, PostgreSQL
- **Frontend**: React 18, TypeScript, Vite, Axios
- **Authentication**: JWT Bearer tokens with role-based access
- **Documentation**: OpenAPI/Swagger, NSwag

### Key Features
- ✅ Clean Architecture with Repository pattern
- ✅ JWT authentication and role-based authorization
- ✅ Comprehensive audit logging system
- ✅ Responsive mobile-first React UI
- ✅ Real-time API integration with fallback data
- ✅ Production-ready deployment scripts

### Development URLs
- **API + Swagger**: https://localhost:7092/swagger
- **React UI**: http://localhost:3000
- **Default Login**: admin / admin@123

## Getting Started

### Prerequisites
- .NET 10 SDK
- PostgreSQL 13+
- Node.js 18+

### Quick Setup
```bash
# 1. API Setup
cd API
dotnet restore
dotnet ef database update
dotnet run

# 2. React Setup
cd React/product-app-ui
npm install
npm run dev
```

### Using Scripts
```bash
# Use organized build scripts
cd Scripts
Manager.bat  # Interactive menu

# Or run individual scripts
Development/API_Dev.bat      # Start API with Swagger
Development/React_Dev.bat    # Start React dev server
Build/API_Build_1.0.1.bat   # Build API for production
```

## Architecture Highlights

### Clean Architecture Layers
```
Presentation → Application → Infrastructure → Domain
Controllers    Services      Repositories    Entities
React UI       DTOs          DbContext       Interfaces
```

### Security Implementation
- PBKDF2 password hashing with salt
- JWT tokens with configurable expiration
- Role-based access control (Admin/User)
- Input validation and SQL injection prevention
- CORS configuration for cross-origin requests

### Performance Features
- Async/await throughout the application
- Database connection pooling
- Strategic indexing for query optimization
- React component memoization
- Bundle optimization with Vite

## API Endpoints Summary

### Public
- `POST /api/v1/auth/login` - Authentication
- `GET /api/v1/products` - Product catalog

### Authenticated
- `GET|POST|PUT|DELETE /api/v1/products/{id}` - Product CRUD

### Admin Only
- `/api/users` - User management
- `/api/roles` - Role management  
- `/api/logs/*` - Logging and audit

## Database Schema

### Core Tables
- **Products** - Product catalog with images
- **Users** - Authentication with password hashing
- **Roles** - Authorization system
- **UserRoles** - Many-to-many role assignments
- **AuditLogs** - Change tracking with old/new values
- **AppLogs** - Structured application logging

## Deployment Options

### Development
- Local PostgreSQL database
- .NET development server with hot reload
- Vite development server with HMR

### Production
- PostgreSQL with connection pooling
- Published .NET application
- Optimized React build bundle
- Docker containerization support

## Monitoring & Logging

### Application Logs
- Structured JSON logging with Serilog
- PostgreSQL sink for persistent storage
- Real-time log analysis via API endpoints
- Configurable log levels and retention

### Audit Logs
- Complete change tracking for all entities
- User action logging with timestamps
- Old/new value comparison in JSON format
- Admin dashboard for audit trail review

## Support & Troubleshooting

### Common Issues
- Database connection problems
- JWT token configuration
- CORS settings for React
- Port conflicts during development

### Resources
- Comprehensive setup manual with troubleshooting
- API documentation with cURL examples
- Architecture guides with technical details
- Organized scripts for common operations

---

**Version**: 1.0.1  
**Last Updated**: January 2024  
**Framework**: .NET 10 + React 18  
**Database**: PostgreSQL with comprehensive logging