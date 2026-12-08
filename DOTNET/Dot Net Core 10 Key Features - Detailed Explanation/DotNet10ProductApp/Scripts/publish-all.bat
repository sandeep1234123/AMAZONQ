@echo off
echo ========================================
echo Publishing ProductApp Solution
echo ========================================

cd /d "%~dp0.."

echo Creating publish directories...
if exist publish rmdir /s /q publish
mkdir publish\api
mkdir publish\ui

echo Publishing .NET API...
dotnet publish src\ProductApp.Api\ProductApp.Api.csproj -c Release -o publish\api --self-contained false

if %ERRORLEVEL% NEQ 0 (
    echo ERROR: API publish failed!
    pause
    exit /b 1
)

echo Publishing React UI...
cd ui\product-app-ui
call npm run build
xcopy /s /e /y dist\* ..\..\publish\ui\

cd ..\..
echo ========================================
echo Publish completed successfully!
echo API: publish\api
echo UI: publish\ui
echo ========================================
pause