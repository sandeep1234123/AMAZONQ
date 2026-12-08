@echo off
echo ========================================
echo    SAGA Architecture Demo - Test Script
echo ========================================
echo.

echo 🌐 Opening SAGA Demo in Chrome...
start chrome "https://localhost:7003"

echo.
echo 🧪 Testing SAGA Scenarios...
echo.

echo 1. Testing Laptop Order (High Success Rate)...
curl -X POST "https://localhost:7003/api/demo/laptop-order" -H "accept: application/json" -k
echo.
echo.

timeout /t 3 /nobreak > nul

echo 2. Testing Bulk Order (Medium Success Rate)...
curl -X POST "https://localhost:7003/api/demo/bulk-order" -H "accept: application/json" -k
echo.
echo.

timeout /t 3 /nobreak > nul

echo 3. Testing Expensive Order (Higher Failure Rate)...
curl -X POST "https://localhost:7003/api/demo/expensive-order" -H "accept: application/json" -k
echo.
echo.

timeout /t 5 /nobreak > nul

echo 📊 Checking Dashboard...
curl -X GET "https://localhost:7003/api/dashboard" -H "accept: application/json" -k
echo.
echo.

echo 📈 Viewing All SAGAs...
curl -X GET "https://localhost:7003/api/sagas" -H "accept: application/json" -k
echo.
echo.

echo ✅ Demo completed! 
echo.
echo 🌐 Visit https://localhost:7003 to explore the Swagger UI
echo 📊 Try the following endpoints:
echo   - GET /api/dashboard (System overview)
echo   - GET /api/products (Product catalog)
echo   - GET /api/customers (Customer list)
echo   - POST /api/demo/* (Demo scenarios)
echo.

pause