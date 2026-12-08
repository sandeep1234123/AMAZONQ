@echo off
set UI_PATH=D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\React\product-app-ui
set PUBLISH_PATH=D:\AMAZONQ1\DOTNET\Dot Net Core 10 Key Features - Detailed Explanation\DotNet10ProductApp\Scripts\Publish\React_1.0.1

echo Building React Version 1.0.1...

cd /d "%UI_PATH%"
call npm install && call npm run build

if exist "%PUBLISH_PATH%" rmdir /s /q "%PUBLISH_PATH%"
xcopy /E /I /Y dist "%PUBLISH_PATH%"

echo { > "%PUBLISH_PATH%\version.json"
echo   "version": "1.0.1", >> "%PUBLISH_PATH%\version.json"
echo   "component": "React" >> "%PUBLISH_PATH%\version.json"
echo } >> "%PUBLISH_PATH%\version.json"

echo React build completed: %PUBLISH_PATH%
pause
