using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductApp.Application.DTOs;
using ProductApp.Infrastructure.Persistence;
using System.Reflection;

namespace ProductApp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VersionController : ControllerBase
{
    private readonly ProductAppDbContext _context;
    private readonly IConfiguration _configuration;

    public VersionController(ProductAppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> GetVersion()
    {
        // Get version from assembly (auto-updates on build)
        var assembly = Assembly.GetExecutingAssembly();
        var assemblyVersion = assembly.GetName().Version?.ToString() ?? "1.0.0";
        var buildDate = GetBuildDate(assembly);
        var gitCommit = Environment.GetEnvironmentVariable("GIT_COMMIT") ?? "unknown";
        var gitBranch = Environment.GetEnvironmentVariable("GIT_BRANCH") ?? "unknown";
        var environment = _configuration["Environment"] ?? "Development";

        // Try to get from database for release notes
        var dbVersion = await _context.AppVersions
            .Where(v => v.IsActive)
            .OrderByDescending(v => v.CreatedAt)
            .FirstOrDefaultAsync();

        return Ok(new
        {
            Version = dbVersion?.Version ?? assemblyVersion,
            BuildDate = buildDate.ToString("yyyy-MM-dd HH:mm:ss UTC"),
            Environment = environment,
            GitCommit = gitCommit,
            GitBranch = gitBranch,
            ReleaseNotes = dbVersion?.ReleaseNotes ?? "Automated build",
            AssemblyVersion = assemblyVersion
        });
    }

    private DateTime GetBuildDate(Assembly assembly)
    {
        // Try to get build date from environment variable first
        var buildDateEnv = Environment.GetEnvironmentVariable("BUILD_DATE");
        if (DateTime.TryParse(buildDateEnv, out var envDate))
        {
            return envDate;
        }

        // Fallback to assembly file date
        try
        {
            return System.IO.File.GetLastWriteTimeUtc(assembly.Location);
        }
        catch
        {
            return DateTime.UtcNow;
        }
    }
}