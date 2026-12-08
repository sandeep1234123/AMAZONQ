using Microsoft.Extensions.Options;
using System.IO.Compression;

namespace ProductApp.Services;

public class LogCleanupOptions
{
    public bool Enabled { get; set; } = true;
    public int ArchiveAfterDays { get; set; } = 7;
    public int DeleteAfterDays { get; set; } = 30;
    public int ErrorLogRetentionDays { get; set; } = 90;
    public int CleanupIntervalHours { get; set; } = 24;
    public string LogPath { get; set; } = "logs";
    public string ArchivePath { get; set; } = "logs/archive";
    public bool CompressArchives { get; set; } = true;
    public string MaxArchiveSize { get; set; } = "100MB";
}

public class LogCleanupService : BackgroundService
{
    private readonly LogCleanupOptions _options;
    private readonly ILogger<LogCleanupService> _logger;

    public LogCleanupService(IOptions<LogCleanupOptions> options, ILogger<LogCleanupService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Log cleanup service is disabled");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PerformCleanup();
                await Task.Delay(TimeSpan.FromHours(_options.CleanupIntervalHours), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during log cleanup");
                await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
            }
        }
    }

    private async Task PerformCleanup()
    {
        await Task.Run(() =>
        {
            EnsureDirectoryExists(_options.ArchivePath);
            ArchiveOldLogs();
            DeleteOldArchives();
        });
    }

    private void ArchiveOldLogs()
    {
        if (!Directory.Exists(_options.LogPath)) return;

        var cutoffDate = DateTime.Now.AddDays(-_options.ArchiveAfterDays);
        var logFiles = Directory.GetFiles(_options.LogPath, "*.log", SearchOption.AllDirectories)
            .Where(f => !f.Contains("archive") && File.GetLastWriteTime(f) < cutoffDate);

        foreach (var logFile in logFiles)
        {
            try
            {
                var fileName = Path.GetFileNameWithoutExtension(logFile);
                var archiveFileName = $"{fileName}_archived_{DateTime.Now:yyyyMMdd}.zip";
                var archivePath = Path.Combine(_options.ArchivePath, archiveFileName);

                using (var archive = ZipFile.Open(archivePath, ZipArchiveMode.Create))
                {
                    archive.CreateEntryFromFile(logFile, Path.GetFileName(logFile));
                }

                File.Delete(logFile);
                _logger.LogInformation("Archived: {LogFile} -> {ArchiveFile}", logFile, archiveFileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to archive: {LogFile}", logFile);
            }
        }
    }

    private void DeleteOldArchives()
    {
        if (!Directory.Exists(_options.ArchivePath)) return;

        var cutoffDate = DateTime.Now.AddDays(-_options.DeleteAfterDays);
        var archiveFiles = Directory.GetFiles(_options.ArchivePath, "*")
            .Where(f => File.GetLastWriteTime(f) < cutoffDate);

        foreach (var archiveFile in archiveFiles)
        {
            try
            {
                File.Delete(archiveFile);
                _logger.LogInformation("Deleted old archive: {ArchiveFile}", archiveFile);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete: {ArchiveFile}", archiveFile);
            }
        }
    }

    private void EnsureDirectoryExists(string path)
    {
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }
    }
}