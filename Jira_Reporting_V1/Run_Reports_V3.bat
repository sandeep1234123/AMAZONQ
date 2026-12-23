@echo off
setlocal
cd /d "%~dp0"

echo ============================================================
echo  GENUS PULSE — JIRA REPORTING V3 (Enhanced)
echo  Dashboard + Monthly + Daily + Merged + PPTX
echo ============================================================

if not exist "input\Jira Input.csv" (
    echo ERROR: input\Jira Input.csv not found.
    echo Place your Jira CSV export in the input\ folder.
    pause & exit /b 1
)

if exist ".venv\Scripts\activate.bat" (
    call .venv\Scripts\activate.bat
) else (
    echo NOTE: No .venv found — using system Python
)

pip install pandas openpyxl python-pptx numpy --quiet

set JIRA_REPORT_NO_PAUSE=1
python jira_reporting_v3.py
if errorlevel 1 (
    echo.
    echo ERROR: Report generation failed. Check output above.
    pause & exit /b 1
)

echo.
echo Opening Output_V3 folder ...
start "" "Output_V3"

echo Done.
endlocal
