using System.Diagnostics;
using System.Security.Claims;
using Dapper;
using GenusPulse.Infrastructure.Persistence;

namespace GenusPulse.API.Middleware;

public sealed class RequestAuditMiddleware(
    RequestDelegate next,
    ILogger<RequestAuditMiddleware> logger)
{
    public async Task InvokeAsync(
        HttpContext context,
        DatabaseConnectionFactory connectionFactory,
        DatabaseProfileContext profileContext)
    {
        var profileId = profileContext.ProfileId;
        if (profileId is null || !context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        Exception? requestException = null;
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            requestException = exception;
            throw;
        }
        finally
        {
            stopwatch.Stop();
            await PersistAuditEventAsync(
                context,
                connectionFactory,
                profileId,
                stopwatch.ElapsedMilliseconds,
                requestException);
        }
    }

    private async Task PersistAuditEventAsync(
        HttpContext context,
        DatabaseConnectionFactory connectionFactory,
        string profileId,
        long elapsedMilliseconds,
        Exception? requestException)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await using var connection = connectionFactory.CreateForProfile(profileId, "Default");
            var statusCode = requestException is null
                ? context.Response.StatusCode
                : StatusCodes.Status500InternalServerError;
            var roles = context.User.FindAll(ClaimTypes.Role)
                .Select(claim => claim.Value)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            var userRole = roles.Length == 0 ? null : string.Join(",", roles);
            if (userRole?.Length > 100)
                userRole = userRole[..100];
            var route = context.Request.Path.Value ?? "/";
            var segments = route.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var moduleName = segments.Length > 1 && segments[0].Equals("api", StringComparison.OrdinalIgnoreCase)
                ? segments[1]
                : segments.FirstOrDefault() ?? "api";

            const string sql = """
                INSERT INTO assetpulse.audit_event
                (
                    profile_id, event_name, module_name, user_id, user_name, user_role,
                    ip_address, device_information, request_id, correlation_id,
                    success, response_status, exception_type, exception_message,
                    endpoint, http_method, execution_time_ms, server_name
                )
                VALUES
                (
                    @ProfileId, @EventName, @ModuleName, @UserId, @UserName, @UserRole,
                    @IpAddress, @DeviceInformation, @RequestId, @CorrelationId,
                    @Success, @ResponseStatus, @ExceptionType, @ExceptionMessage,
                    @Endpoint, @HttpMethod, @ExecutionTimeMs, @ServerName
                );
                """;

            await connection.ExecuteAsync(new CommandDefinition(
                sql,
                new
                {
                    ProfileId = profileId,
                    EventName = statusCode >= StatusCodes.Status400BadRequest
                        ? "api.request.failed"
                        : "api.request.completed",
                    ModuleName = moduleName.Length > 100 ? moduleName[..100] : moduleName,
                    UserId = long.TryParse(
                        context.User.FindFirstValue(ClaimTypes.NameIdentifier),
                        out var userId)
                        ? userId
                        : (long?)null,
                    UserName = context.User.Identity?.Name,
                    UserRole = userRole,
                    IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                    DeviceInformation = context.Request.Headers.UserAgent.ToString(),
                    RequestId = context.TraceIdentifier,
                    CorrelationId = context.Response.Headers["X-Correlation-ID"].FirstOrDefault(),
                    Success = statusCode < StatusCodes.Status400BadRequest,
                    ResponseStatus = statusCode,
                    ExceptionType = requestException?.GetType().FullName,
                    ExceptionMessage = requestException is null ? null : "An unhandled server exception occurred.",
                    Endpoint = route,
                    HttpMethod = context.Request.Method,
                    ExecutionTimeMs = elapsedMilliseconds,
                    ServerName = Environment.MachineName
                },
                cancellationToken: timeout.Token));
        }
        catch (Exception auditException)
        {
            logger.LogError(
                auditException,
                "Could not persist request audit event for profile {ProfileId}, request {RequestId}.",
                profileId,
                context.TraceIdentifier);
        }
    }
}
