@echo off
set API_PATH=%~dp0..\..\API

echo Starting API Development Server...
taskkill /F /IM ProductApp.API.exe 2>nul

cd /d "%API_PATH%"
set ASPNETCORE_ENVIRONMENT=Development
set ASPNETCORE_URLS=https://localhost:7092;http://localhost:5092

start /B dotnet run --project ProductApp.API.csproj
timeout /t 8 /nobreak >nul
start chrome "https://localhost:7092/swagger"

echo API running at: https://localhost:7092/swagger
pause