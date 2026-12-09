using System.Diagnostics;
using Serilog.Context;

namespace GenusPulse.API.Middleware;

public sealed class RequestCorrelationMiddleware(RequestDelegate next)
{
    private const string HeaderName = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var incomingId = context.Request.Headers[HeaderName].FirstOrDefault();
        var correlationId = IsSafeId(incomingId)
            ? incomingId!
            : Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");

        context.Response.Headers[HeaderName] = correlationId;
        Activity.Current?.SetTag("correlation.id", correlationId);

        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("RequestId", context.TraceIdentifier))
        {
            await next(context);
        }
    }

    private static bool IsSafeId(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 128)
            return false;

        return value.All(character =>
            character is >= 'a' and <= 'z' or
                >= 'A' and <= 'Z' or
                >= '0' and <= '9' or
                '-' or '_' or '.' or ':');
    }
}
