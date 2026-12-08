@echo off
echo ========================================
echo    SAGA Architecture Setup Script
echo ========================================
echo.

echo 🔧 Building the solution...
dotnet build SagaArchitecture.sln
if %ERRORLEVEL% neq 0 (
    echo ❌ Build failed!
    pause
    exit /b 1
)

echo ✅ Build successful!
echo.

echo 📋 Services will be available at:
echo   - SAGA Orchestrator: https://localhost:7003
echo   - Order Service:     https://localhost:7001  
echo   - Inventory Service: https://localhost:7002
echo   - Payment Service:   https://localhost:7004
echo   - Auth Service:      https://localhost:7005
echo.

echo 🚀 Starting services...
echo.
echo Open 5 separate terminals and run these commands:
echo.
echo Terminal 1 - SAGA Orchestrator:
echo cd src\Services\SagaOrchestrator
echo dotnet run
echo.
echo Terminal 2 - Order Service:
echo cd src\Services\OrderService  
echo dotnet run
echo.
echo Terminal 3 - Inventory Service:
echo cd src\Services\InventoryService
echo dotnet run
echo.
echo Terminal 4 - Payment Service:
echo cd src\Services\PaymentService
echo dotnet run
echo.
echo Terminal 5 - Auth Service:
echo cd src\Services\AuthService
echo dotnet run
echo.

echo 📊 Monitoring URLs:
echo   - SAGA Health: https://localhost:7003/api/sagamonitoring/health
echo   - RabbitMQ:    http://localhost:15672 (guest/guest)
echo   - Swagger UI:  https://localhost:7003 (SAGA Orchestrator)
echo.

echo 🧪 Test the system:
echo 1. Create an order via Order Service API
echo 2. Monitor SAGA progress via SAGA Orchestrator API  
echo 3. Check RabbitMQ queues for message flow
echo 4. Verify database state changes
echo.

pause