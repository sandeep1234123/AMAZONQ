@echo off
REM Publish .NET 10 Application to IIS
REM Version: 1.0.2

SET API_VERSION=1.0.2
SET PROJECT_PATH=D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp
SET PUBLISH_PATH=%PROJECT_PATH%\Publish\API %API_VERSION%
SET IIS_SITE_NAME=ProductApp.API
SET IIS_APP_POOL=ProductAppPool
SET IIS_PHYSICAL_PATH=%PUBLISH_PATH%
SET IIS_PORT=8080

echo ========================================
echo Publishing .NET 10 Application to IIS
echo Version: %API_VERSION%
echo ========================================
echo.

echo [1/6] Building and Publishing Application...
cd "%PROJECT_PATH%\API"
dotnet publish ProductApp.API.csproj -c Release -o "%PUBLISH_PATH%" --self-contained false -r win-x64
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Publish failed!
    exit /b 1
)

echo.
echo [2/6] Creating version file...
echo API_VERSION=%API_VERSION% > "%PUBLISH_PATH%\version.txt"
echo PUBLISHED_DATE=%date% %time% >> "%PUBLISH_PATH%\version.txt"
echo IIS_SITE=%IIS_SITE_NAME% >> "%PUBLISH_PATH%\version.txt"

echo.
echo [3/6] Stopping IIS Application Pool (if exists)...
%systemroot%\system32\inetsrv\appcmd stop apppool /apppool.name:%IIS_APP_POOL% 2>nul
timeout /t 2 /nobreak >nul

echo.
echo [4/6] Creating/Updating IIS Application Pool...
%systemroot%\system32\inetsrv\appcmd list apppool /name:%IIS_APP_POOL% >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo Creating new Application Pool...
    %systemroot%\system32\inetsrv\appcmd add apppool /name:%IIS_APP_POOL% /managedRuntimeVersion:"" /managedPipelineMode:Integrated
) else (
    echo Application Pool already exists.
)

echo.
echo [5/6] Creating/Updating IIS Website...
%systemroot%\system32\inetsrv\appcmd list site /name:%IIS_SITE_NAME% >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo Creating new Website...
    %systemroot%\system32\inetsrv\appcmd add site /name:%IIS_SITE_NAME% /physicalPath:"%IIS_PHYSICAL_PATH%" /bindings:http/*:%IIS_PORT%:
    %systemroot%\system32\inetsrv\appcmd set site /site.name:%IIS_SITE_NAME% /[path='/'].applicationPool:%IIS_APP_POOL%
) else (
    echo Updating existing Website...
    %systemroot%\system32\inetsrv\appcmd set site /site.name:%IIS_SITE_NAME% /[path='/'].physicalPath:"%IIS_PHYSICAL_PATH%"
)

echo.
echo [6/6] Starting IIS Application Pool...
%systemroot%\system32\inetsrv\appcmd start apppool /apppool.name:%IIS_APP_POOL%

echo.
echo ========================================
echo Deployment to IIS Completed Successfully!
echo ========================================
echo.
echo Site Name: %IIS_SITE_NAME%
echo Application Pool: %IIS_APP_POOL%
echo Physical Path: %IIS_PHYSICAL_PATH%
echo URL: http://localhost:%IIS_PORT%
echo Swagger: http://localhost:%IIS_PORT%/swagger
echo.
echo NOTE: Run this script as Administrator!
echo.

pause