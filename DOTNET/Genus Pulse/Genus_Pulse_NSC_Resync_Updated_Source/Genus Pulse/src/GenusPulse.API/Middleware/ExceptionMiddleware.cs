using GenusPulse.SharedKernel.Exceptions;
using GenusPulse.SharedKernel.Models;
using Npgsql;
using System.Net;
using System.Text.Json;

namespace GenusPulse.API.Middleware;

public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            if (ContainsTimeoutException(ex) ||
                (ex is NpgsqlException && ex is not PostgresException))
            {
                logger.LogWarning(ex, "Database request failed or timed out.");
            }
            else
            {
                logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            }

            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        context.Response.ContentType = "application/json";
        ApiResponse<object> response;

        switch (ex)
        {
            case Exception when IsDatabaseTimeout(ex):
                context.Response.StatusCode = (int)HttpStatusCode.GatewayTimeout;
                response = ApiResponse<object>.Fail(
                    "The database request timed out. Please try again.");
                break;
            case Exception when ContainsTimeoutException(ex):
                context.Response.StatusCode = (int)HttpStatusCode.GatewayTimeout;
                response = ApiResponse<object>.Fail("The request timed out. Please try again.");
                break;
            case NpgsqlException databaseException
                when databaseException is not PostgresException:
                context.Response.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
                response = ApiResponse<object>.Fail(
                    "The database is temporarily unavailable. Please try again shortly.");
                break;
            case ValidationException ve:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response = ApiResponse<object>.Fail("Validation failed.", ve.Errors);
                break;
            case NotFoundException nfe:
                context.Response.StatusCode = (int)HttpStatusCode.NotFound;
                response = ApiResponse<object>.Fail(nfe.Message);
                break;
            case UnauthorizedException ue:
                context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                response = ApiResponse<object>.Fail(ue.Message);
                break;
            default:
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                response = ApiResponse<object>.Fail("An unexpected error occurred.");
                break;
        }

        await context.Response.WriteAsync(JsonSerializer.Serialize(response,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }

    private static bool ContainsTimeoutException(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is TimeoutException)
                return true;
        }

        return false;
    }

    private static bool IsDatabaseTimeout(Exception exception)
    {
        var containsNpgsqlException = false;
        var containsTimeoutException = false;

        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            containsNpgsqlException |= current is NpgsqlException;
            containsTimeoutException |= current is TimeoutException;
        }

        return containsNpgsqlException && containsTimeoutException;
    }
}
