using ProductApp.Domain.Entities;
using ProductApp.Infrastructure.Persistence;
using System.Diagnostics;
using System.Security.Claims;
using System.Text;

namespace ProductApp.Common.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IServiceScopeFactory _scopeFactory;

    public RequestLoggingMiddleware(RequestDelegate next, IServiceScopeFactory scopeFactory)
    {
        _next = next;
        _scopeFactory = scopeFactory;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestPayload = await GetRequestPayload(context.Request);
        var originalResponseBodyStream = context.Response.Body;

        using var responseBodyStream = new MemoryStream();
        context.Response.Body = responseBodyStream;

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await LogException(context, ex, stopwatch.ElapsedMilliseconds, requestPayload);
            throw;
        }
        finally
        {
            stopwatch.Stop();
            var responsePayload = await GetResponsePayload(context.Response);
            await responseBodyStream.CopyToAsync(originalResponseBodyStream);
            context.Response.Body = originalResponseBodyStream;

            _ = Task.Run(async () => await LogRequest(context, requestPayload, responsePayload, stopwatch.ElapsedMilliseconds));
        }
    }

    private async Task<string> GetRequestPayload(HttpRequest request)
    {
        if (request.ContentLength == null || request.ContentLength == 0) return string.Empty;

        request.EnableBuffering();
        var buffer = new byte[Convert.ToInt32(request.ContentLength)];
        await request.Body.ReadExactlyAsync(buffer);
        request.Body.Position = 0;
        return Encoding.UTF8.GetString(buffer);
    }

    private async Task<string> GetResponsePayload(HttpResponse response)
    {
        response.Body.Seek(0, SeekOrigin.Begin);
        var text = await new StreamReader(response.Body).ReadToEndAsync();
        response.Body.Seek(0, SeekOrigin.Begin);
        return text;
    }

    private async Task LogRequest(HttpContext context, string requestPayload, string responsePayload, long duration)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductAppDbContext>();

        var log = new AppLog
        {
            Timestamp = DateTime.UtcNow,
            Level = "Information",
            Message = $"{context.Request.Method} {context.Request.Path}",
            Properties = System.Text.Json.JsonSerializer.Serialize(new {
                RequestPath = context.Request.Path.Value,
                RequestMethod = context.Request.Method,
                RequestPayload = requestPayload,
                ResponsePayload = responsePayload,
                UserId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                StatusCode = context.Response.StatusCode,
                Duration = duration
            })
        };

        dbContext.AppLogs.Add(log);
        await dbContext.SaveChangesAsync();
    }

    private async Task LogException(HttpContext context, Exception ex, long duration, string requestPayload)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProductAppDbContext>();

        var log = new AppLog
        {
            Timestamp = DateTime.UtcNow,
            Level = "Error",
            Message = ex.Message,
            Exception = ex.ToString(),
            Properties = System.Text.Json.JsonSerializer.Serialize(new {
                RequestPath = context.Request.Path.Value,
                RequestMethod = context.Request.Method,
                RequestPayload = requestPayload,
                UserId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                StatusCode = 500,
                Duration = duration
            })
        };

        dbContext.AppLogs.Add(log);
        await dbContext.SaveChangesAsync();
    }
}