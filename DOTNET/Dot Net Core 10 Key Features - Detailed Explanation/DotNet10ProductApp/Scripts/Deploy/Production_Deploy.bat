@echo off
set DEPLOY_PATH=%~dp0..\Deploy\Production_1.0.1

echo Creating Production Deployment...
call "%~dp0..\Build\API_Build_1.0.1.bat"
call "%~dp0..\Build\React_Build_1.0.1.bat"

if not exist "%DEPLOY_PATH%" mkdir "%DEPLOY_PATH%"
xcopy /E /I /Y "%~dp0..\Publish\API_1.0.1" "%DEPLOY_PATH%\API"
xcopy /E /I /Y "%~dp0..\Publish\React_1.0.1" "%DEPLOY_PATH%\UI"

echo @echo off > "%DEPLOY_PATH%\start.bat"
echo set ASPNETCORE_ENVIRONMENT=Production >> "%DEPLOY_PATH%\start.bat"
echo cd /d "%%~dp0API" >> "%DEPLOY_PATH%\start.bat"
echo dotnet ProductApp.API.dll >> "%DEPLOY_PATH%\start.bat"

echo Production deployed to: %DEPLOY_PATH%
pause