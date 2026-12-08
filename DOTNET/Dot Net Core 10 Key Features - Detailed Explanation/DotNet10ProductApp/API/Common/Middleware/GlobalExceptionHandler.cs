using Microsoft.AspNetCore.Diagnostics;
using ProductApp.Domain.Entities;
using ProductApp.Infrastructure.Persistence;
using System.Net;
using System.Text.Json;

namespace ProductApp.Common.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IServiceScopeFactory _scopeFactory;

    public GlobalExceptionHandler(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var response = new
        {
            success = false,
            message = "An error occurred while processing your request.",
            error = exception.Message
        };

        httpContext.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
        httpContext.Response.ContentType = "application/json";

        await httpContext.Response.WriteAsync(JsonSerializer.Serialize(response), cancellationToken);

        // Log exception asynchronously
        _ = Task.Run(async () => await LogException(httpContext, exception), cancellationToken);

        return true;
    }

    private async Task LogException(HttpContext context, Exception exception)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductAppDbContext>();

        var log = new AppLog
        {
            Timestamp = DateTime.UtcNow,
            Level = "Error",
            Message = exception.Message,
            Exception = exception.ToString(),
            Properties = JsonSerializer.Serialize(new {
                RequestPath = context.Request.Path.Value,
                RequestMethod = context.Request.Method,
                StatusCode = context.Response.StatusCode
            })
        };

        dbContext.AppLogs.Add(log);
        await dbContext.SaveChangesAsync();
    }
}