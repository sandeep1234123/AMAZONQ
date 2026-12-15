@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0run_reports.ps1"
if errorlevel 1 echo Report setup or generation failed. Review the message above.
pause
