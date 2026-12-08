using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BusinessIntelligence.MSEDCL
{


    public class UpperCaseJsonResultFilter : IActionFilter
    {
        public void OnActionExecuting(ActionExecutingContext context)
        {
            // No implementation needed for this example
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
            if (context.Result is ObjectResult objectResult)
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = new UpperCaseNamingPolicy(),
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true,
                    Converters = { new JsonStringEnumConverter() },
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                };

                var json = JsonSerializer.Serialize(objectResult.Value, options);
                context.HttpContext.Response.ContentType = "application/json";
                context.HttpContext.Response.WriteAsync(json).Wait();
                context.Result = new EmptyResult(); // Prevent further processing
            }
        }
    }
    public class UpperCaseNamingPolicy : JsonNamingPolicy
    {
        public override string ConvertName(string name)
        {
            return name.ToUpper();
        }
    }

}
