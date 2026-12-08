# 🚀 Deployment Guide

## Production Deployment Checklist

### Prerequisites
- [ ] .NET 8 Runtime installed on server
- [ ] PostgreSQL database server
- [ ] Web server (IIS, Nginx, or Apache)
- [ ] SSL certificate for HTTPS
- [ ] Environment variables configured

## Backend Deployment (.NET 8 API)

### 1. Build and Publish

```bash
# Navigate to API project
cd API/API/ProductManager.API

# Publish for production
dotnet publish -c Release -o ./publish --self-contained false

# Or with self-contained deployment
dotnet publish -c Release -o ./publish --self-contained true -r linux-x64
```

### 2. Environment Configuration

Create `appsettings.Production.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Host=your-db-server;Port=5432;Database=amazondemo;Username=your-user;Password=your-password"
  },
  "AllowedHosts": "yourdomain.com,www.yourdomain.com",
  "Serilog": {
    "MinimumLevel": {
      "Default": "Warning"
    },
    "WriteTo": [
      {
        "Name": "File",
        "Args": {
          "path": "/var/log/productmanager/log-.txt",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 30
        }
      }
    ]
  }
}
```

### 3. Database Migration

```bash
# Run migrations on production database
dotnet ef database update --connection "Host=prod-server;Database=amazondemo;Username=user;Password=pass"

# Or use migration scripts
dotnet ef migrations script --output migration.sql
```

### 4. Systemd Service (Linux)

Create `/etc/systemd/system/productmanager.service`:
```ini
[Unit]
Description=ProductManager API
After=network.target

[Service]
Type=notify
ExecStart=/usr/bin/dotnet /var/www/productmanager/ProductManager.API.dll
Restart=always
RestartSec=10
KillSignal=SIGINT
SyslogIdentifier=productmanager
User=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false
WorkingDirectory=/var/www/productmanager

[Install]
WantedBy=multi-user.target
```

Enable and start the service:
```bash
sudo systemctl enable productmanager
sudo systemctl start productmanager
sudo systemctl status productmanager
```

### 5. Nginx Configuration

Create `/etc/nginx/sites-available/productmanager`:
```nginx
server {
    listen 80;
    server_name api.yourdomain.com;
    return 301 https://$server_name$request_uri;
}

server {
    listen 443 ssl http2;
    server_name api.yourdomain.com;

    ssl_certificate /path/to/your/certificate.crt;
    ssl_certificate_key /path/to/your/private.key;

    location / {
        proxy_pass http://localhost:5000;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection keep-alive;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_cache_bypass $http_upgrade;
    }
}
```

Enable the site:
```bash
sudo ln -s /etc/nginx/sites-available/productmanager /etc/nginx/sites-enabled/
sudo nginx -t
sudo systemctl reload nginx
```

## Frontend Deployment (React)

### 1. Build for Production

```bash
# Navigate to React project
cd React/product-manager-ui

# Install dependencies
npm ci --only=production

# Build for production
npm run build
```

### 2. Environment Configuration

Create `.env.production`:
```env
VITE_API_BASE_URL=https://api.yourdomain.com/api
VITE_APP_TITLE=ProductManager
```

### 3. Static File Hosting

#### Option A: Nginx Static Files
```nginx
server {
    listen 80;
    server_name yourdomain.com www.yourdomain.com;
    return 301 https://$server_name$request_uri;
}

server {
    listen 443 ssl http2;
    server_name yourdomain.com www.yourdomain.com;

    ssl_certificate /path/to/your/certificate.crt;
    ssl_certificate_key /path/to/your/private.key;

    root /var/www/productmanager-ui/dist;
    index index.html;

    # Handle client-side routing
    location / {
        try_files $uri $uri/ /index.html;
    }

    # Cache static assets
    location ~* \.(js|css|png|jpg|jpeg|gif|ico|svg)$ {
        expires 1y;
        add_header Cache-Control "public, immutable";
    }

    # Security headers
    add_header X-Frame-Options "SAMEORIGIN" always;
    add_header X-XSS-Protection "1; mode=block" always;
    add_header X-Content-Type-Options "nosniff" always;
    add_header Referrer-Policy "no-referrer-when-downgrade" always;
    add_header Content-Security-Policy "default-src 'self' https: data: 'unsafe-inline'" always;
}
```

#### Option B: CDN Deployment (AWS CloudFront)
```bash
# Upload build files to S3
aws s3 sync dist/ s3://your-bucket-name --delete

# Invalidate CloudFront cache
aws cloudfront create-invalidation --distribution-id YOUR_DISTRIBUTION_ID --paths "/*"
```

