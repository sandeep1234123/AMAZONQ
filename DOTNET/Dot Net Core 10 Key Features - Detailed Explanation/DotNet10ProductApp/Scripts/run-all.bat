@echo off
echo ========================================
echo Starting ProductApp API
echo ========================================

cd /d "%~dp0.."

echo Starting .NET API...
cd src\ProductApp.Api
dotnet run

echo API stopped.
pause