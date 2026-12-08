@echo off
echo ========================================
echo Building ProductApp Solution
echo ========================================

cd /d "%~dp0.."

echo Building .NET Solution...
dotnet restore ProductApp.sln
dotnet build ProductApp.sln --configuration Release --no-restore

if %ERRORLEVEL% NEQ 0 (
    echo ERROR: .NET build failed!
    pause
    exit /b 1
)

echo Building React UI...
cd ui\product-app-ui
call npm install
call npm run build

if %ERRORLEVEL% NEQ 0 (
    echo ERROR: React build failed!
    pause
    exit /b 1
)

cd ..\..
echo ========================================
echo Build completed successfully!
echo ========================================
pause