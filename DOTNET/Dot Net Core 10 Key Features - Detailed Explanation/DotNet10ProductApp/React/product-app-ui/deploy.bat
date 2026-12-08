@echo off
echo Building React UI for production...
call npm run build

if %errorlevel% neq 0 (
    echo Build failed!
    pause
    exit /b 1
)

echo Build successful! Starting production server...
echo.
echo Production server will be available at:
echo http://localhost:3000
echo.
echo Press Ctrl+C to stop the server
call npm run serve