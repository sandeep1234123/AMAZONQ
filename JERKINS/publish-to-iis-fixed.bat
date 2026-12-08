@echo off
SET API_VERSION=1.0.2
SET PROJECT_PATH=D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\API
SET PUBLISH_PATH=D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Publish\API 1.0.2
SET IIS_SITE_NAME=ProductApp.API
SET IIS_APP_POOL=ProductAppPool
SET IIS_PORT=8080

echo Publishing .NET 10 Application to IIS - Version %API_VERSION%
echo.

echo [1/5] Publishing Application...
cd "%PROJECT_PATH%"
dotnet publish ProductApp.API.csproj -c Release -o "%PUBLISH_PATH%" --self-contained false
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Publish failed!
    pause
    exit /b 1
)

echo [2/5] Copying web.config...
copy "D:\AMAZONQ1\JERKINS\web.config" "%PUBLISH_PATH%\" /Y

echo [3/5] Creating IIS Application Pool...
%systemroot%\system32\inetsrv\appcmd list apppool /name:%IIS_APP_POOL% >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    %systemroot%\system32\inetsrv\appcmd add apppool /name:%IIS_APP_POOL% /managedRuntimeVersion:"" /managedPipelineMode:Integrated
) else (
    %systemroot%\system32\inetsrv\appcmd stop apppool /apppool.name:%IIS_APP_POOL%
    timeout /t 2 /nobreak >nul
)

echo [4/5] Creating/Updating IIS Website...
%systemroot%\system32\inetsrv\appcmd list site /name:%IIS_SITE_NAME% >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    %systemroot%\system32\inetsrv\appcmd add site /name:%IIS_SITE_NAME% /physicalPath:"%PUBLISH_PATH%" /bindings:http/*:%IIS_PORT%:
    %systemroot%\system32\inetsrv\appcmd set site /site.name:%IIS_SITE_NAME% /[path='/'].applicationPool:%IIS_APP_POOL%
) else (
    %systemroot%\system32\inetsrv\appcmd set site /site.name:%IIS_SITE_NAME% /[path='/'].physicalPath:"%PUBLISH_PATH%"
)

echo [5/5] Starting Application...
%systemroot%\system32\inetsrv\appcmd start apppool /apppool.name:%IIS_APP_POOL%

echo.
echo ========================================
echo Deployment Completed!
echo ========================================
echo URL: http://localhost:%IIS_PORT%
echo Swagger: http://localhost:%IIS_PORT%/swagger
echo.
pause