using System.Diagnostics;
using GenusPulse.Infrastructure.Persistence;
using GenusPulse.SharedKernel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/system")]
[Authorize]
public sealed class SystemStatusController(
    DatabaseProfileCatalog profileCatalog,
    DatabaseProfileContext profileContext,
    ILogger<SystemStatusController> logger) : ControllerBase
{
    [HttpGet("health")]
    public async Task<IActionResult> GetHealth(CancellationToken cancellationToken)
    {
        var profileId = profileContext.ProfileId;
        if (profileId is null)
        {
            logger.LogError("Database health check cannot run because no database profile is selected.");
            return DatabaseUnavailable();
        }

        var status = await CheckConnectionAsync(profileId, "Default", cancellationToken);
        if (status.Status == "connected")
            return Ok(ApiResponse<string>.Ok("connected", "Database connection is healthy."));

        return DatabaseUnavailable();
    }

    [HttpGet("database-connections")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> GetDatabaseConnections(CancellationToken cancellationToken)
    {
        var profileId = profileContext.ProfileId;
        if (profileId is null || !profileCatalog.TryGetProfile(profileId, out var profile))
            return Unauthorized(ApiResponse<string>.Fail("The selected database profile is unavailable."));

        var connections = await Task.WhenAll(new[]
        {
            CheckConnectionAsync(profileId, "Default", cancellationToken),
            CheckConnectionAsync(profileId, "Consumer", cancellationToken),
            CheckConnectionAsync(profileId, "MDMS", cancellationToken)
        });

        var result = new DatabaseConnectionsResponse(
            profile.ProjectName,
            profile.TargetEnvironment,
            connections);
        return Ok(ApiResponse<DatabaseConnectionsResponse>.Ok(result));
    }

    private async Task<DatabaseConnectionStatus> CheckConnectionAsync(
        string profileId,
        string connectionKind,
        CancellationToken cancellationToken)
    {
        var checkedAt = DateTime.UtcNow;
        if (!profileCatalog.TryGetConnectionString(profileId, connectionKind, out var connectionString))
        {
            return new DatabaseConnectionStatus(connectionKind, "notConfigured", null, checkedAt);
        }

        var timer = Stopwatch.StartNew();
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString)
            {
                Timeout = 5
            };
            await using var connection = new NpgsqlConnection(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT 1", connection)
            {
                CommandTimeout = 5
            };
            await command.ExecuteScalarAsync(cancellationToken);
            timer.Stop();
            return new DatabaseConnectionStatus(connectionKind, "connected", timer.ElapsedMilliseconds, checkedAt);
        }
        catch (NpgsqlException exception)
        {
            timer.Stop();
            logger.LogWarning(
                exception,
                "Database connection check failed for profile {ProfileId}, connection {ConnectionKind}.",
                profileId,
                connectionKind);
            return new DatabaseConnectionStatus(connectionKind, "unavailable", timer.ElapsedMilliseconds, checkedAt);
        }
        catch (TimeoutException exception)
        {
            timer.Stop();
            logger.LogWarning(
                exception,
                "Database connection check timed out for profile {ProfileId}, connection {ConnectionKind}.",
                profileId,
                connectionKind);
            return new DatabaseConnectionStatus(connectionKind, "unavailable", timer.ElapsedMilliseconds, checkedAt);
        }
        catch (ArgumentException exception)
        {
            timer.Stop();
            logger.LogError(
                exception,
                "Database connection configuration is invalid for profile {ProfileId}, connection {ConnectionKind}.",
                profileId,
                connectionKind);
            return new DatabaseConnectionStatus(connectionKind, "unavailable", timer.ElapsedMilliseconds, checkedAt);
        }
    }

    private IActionResult DatabaseUnavailable() =>
        StatusCode(
            StatusCodes.Status503ServiceUnavailable,
            ApiResponse<string>.Fail("Database connection is unavailable."));
}

public sealed record DatabaseConnectionStatus(
    string ConnectionKind,
    string Status,
    long? LatencyMilliseconds,
    DateTime CheckedAtUtc);

public sealed record DatabaseConnectionsResponse(
    string ProjectName,
    string TargetEnvironment,
    IReadOnlyList<DatabaseConnectionStatus> Connections);
