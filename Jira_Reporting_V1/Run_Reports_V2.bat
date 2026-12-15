@echo off
title Genus Pulse — Jira Reporting V2 + Pivot V4
echo ============================================================
echo  GENUS PULSE — JIRA REPORTING SUITE
echo  V2: TAT Analysis + Email Docs + PowerPoint
echo  V4: Manager Pivot (Op Issue=3d, Defect/Bug=6d)
echo ============================================================
echo.

powershell.exe -NoProfile -ExecutionPolicy Bypass -Command ^
  "$root='%~dp0'; $venv=Join-Path $root '.venv\Scripts\python.exe'; " ^
  "if (-not (Test-Path $venv)) { " ^
  "  Write-Host 'Setting up environment (first run)...'; " ^
  "  $py=Get-Command python -EA SilentlyContinue; " ^
  "  if (-not $py) { $py=Get-Command py -EA SilentlyContinue } " ^
  "  if (-not $py) { throw 'Python 3.10+ not found.' } " ^
  "  if ($py.Name -eq 'py.exe') { & $py.Source -3 -m venv $venv } " ^
  "  else { & $py.Source -m venv (Join-Path $root '.venv') } " ^
  "} " ^
  "$prev=$ErrorActionPreference; $ErrorActionPreference='Continue'; " ^
  "& $venv -c 'import pandas,openpyxl,pptx,docx' 2>$null; $ok=($LASTEXITCODE -eq 0); " ^
  "$ErrorActionPreference=$prev; " ^
  "if (-not $ok) { Write-Host 'Installing dependencies...'; & $venv -m pip install --disable-pip-version-check -r (Join-Path $root 'requirements_v2.txt') } " ^
  "$env:JIRA_REPORT_NO_PAUSE='1'; " ^
  "Write-Host ''; Write-Host '--- Running V2 Report (TAT + Emails + PowerPoint) ---'; " ^
  "& $venv (Join-Path $root 'jira_reporting_v2.py'); " ^
  "if ($LASTEXITCODE -ne 0) { throw 'V2 report failed. See messages above.' } " ^
  "Write-Host ''; Write-Host '--- Running Pivot V4 (Manager Dashboard) ---'; " ^
  "& $venv (Join-Path $root 'jira_pivot_v4.py'); " ^
  "if ($LASTEXITCODE -ne 0) { throw 'Pivot V4 failed. See messages above.' } " ^
  "Write-Host ''; Write-Host 'ALL REPORTS COMPLETE.'"

if errorlevel 1 (
    echo.
    echo ERROR: One or more reports failed. See messages above.
    echo Common causes: CSV not in input\, Excel file open, Python not installed.
)

echo.
echo ============================================================
echo  Output files in: %~dp0Output_V2\
echo.
echo  V2 Outputs:
echo    Jira_V2_Tracker.xlsx
echo    Individual_Pending_Emails.docx
echo    Group_Pending_Email.docx
echo    Appreciation_Emails.docx
echo    Jira_V2_Report.pptx
echo    V2_Summary.md
echo.
echo  V4 Output:
echo    JIRA_Pivot_V4_Manager.xlsx
echo       Sheets: Dashboard, KPI%%, Assignee Report, Ageing,
echo               Oldest Pending, Monthly Report, TAT Analysis,
echo               Pivot, All Tickets
echo ============================================================
echo.
pause