## Docker Deployment

### 1. Backend Dockerfile

Create `API/API/ProductManager.API/Dockerfile`:
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["API/API/ProductManager.API/ProductManager.API.csproj", "API/API/ProductManager.API/"]
COPY ["API/Application/ProductManager.Application/ProductManager.Application.csproj", "API/Application/ProductManager.Application/"]
COPY ["API/Infrastructure/ProductManager.Infrastructure/ProductManager.Infrastructure.csproj", "API/Infrastructure/ProductManager.Infrastructure/"]
COPY ["API/Domain/ProductManager.Domain/ProductManager.Domain.csproj", "API/Domain/ProductManager.Domain/"]

RUN dotnet restore "API/API/ProductManager.API/ProductManager.API.csproj"
COPY . .
WORKDIR "/src/API/API/ProductManager.API"
RUN dotnet build "ProductManager.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ProductManager.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ProductManager.API.dll"]
```

### 2. Frontend Dockerfile

Create `React/product-manager-ui/Dockerfile`:
```dockerfile
# Build stage
FROM node:18-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci --only=production
COPY . .
RUN npm run build

# Production stage
FROM nginx:alpine
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/nginx.conf
EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
```

Create `React/product-manager-ui/nginx.conf`:
```nginx
events {
    worker_connections 1024;
}

http {
    include /etc/nginx/mime.types;
    default_type application/octet-stream;

    server {
        listen 80;
        server_name localhost;
        root /usr/share/nginx/html;
        index index.html;

        location / {
            try_files $uri $uri/ /index.html;
        }

        location ~* \.(js|css|png|jpg|jpeg|gif|ico|svg)$ {
            expires 1y;
            add_header Cache-Control "public, immutable";
        }
    }
}
```

### 3. Docker Compose

Create `docker-compose.yml`:
```yaml
version: '3.8'

services:
  database:
    image: postgres:15
    environment:
      POSTGRES_DB: amazondemo
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: your-secure-password
    volumes:
      - postgres_data:/var/lib/postgresql/data
      - ./Database/setup.sql:/docker-entrypoint-initdb.d/setup.sql
    ports:
      - "5432:5432"
    networks:
      - productmanager-network

  api:
    build:
      context: .
      dockerfile: API/API/ProductManager.API/Dockerfile
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=Host=database;Port=5432;Database=amazondemo;Username=postgres;Password=your-secure-password
    ports:
      - "5000:80"
    depends_on:
      - database
    networks:
      - productmanager-network

  frontend:
    build:
      context: React/product-manager-ui
      dockerfile: Dockerfile
    ports:
      - "3000:80"
    depends_on:
      - api
    networks:
      - productmanager-network

volumes:
  postgres_data:

networks:
  productmanager-network:
    driver: bridge
```

Run with Docker Compose:
```bash
docker-compose up -d
```

## Kubernetes Deployment

### 1. Database Deployment

Create `k8s/postgres-deployment.yaml`:
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: postgres
spec:
  replicas: 1
  selector:
    matchLabels:
      app: postgres
  template:
    metadata:
      labels:
        app: postgres
    spec:
      containers:
      - name: postgres
        image: postgres:15
        env:
        - name: POSTGRES_DB
          value: amazondemo
        - name: POSTGRES_USER
          value: postgres
        - name: POSTGRES_PASSWORD
          valueFrom:
            secretKeyRef:
              name: postgres-secret
              key: password
        ports:
        - containerPort: 5432
        volumeMounts:
        - name: postgres-storage
          mountPath: /var/lib/postgresql/data
      volumes:
      - name: postgres-storage
        persistentVolumeClaim:
          claimName: postgres-pvc
---
apiVersion: v1
kind: Service
metadata:
  name: postgres-service
spec:
  selector:
    app: postgres
  ports:
  - port: 5432
    targetPort: 5432
```

### 2. API Deployment

Create `k8s/api-deployment.yaml`:
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: productmanager-api
spec:
  replicas: 3
  selector:
    matchLabels:
      app: productmanager-api
  template:
    metadata:
      labels:
        app: productmanager-api
    spec:
      containers:
      - name: api
        image: your-registry/productmanager-api:latest
        env:
        - name: ASPNETCORE_ENVIRONMENT
          value: Production
        - name: ConnectionStrings__DefaultConnection
          value: Host=postgres-service;Port=5432;Database=amazondemo;Username=postgres;Password=your-password
        ports:
        - containerPort: 80
        livenessProbe:
          httpGet:
            path: /health
            port: 80
          initialDelaySeconds: 30
          periodSeconds: 10
        readinessProbe:
          httpGet:
            path: /health/ready
            port: 80
          initialDelaySeconds: 5
          periodSeconds: 5
