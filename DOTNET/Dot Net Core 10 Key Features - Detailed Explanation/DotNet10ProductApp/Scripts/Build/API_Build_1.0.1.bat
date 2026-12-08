@echo off
set API_PATH=%~dp0..\..\API
set PUBLISH_PATH=%~dp0..\Publish\API_1.0.1

echo Building API Version 1.0.1...
cd /d "%API_PATH%"
dotnet clean && dotnet restore && dotnet publish -c Release -o "%PUBLISH_PATH%"

echo { > "%PUBLISH_PATH%\version.json"
echo   "version": "1.0.1", >> "%PUBLISH_PATH%\version.json"
echo   "component": "API" >> "%PUBLISH_PATH%\version.json"
echo } >> "%PUBLISH_PATH%\version.json"

echo API build completed: %PUBLISH_PATH%
pause