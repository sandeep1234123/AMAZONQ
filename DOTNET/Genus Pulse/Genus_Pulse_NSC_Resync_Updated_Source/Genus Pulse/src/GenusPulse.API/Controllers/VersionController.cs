using GenusPulse.SharedKernel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/version")]
[AllowAnonymous]
public sealed class VersionController(
    IConfiguration configuration,
    IHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    public IActionResult GetVersion()
    {
        var assemblyVersion = typeof(VersionController).Assembly.GetName().Version?.ToString(3);
        var metadata = new ApplicationVersionMetadata(
            FirstConfiguredValue(configuration["AppVersion:ApplicationVersion"], assemblyVersion, "unknown"),
            EmptyToNull(configuration["AppVersion:BuildNumber"]),
            EmptyToNull(configuration["AppVersion:ReleaseDateUtc"]),
            environment.EnvironmentName,
            EmptyToNull(configuration["AppVersion:Commit"]));

        return Ok(ApiResponse<ApplicationVersionMetadata>.Ok(metadata));
    }

    private static string FirstConfiguredValue(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? "unknown";

    private static string? EmptyToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}

public sealed record ApplicationVersionMetadata(
    string ApplicationVersion,
    string? BuildNumber,
    string? ReleaseDateUtc,
    string Environment,
    string? Commit);
