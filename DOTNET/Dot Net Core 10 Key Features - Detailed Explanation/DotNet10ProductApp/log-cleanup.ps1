# PowerShell script for log cleanup and archiving
param(
    [int]$RetentionDays = 30,
    [string]$LogPath = "logs",
    [string]$ArchivePath = "logs/archive",
    [int]$ArchiveAfterDays = 7
)

$ErrorActionPreference = "Stop"

Write-Host "Starting log cleanup and archiving process..." -ForegroundColor Green

# Create archive directory if it doesn't exist
if (!(Test-Path $ArchivePath)) {
    New-Item -ItemType Directory -Path $ArchivePath -Force
    Write-Host "Created archive directory: $ArchivePath" -ForegroundColor Yellow
}

# Get current date
$currentDate = Get-Date

# Archive logs older than specified days
$filesToArchive = Get-ChildItem -Path $LogPath -Filter "*.log" | 
    Where-Object { 
        $_.LastWriteTime -lt $currentDate.AddDays(-$ArchiveAfterDays) -and 
        $_.Directory.Name -ne "archive" 
    }

foreach ($file in $filesToArchive) {
    $archiveFileName = "$($file.BaseName)_archived_$(Get-Date -Format 'yyyyMMdd').zip"
    $archiveFilePath = Join-Path $ArchivePath $archiveFileName
    
    # Compress and move to archive
    Compress-Archive -Path $file.FullName -DestinationPath $archiveFilePath -Force
    Remove-Item $file.FullName -Force
    
    Write-Host "Archived: $($file.Name) -> $archiveFileName" -ForegroundColor Cyan
}

# Delete archived files older than retention period
$filesToDelete = Get-ChildItem -Path $ArchivePath -Filter "*.zip" | 
    Where-Object { $_.LastWriteTime -lt $currentDate.AddDays(-$RetentionDays) }

foreach ($file in $filesToDelete) {
    Remove-Item $file.FullName -Force
    Write-Host "Deleted old archive: $($file.Name)" -ForegroundColor Red
}

# Clean up empty log directories
$emptyDirs = Get-ChildItem -Path $LogPath -Directory -Recurse | 
    Where-Object { (Get-ChildItem $_.FullName -File).Count -eq 0 }

foreach ($dir in $emptyDirs) {
    Remove-Item $dir.FullName -Force
    Write-Host "Removed empty directory: $($dir.Name)" -ForegroundColor Yellow
}

Write-Host "Log cleanup completed successfully!" -ForegroundColor Green

# Display summary
$remainingLogs = (Get-ChildItem -Path $LogPath -Filter "*.log" -Recurse).Count
$archivedFiles = (Get-ChildItem -Path $ArchivePath -Filter "*.zip").Count

Write-Host "`nSummary:" -ForegroundColor Magenta
Write-Host "  Active log files: $remainingLogs" -ForegroundColor White
Write-Host "  Archived files: $archivedFiles" -ForegroundColor White
Write-Host "  Retention policy: $RetentionDays days" -ForegroundColor White