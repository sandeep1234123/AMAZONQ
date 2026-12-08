@echo off
echo ========================================
echo    SAGA Architecture Startup Script
echo ========================================
echo.

echo 🐰 Starting RabbitMQ Server...
cd "C:\Program Files\RabbitMQ Server\rabbitmq_server-4.2.2\sbin"
start "RabbitMQ" rabbitmq-server.bat

echo ⏳ Waiting for RabbitMQ to start...
timeout /t 10 /nobreak > nul

echo.
echo 🔧 Building SAGA Orchestrator...
cd "D:\AMAZONQ1\DOTNET\Architecture - Design Pattern\Saga Architecture\SagaArchitectureComplete\src\Services\SagaOrchestrator"
dotnet build

if %ERRORLEVEL% neq 0 (
    echo ❌ Build failed!
    pause
    exit /b 1
)

echo.
echo 🚀 Starting SAGA Orchestrator...
echo.
echo 📋 Application will be available at:
echo   - SAGA Orchestrator: https://localhost:7003
echo   - Swagger UI:        https://localhost:7003/swagger
echo   - RabbitMQ Management: http://localhost:15672 (guest/guest)
echo.
echo 🧪 Test Commands:
echo   Create Order: POST https://localhost:7003/api/orders
echo   View SAGAs:   GET https://localhost:7003/api/sagas
echo.

dotnet run

pause