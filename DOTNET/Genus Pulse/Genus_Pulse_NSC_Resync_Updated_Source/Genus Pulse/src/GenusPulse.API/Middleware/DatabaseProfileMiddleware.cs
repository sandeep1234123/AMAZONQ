using GenusPulse.Infrastructure.Persistence;

namespace GenusPulse.API.Middleware;

public sealed class DatabaseProfileMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        DatabaseProfileCatalog profileCatalog,
        DatabaseProfileContext profileContext)
    {
        if (HttpMethods.IsGet(context.Request.Method) &&
            context.Request.Path.Equals("/api/database-profiles", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var profileId = context.User.FindFirst(DatabaseProfileContext.ClaimType)?.Value;
            if (string.IsNullOrWhiteSpace(profileId) ||
                !profileCatalog.TryGetProfile(profileId, out _) ||
                !profileCatalog.TryGetConnectionString(profileId, "Default", out _))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    message = "A valid database profile is required. Sign in again."
                });
                return;
            }

            profileContext.Select(profileId);
        }
        else if (HttpMethods.IsPost(context.Request.Method) &&
                 context.Request.Path.Equals("/api/auth/login", StringComparison.OrdinalIgnoreCase))
        {
            var profileId = context.Request.Headers["X-Database-Profile"].ToString();
            if (string.IsNullOrWhiteSpace(profileId) ||
                !profileCatalog.TryGetProfile(profileId, out _) ||
                !profileCatalog.TryGetConnectionString(profileId, "Default", out _))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new
                {
                    message = "Select a configured project and environment before signing in."
                });
                return;
            }

            profileContext.Select(profileId);
        }

        await next(context);
    }
}
