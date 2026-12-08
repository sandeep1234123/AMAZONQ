@echo off
REM Build and Publish Script for .NET 10 Application
REM Version: 1.0.2

SET API_VERSION=1.0.2
SET PROJECT_PATH=D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp
SET PUBLISH_PATH=%PROJECT_PATH%\Publish\API %API_VERSION%
SET API_PROJECT=%PROJECT_PATH%\API\ProductApp.API.csproj

echo ========================================
echo .NET 10 Application Build and Publish
echo Version: %API_VERSION%
echo ========================================
echo.

echo [1/5] Cleaning previous builds...
cd "%PROJECT_PATH%\API"
dotnet clean ProductApp.sln --configuration Release
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Clean failed!
    exit /b 1
)

echo.
echo [2/5] Restoring NuGet packages...
dotnet restore ProductApp.sln
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Restore failed!
    exit /b 1
)

echo.
echo [3/5] Building application...
dotnet build ProductApp.sln --configuration Release --no-restore
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Build failed!
    exit /b 1
)

echo.
echo [4/5] Publishing application...
if not exist "%PUBLISH_PATH%" mkdir "%PUBLISH_PATH%"
dotnet publish "%API_PROJECT%" -c Release -o "%PUBLISH_PATH%" --no-build
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Publish failed!
    exit /b 1
)

echo.
echo [5/5] Creating version file...
echo API_VERSION=%API_VERSION% > "%PUBLISH_PATH%\version.txt"
echo BUILD_DATE=%date% %time% >> "%PUBLISH_PATH%\version.txt"
echo BUILD_MACHINE=%COMPUTERNAME% >> "%PUBLISH_PATH%\version.txt"

echo.
echo ========================================
echo Build and Publish Completed Successfully!
echo ========================================
echo Published to: %PUBLISH_PATH%
echo.

pause