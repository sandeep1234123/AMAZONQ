namespace API.CustomeFilter;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

public class IpWhitelistFilter : IActionFilter
{
    private readonly IpWhitelistSettings _settings;

    public IpWhitelistFilter(IOptions<IpWhitelistSettings> settings)
    {
        _settings = settings.Value;
    }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        string clientIp = context.HttpContext.Connection.RemoteIpAddress?.ToString();
        if (_settings.AllowedIPs.Contains("*"))
        {
            return;
        }

        if (!_settings.AllowedIPs.Contains(clientIp))
        {
            context.Result = new ContentResult
            {
                StatusCode = 403,
                Content = $"Access denied. Your IP ({clientIp}) is not allowed."
            };
        }
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
