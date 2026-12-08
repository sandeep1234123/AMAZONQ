@echo off
echo ========================================
echo    COMPLETE SAGA ARCHITECTURE STARTUP
echo ========================================
echo.

echo 🔧 Killing any existing processes...
taskkill /f /im "AuthService.exe" 2>nul
taskkill /f /im "OrderService.exe" 2>nul
taskkill /f /im "InventoryService.exe" 2>nul
taskkill /f /im "PaymentService.exe" 2>nul
taskkill /f /im "SagaOrchestrator.exe" 2>nul
taskkill /f /im "node.exe" 2>nul

echo.
echo 🏗️ Building all services...
cd "D:\AMAZONQ1\DOTNET\Architecture - Design Pattern\Saga Architecture\SagaArchitectureComplete"

echo Building Auth Service...
cd "src\Services\AuthService"
dotnet build --verbosity quiet
if %ERRORLEVEL% neq 0 (
    echo ❌ Auth Service build failed!
    pause
    exit /b 1
)

echo Building Order Service...
cd "..\OrderService"
dotnet build --verbosity quiet
if %ERRORLEVEL% neq 0 (
    echo ❌ Order Service build failed!
    pause
    exit /b 1
)

echo Building Inventory Service...
cd "..\InventoryService"
dotnet build --verbosity quiet
if %ERRORLEVEL% neq 0 (
    echo ❌ Inventory Service build failed!
    pause
    exit /b 1
)

echo Building Payment Service...
cd "..\PaymentService"
dotnet build --verbosity quiet
if %ERRORLEVEL% neq 0 (
    echo ❌ Payment Service build failed!
    pause
    exit /b 1
)

echo Building SAGA Orchestrator...
cd "..\SagaOrchestrator"
dotnet build --verbosity quiet
if %ERRORLEVEL% neq 0 (
    echo ❌ SAGA Orchestrator build failed!
    pause
    exit /b 1
)

echo ✅ All services built successfully!
echo.

echo 🚀 Starting all services...
echo.

echo Starting Auth Service (Port 7005)...
cd "D:\AMAZONQ1\DOTNET\Architecture - Design Pattern\Saga Architecture\SagaArchitectureComplete\src\Services\AuthService"
start "Auth Service" cmd /k "dotnet run --urls https://localhost:7005"

timeout /t 3 /nobreak > nul

echo Starting Order Service (Port 7001)...
cd "..\OrderService"
start "Order Service" cmd /k "dotnet run --urls https://localhost:7001"

timeout /t 3 /nobreak > nul

echo Starting Inventory Service (Port 7002)...
cd "..\InventoryService"
start "Inventory Service" cmd /k "dotnet run --urls https://localhost:7002"

timeout /t 3 /nobreak > nul

echo Starting Payment Service (Port 7004)...
cd "..\PaymentService"
start "Payment Service" cmd /k "dotnet run --urls https://localhost:7004"

timeout /t 3 /nobreak > nul

echo Starting SAGA Orchestrator (Port 7003)...
cd "..\SagaOrchestrator"
start "SAGA Orchestrator" cmd /k "dotnet run --urls https://localhost:7003"

timeout /t 5 /nobreak > nul

echo.
echo 🌐 Starting React UI...
cd "..\..\Frontend\react-saga-ui"

if not exist "node_modules" (
    echo Installing React dependencies...
    call npm install
)

echo Starting React development server (Port 3000)...
start "React SAGA UI" cmd /k "npm start"

timeout /t 5 /nobreak > nul

echo.
echo ✅ All services started successfully!
echo.
echo 📋 Service URLs:
echo   🔐 Auth Service:      https://localhost:7005
echo   🛒 Order Service:     https://localhost:7001
echo   📦 Inventory Service: https://localhost:7002
echo   💳 Payment Service:   https://localhost:7004
echo   🎯 SAGA Orchestrator: https://localhost:7003
echo   🌐 React UI:          http://localhost:3000
echo.
echo 🧪 Demo Credentials:
echo   Admin: admin/admin123
echo   User:  user/user123
echo.
echo 📊 Monitoring:
echo   - RabbitMQ Management: http://localhost:15672 (guest/guest)
echo   - SAGA Dashboard:      https://localhost:7003/api/dashboard
echo   - All Services have Swagger UI available
echo.

echo 🌐 Opening React UI in Chrome...
timeout /t 10 /nobreak > nul
start chrome "http://localhost:3000"

echo.
echo 🎉 SAGA Architecture Demo is ready!
echo Press any key to stop all services...
pause > nul

echo.
echo 🛑 Stopping all services...
taskkill /f /im "AuthService.exe" 2>nul
taskkill /f /im "OrderService.exe" 2>nul
taskkill /f /im "InventoryService.exe" 2>nul
taskkill /f /im "PaymentService.exe" 2>nul
taskkill /f /im "SagaOrchestrator.exe" 2>nul
taskkill /f /im "node.exe" 2>nul

echo ✅ All services stopped.
echo Thank you for using SAGA Architecture Demo!
pause