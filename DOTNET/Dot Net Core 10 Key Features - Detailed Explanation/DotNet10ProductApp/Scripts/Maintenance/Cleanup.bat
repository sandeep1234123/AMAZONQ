@echo off
echo Cleaning project...

taskkill /F /IM ProductApp.API.exe 2>nul
taskkill /F /IM node.exe 2>nul

cd /d "%~dp0..\..\API"
if exist "bin" rmdir /s /q "bin"
if exist "obj" rmdir /s /q "obj"

cd /d "%~dp0..\..\React\product-app-ui"
if exist "dist" rmdir /s /q "dist"

cd /d "%~dp0.."
if exist "Publish" rmdir /s /q "Publish"

del /q *.bat 2>nul

echo Cleanup completed
pause