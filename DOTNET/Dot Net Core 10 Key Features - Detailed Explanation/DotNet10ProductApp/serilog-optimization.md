# Serilog Optimization Guide

## ✅ Log Rotation
- **Daily rotation**: `rollingInterval: RollingInterval.Day`
- **Size-based rotation**: `fileSizeLimitBytes: 10_485_760` (10MB)
- **Automatic rollover**: `rollOnFileSizeLimit: true`

## ✅ Archive Logs
- **PowerShell script**: `log-cleanup.ps1`
- **Archive after**: 7 days
- **Compression**: ZIP format
- **Automated scheduling**: Windows Task Scheduler

## ✅ Delete Older Logs
- **Retention period**: 30 days for regular logs, 90 days for errors
- **Automatic cleanup**: `retainedFileCountLimit`
- **Archive retention**: 30 days

## ✅ ELK Stack Integration
- **Elasticsearch**: Direct sink integration
- **Kibana**: Dashboard and visualization
- **Filebeat**: Log shipping
- **Docker Compose**: Complete ELK setup

## Required NuGet Packages
```xml
<PackageReference Include="Serilog.AspNetCore" Version="7.0.0" />
<PackageReference Include="Serilog.Sinks.Elasticsearch" Version="9.0.3" />
<PackageReference Include="Serilog.Enrichers.Environment" Version="2.3.0" />
<PackageReference Include="Serilog.Enrichers.Thread" Version="3.1.0" />
```

## Setup Commands
```bash
# Start ELK Stack
docker-compose -f docker-compose.elk.yml up -d

# Run log cleanup
powershell -ExecutionPolicy Bypass -File log-cleanup.ps1

# Schedule cleanup (Windows)
schtasks /create /tn "LogCleanup" /tr "powershell -File C:\path\to\log-cleanup.ps1" /sc daily /st 02:00
```