---
apiVersion: v1
kind: Service
metadata:
  name: productmanager-api-service
spec:
  selector:
    app: productmanager-api
  ports:
  - port: 80
    targetPort: 80
  type: LoadBalancer
```

### 3. Frontend Deployment

Create `k8s/frontend-deployment.yaml`:
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: productmanager-frontend
spec:
  replicas: 2
  selector:
    matchLabels:
      app: productmanager-frontend
  template:
    metadata:
      labels:
        app: productmanager-frontend
    spec:
      containers:
      - name: frontend
        image: your-registry/productmanager-frontend:latest
        ports:
        - containerPort: 80
---
apiVersion: v1
kind: Service
metadata:
  name: productmanager-frontend-service
spec:
  selector:
    app: productmanager-frontend
  ports:
  - port: 80
    targetPort: 80
  type: LoadBalancer
```

Deploy to Kubernetes:
```bash
kubectl apply -f k8s/
```

## Monitoring and Logging

### 1. Application Insights (Azure)

Add to `Program.cs`:
```csharp
builder.Services.AddApplicationInsightsTelemetry();
```

### 2. Prometheus Metrics

Add metrics endpoint:
```csharp
app.MapPrometheusScrapingEndpoint();
```

### 3. Health Checks

Add health checks:
```csharp
builder.Services.AddHealthChecks()
    .AddNpgSql(connectionString)
    .AddCheck("api", () => HealthCheckResult.Healthy());

app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
```

## Security Hardening

### 1. API Security Headers

```csharp
app.Use(async (context, next) =>
{
    context.Response.Headers.Add("X-Frame-Options", "DENY");
    context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");
    await next();
});
```

### 2. Rate Limiting

```csharp
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("api", limiterOptions =>
    {
        limiterOptions.PermitLimit = 100;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
    });
});

app.UseRateLimiter();
```

### 3. HTTPS Enforcement

```csharp
app.UseHttpsRedirection();
app.UseHsts();
```

## Performance Optimization

### 1. Response Compression

```csharp
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<GzipCompressionProvider>();
});

app.UseResponseCompression();
```

### 2. Response Caching

```csharp
builder.Services.AddResponseCaching();
app.UseResponseCaching();

// In endpoints
.CacheOutput(TimeSpan.FromMinutes(5))
```

### 3. Database Connection Pooling

```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(3);
    }));
```

## Backup and Recovery

### 1. Database Backup

```bash
# Create backup
pg_dump -h localhost -U postgres -d amazondemo > backup_$(date +%Y%m%d_%H%M%S).sql

# Restore backup
psql -h localhost -U postgres -d amazondemo < backup_20240101_120000.sql
```

### 2. Automated Backup Script

```bash
#!/bin/bash
BACKUP_DIR="/backups/productmanager"
DATE=$(date +%Y%m%d_%H%M%S)
BACKUP_FILE="$BACKUP_DIR/backup_$DATE.sql"

mkdir -p $BACKUP_DIR
pg_dump -h localhost -U postgres -d amazondemo > $BACKUP_FILE
gzip $BACKUP_FILE

# Keep only last 30 days of backups
find $BACKUP_DIR -name "backup_*.sql.gz" -mtime +30 -delete
```

## Troubleshooting

### Common Issues

1. **Database Connection Issues**:
   - Check connection string
   - Verify database server is running
   - Check firewall settings

2. **CORS Issues**:
   - Verify CORS policy configuration
   - Check allowed origins

3. **SSL Certificate Issues**:
   - Verify certificate validity
   - Check certificate chain

4. **Performance Issues**:
   - Check database query performance
   - Monitor memory usage
   - Review application logs

### Monitoring Commands

```bash
# Check API status
curl -f https://api.yourdomain.com/health

# Check logs
sudo journalctl -u productmanager -f

# Check resource usage
htop
df -h
free -m

# Check database connections
sudo -u postgres psql -c "SELECT * FROM pg_stat_activity;"
```

This deployment guide provides comprehensive instructions for deploying the ProductManager application in various environments, from simple VPS hosting to enterprise Kubernetes clusters.