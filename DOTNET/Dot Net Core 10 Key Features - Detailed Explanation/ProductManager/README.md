# 🚀 ProductManager - Complete .NET 8 + React Application

A modern, production-ready application demonstrating the latest .NET 8 backend features with a React TypeScript frontend and PostgreSQL database.

## 🏗️ Architecture Overview

This application follows **Clean Architecture** principles with clear separation of concerns:

```
ProductManager/
├── API/                    # Clean Architecture Backend
│   ├── Domain/            # Core business entities and interfaces
│   ├── Application/       # Business logic and DTOs
│   ├── Infrastructure/    # Data access and external services
│   └── API/              # Web API controllers and endpoints
├── React/                 # Modern React Frontend
│   └── product-manager-ui/
├── Database/             # Database scripts and migrations
└── Docs/                # Documentation
```

## 🔷 🟦 BACKEND FEATURES (.NET 8)

### Modern .NET 8 Features Implemented:

1. **Minimal APIs with Typed Results**
   - Route groups for organized endpoints
   - Typed responses with `Results<T>` 
   - Built-in OpenAPI integration

2. **Primary Constructors**
   - Used in DbContext, services, and repositories
   - Cleaner, more concise code

3. **Collection Expressions**
   - Modern collection initialization syntax
   - Used throughout the application

4. **Record Types**
   - DTOs implemented as immutable records
   - Better performance and thread safety

5. **Global Exception Handling**
   - `IExceptionHandler` interface implementation
   - Centralized error handling

6. **Endpoint Filters**
   - Validation filters for request processing
   - Reusable across endpoints

7. **Enhanced Dependency Injection**
   - Service registration extensions
   - Scoped lifetime management

8. **Structured Logging with Serilog**
   - File and console logging
   - Request/response logging

### Clean Architecture Implementation:

#### Domain Layer (`ProductManager.Domain`)
- **Entities**: Core business objects (Product, BaseEntity)
- **Interfaces**: Repository contracts
- **Common**: Shared domain logic

#### Application Layer (`ProductManager.Application`)
- **Services**: Business logic implementation
- **DTOs**: Data transfer objects using records
- **Validators**: FluentValidation rules
- **Mappings**: AutoMapper profiles

#### Infrastructure Layer (`ProductManager.Infrastructure`)
- **Data**: EF Core DbContext and configurations
- **Repositories**: Generic repository implementation
- **Extensions**: Service registration helpers

#### API Layer (`ProductManager.API`)
- **Endpoints**: Minimal API endpoint definitions
- **Middleware**: Global exception handling
- **Filters**: Validation and other cross-cutting concerns

## 🔷 🟥 FRONTEND FEATURES (React 18+)

### Modern React Features:

1. **Vite Build Tool**
   - Fast development server
   - Optimized production builds

2. **TypeScript Integration**
   - Full type safety
   - Better developer experience

3. **TanStack Query (React Query)**
   - Server state management
   - Caching and synchronization
   - Optimistic updates

4. **React Router v6**
   - Modern routing patterns
   - Nested routes with Outlet

5. **Tailwind CSS**
   - Utility-first styling
   - Responsive design
   - Custom component classes

6. **Heroicons**
   - Beautiful SVG icons
   - Consistent design language

7. **React Hot Toast**
   - Modern toast notifications
   - Customizable styling

### Component Architecture:

```
src/
├── components/           # Reusable UI components
│   ├── ProductCard.tsx
│   └── ProductForm.tsx
├── pages/               # Route components
│   ├── Dashboard.tsx
│   ├── ProductList.tsx
│   ├── CreateProduct.tsx
│   ├── EditProduct.tsx
│   └── ProductDetail.tsx
├── layout/              # Layout components
│   ├── Layout.tsx
│   ├── Sidebar.tsx
│   └── Header.tsx
├── hooks/               # Custom React hooks
│   └── useProducts.ts
├── services/            # API services
│   └── api.ts
├── types/               # TypeScript definitions
│   └── product.ts
└── utils/               # Utility functions
```

## 🔷 🗄 DATABASE (PostgreSQL)

### Database Configuration:
- **Host**: localhost
- **Port**: 5432
- **Database**: amazondemo
- **User**: postgres
- **Password**: root

### EF Core Features:
- **Code-First Migrations**
- **Automatic timestamp handling**
- **Index optimization**
- **Connection resilience**

## 🚀 Getting Started

### Prerequisites:
- .NET 8 SDK
- Node.js 18+
- PostgreSQL 12+

### 1. Database Setup:

```bash
# Create PostgreSQL database
createdb -U postgres amazondemo

# Or run the setup script
psql -U postgres -d amazondemo -f Database/setup.sql
```

### 2. Backend Setup:

```bash
# Navigate to API project
cd API/API/ProductManager.API

# Restore packages
dotnet restore

# Run database migrations
dotnet ef database update --project ../../Infrastructure/ProductManager.Infrastructure/ProductManager.Infrastructure.csproj

# Run the API
dotnet run
```

