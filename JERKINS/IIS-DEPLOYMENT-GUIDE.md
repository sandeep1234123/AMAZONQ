# IIS Deployment Guide for .NET 10 Application

## 📋 Prerequisites

### 1. Install Required Components

#### ASP.NET Core Hosting Bundle
Download and install from: https://dotnet.microsoft.com/download/dotnet/10.0
- Choose "Hosting Bundle" for Windows
- This includes ASP.NET Core Runtime and IIS support

#### IIS Features (Windows Server/Windows 10/11)
Enable these features in Windows:
```
- Internet Information Services
  - Web Management Tools
    - IIS Management Console
  - World Wide Web Services
    - Application Development Features
      - ASP.NET 4.8
      - .NET Extensibility 4.8
    - Common HTTP Features
      - Default Document
      - Directory Browsing
      - HTTP Errors
      - Static Content
    - Health and Diagnostics
      - HTTP Logging
    - Performance Features
      - Static Content Compression
      - Dynamic Content Compression
    - Security
      - Request Filtering
```

## 🚀 Deployment Steps

### Method 1: Automated Deployment (Recommended)

1. **Run as Administrator**
   ```cmd
   Right-click Command Prompt → Run as Administrator
   cd D:\AMAZONQ1\JERKINS
   publish-to-iis.bat
   ```

2. **Verify Deployment**
   - Open browser: http://localhost:8080
   - Check Swagger: http://localhost:8080/swagger

### Method 2: Manual Deployment

#### Step 1: Publish Application
```cmd
cd "D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\API"
dotnet publish ProductApp.API.csproj -c Release -o "D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish\API 1.0.2" --self-contained false -r win-x64
```

#### Step 2: Copy web.config
```cmd
copy "D:\AMAZONQ1\JERKINS\web.config" "D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish\API 1.0.2\"
```

#### Step 3: Create Application Pool
1. Open IIS Manager
2. Right-click "Application Pools" → Add Application Pool
3. Settings:
   - Name: `ProductAppPool`
   - .NET CLR Version: `No Managed Code`
   - Managed Pipeline Mode: `Integrated`
   - Start immediately: ✓

#### Step 4: Create Website
1. Right-click "Sites" → Add Website
2. Settings:
   - Site name: `ProductApp.API`
   - Application pool: `ProductAppPool`
   - Physical path: `D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish\API 1.0.2`
   - Binding:
     - Type: http
     - IP: All Unassigned
     - Port: 8080
     - Host name: (leave empty)

#### Step 5: Set Permissions
```cmd
icacls "D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish\API 1.0.2" /grant "IIS AppPool\ProductAppPool:(OI)(CI)F" /T
```

#### Step 6: Start Website
1. In IIS Manager, select the website
2. Click "Start" in the Actions panel

## 🔧 Configuration

### Application Pool Settings

**Advanced Settings:**
- Enable 32-Bit Applications: `False`
- Managed Pipeline Mode: `Integrated`
- .NET CLR Version: `No Managed Code`
- Start Mode: `AlwaysRunning`
- Idle Time-out (minutes): `20`
- Regular Time Interval (minutes): `1740` (29 hours)

**Process Model:**
- Identity: `ApplicationPoolIdentity`
- Load User Profile: `True`

### Website Settings

**Basic Settings:**
- Physical Path: `D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish\API 1.0.2`
- Application Pool: `ProductAppPool`

**Bindings:**
- HTTP: Port 8080
- HTTPS: Port 443 (if SSL configured)

## 🔒 SSL/HTTPS Configuration (Optional)

### 1. Create Self-Signed Certificate
```powershell
New-SelfSignedCertificate -DnsName "localhost" -CertStoreLocation "cert:\LocalMachine\My"
```

### 2. Add HTTPS Binding
1. In IIS Manager, select website
2. Click "Bindings" → Add
3. Type: https
4. Port: 443
5. SSL Certificate: Select your certificate

### 3. Update web.config
Uncomment HTTPS redirect rule in web.config

## 📊 Monitoring & Logs

### Application Logs
Location: `D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish\API 1.0.2\logs\`

### IIS Logs
Location: `C:\inetpub\logs\LogFiles\W3SVC[site-id]\`

### Event Viewer
- Windows Logs → Application
- Filter by Source: "IIS AspNetCore Module"

## 🔍 Troubleshooting

### Issue: 500.19 Error
**Solution:** Install ASP.NET Core Hosting Bundle and restart IIS
```cmd
iisreset
```

### Issue: 502.5 Error
**Solution:** Check application logs, verify .NET 10 runtime installed
```cmd
dotnet --list-runtimes
```

### Issue: 403 Forbidden
**Solution:** Set correct permissions
```cmd
icacls "D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish\API 1.0.2" /grant "IIS AppPool\ProductAppPool:(OI)(CI)F" /T
```

### Issue: Application Pool Crashes
**Solution:** Check Event Viewer and application logs
1. Open Event Viewer
2. Windows Logs → Application
3. Look for errors from "IIS AspNetCore Module"

## 🔄 Update Deployment

### Zero-Downtime Update
1. Stop Application Pool
   ```cmd
   %systemroot%\system32\inetsrv\appcmd stop apppool /apppool.name:ProductAppPool
   ```

2. Copy new files
   ```cmd
   xcopy /E /Y "new-publish-path\*" "D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish\API 1.0.2\"
   ```

3. Start Application Pool
   ```cmd
   %systemroot%\system32\inetsrv\appcmd start apppool /apppool.name:ProductAppPool
   ```

## 🎯 URLs After Deployment

- **API Base**: http://localhost:8080
- **Swagger UI**: http://localhost:8080/swagger
- **Health Check**: http://localhost:8080/health
- **Products API**: http://localhost:8080/api/v1/products

## 📝 Version Information

Current Version: **1.0.2**

Check deployed version:
```
http://localhost:8080/api/v1/products
```

Version file location:
```
D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish\API 1.0.2\version.txt
```

## 🛡️ Security Best Practices

1. **Use HTTPS in Production**
2. **Set appropriate file permissions**
3. **Enable request filtering**
4. **Configure CORS properly**
5. **Use strong authentication**
6. **Keep runtime updated**
7. **Monitor logs regularly**

## 📞 Support

For issues:
1. Check application logs
2. Check IIS logs
3. Check Event Viewer
4. Verify prerequisites installed
5. Ensure correct permissions