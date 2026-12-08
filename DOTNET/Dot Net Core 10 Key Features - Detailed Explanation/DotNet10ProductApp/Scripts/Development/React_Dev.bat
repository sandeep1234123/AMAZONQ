@echo off
set UI_PATH=%~dp0..\..\React\product-app-ui

echo Starting React Development Server...
cd /d "%UI_PATH%"

if not exist "node_modules" call npm install
start /B npm run dev
timeout /t 5 /nobreak >nul
start chrome "http://localhost:3000"

echo React running at: http://localhost:3000
pause