$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$python = Get-Command python -ErrorAction SilentlyContinue
if (-not $python) { $python = Get-Command py -ErrorAction SilentlyContinue }
if (-not $python) { throw 'Python 3.10 or newer was not found. Install Python and rerun Run_Reports.bat.' }
$venvPython = Join-Path $root '.venv\Scripts\python.exe'
if (-not (Test-Path -LiteralPath $venvPython)) {
    Write-Host 'Setting up the report environment (first run only)...'
    if ($python.Name -eq 'py.exe') { & $python.Source -3 -m venv (Join-Path $root '.venv') }
    else { & $python.Source -m venv (Join-Path $root '.venv') }
    if ($LASTEXITCODE -ne 0) { throw 'Could not create the local Python environment. Confirm Python 3.10+ is installed and the package folder is writable.' }
}
# Install packages only when something is missing (saves ~10 seconds and works offline once set up).
$prev = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
& $venvPython -c "import pandas, openpyxl, pptx" 2>$null
$ready = ($LASTEXITCODE -eq 0)
$ErrorActionPreference = $prev
if (-not $ready) {
    Write-Host 'Installing report dependencies...'
    & $venvPython -m pip install --disable-pip-version-check -r (Join-Path $root 'requirements.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Could not install report dependencies. Check internet or your company package index, then rerun Run_Reports.bat.' }
}
# jira_reporting.py finds the newest CSV and the optional input files by itself.
$env:JIRA_REPORT_NO_PAUSE = '1'
& $venvPython (Join-Path $root 'jira_reporting.py')
if ($LASTEXITCODE -ne 0) { throw 'One or more reports failed. Review the messages above (a file open in Excel is the most common cause).' }