The API will be available at: `https://localhost:7000`

### 3. Frontend Setup:

```bash
# Navigate to React project
cd React/product-manager-ui

# Install dependencies
npm install

# Start development server
npm run dev
```

The React app will be available at: `http://localhost:5173`

## 📊 API Endpoints

### Products API:

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/products` | Get all products (with pagination/filtering) |
| GET | `/api/products/{id}` | Get product by ID |
| POST | `/api/products` | Create new product |
| PUT | `/api/products/{id}` | Update existing product |
| DELETE | `/api/products/{id}` | Delete product |
| GET | `/api/products/{id}/exists` | Check if product exists |

### Query Parameters for GET /api/products:
- `page`: Page number (default: 1)
- `pageSize`: Items per page (default: 10)
- `search`: Search term
- `category`: Filter by category
- `isActive`: Filter by active status
- `sortBy`: Sort field (name, price, createdAt)
- `ascending`: Sort direction (true/false)

## 🔧 Development Features

### Backend Development:
- **Hot Reload**: Automatic recompilation on file changes
- **Swagger UI**: Interactive API documentation at `/swagger`
- **Structured Logging**: Comprehensive request/response logging
- **Global Exception Handling**: Centralized error management
- **Validation**: FluentValidation with automatic error responses

### Frontend Development:
- **Hot Module Replacement**: Instant updates during development
- **React Query Devtools**: Debug server state
- **TypeScript**: Full type checking and IntelliSense
- **Responsive Design**: Mobile-first approach
- **Toast Notifications**: User feedback for all operations

## 🏗️ Architecture Decisions Explained

### Why Clean Architecture?
1. **Separation of Concerns**: Each layer has a single responsibility
2. **Testability**: Easy to unit test business logic
3. **Maintainability**: Changes in one layer don't affect others
4. **Flexibility**: Easy to swap implementations

### Why Minimal APIs?
1. **Performance**: Reduced overhead compared to controllers
2. **Simplicity**: Less boilerplate code
3. **Modern**: Latest .NET approach
4. **Testability**: Easy to test individual endpoints

### Why React Query?
1. **Server State Management**: Handles caching, synchronization
2. **Performance**: Reduces unnecessary API calls
3. **User Experience**: Loading states, error handling
4. **Developer Experience**: Powerful devtools

### Why PostgreSQL?
1. **Performance**: Excellent for complex queries
2. **Reliability**: ACID compliance
3. **Features**: Rich data types, indexing
4. **Scalability**: Handles large datasets well

## 🚀 Production Deployment

### Backend Deployment:
```bash
# Publish the application
dotnet publish -c Release -o ./publish

# Run with production settings
ASPNETCORE_ENVIRONMENT=Production dotnet ProductManager.API.dll
```

### Frontend Deployment:
```bash
# Build for production
npm run build

# Serve static files (dist folder)
```

### Environment Variables:
```bash
# Backend
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultConnection="Host=prod-db;Database=amazondemo;Username=user;Password=pass"

# Frontend
VITE_API_BASE_URL=https://api.yourdomain.com
```

## 📈 Performance Optimizations

### Backend:
- **EF Core**: Optimized queries with proper indexing
- **Caching**: Response caching for static data
- **Compression**: Response compression enabled
- **Connection Pooling**: Database connection optimization

### Frontend:
- **Code Splitting**: Lazy loading of routes
- **Bundle Optimization**: Vite's optimized bundling
- **Image Optimization**: Responsive images
- **Caching**: React Query caching strategies

## 🔒 Security Features

### Backend:
- **HTTPS**: Enforced in production
- **CORS**: Configured for specific origins
- **Input Validation**: FluentValidation rules
- **SQL Injection Prevention**: EF Core parameterized queries

### Frontend:
- **XSS Prevention**: React's built-in protection
- **CSRF Protection**: SameSite cookies
- **Content Security Policy**: Configured headers

## 🧪 Testing Strategy

### Backend Testing:
```bash
# Unit tests
dotnet test

# Integration tests
dotnet test --filter Category=Integration
```

### Frontend Testing:
```bash
# Unit tests
npm test

# E2E tests
npm run test:e2e
```

## 📚 Learning Resources

### .NET 8 Features:
- [Minimal APIs](https://docs.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis)
- [Primary Constructors](https://docs.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-12#primary-constructors)
- [Global Exception Handling](https://docs.microsoft.com/en-us/aspnet/core/fundamentals/error-handling)

### React Features:
- [React Query](https://tanstack.com/query/latest)
- [React Router](https://reactrouter.com/)
- [Tailwind CSS](https://tailwindcss.com/)

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests
5. Submit a pull request

## 📄 License

This project is licensed under the MIT License.

---

**Built with ❤️ using the latest .NET 8 and React technologies**