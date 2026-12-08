using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.IO;
using Microsoft.Extensions.Logging;
using Genus.IoT.Essentials.Services;

namespace API.Exceptions
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;

        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                // Pass the request to the next middleware in the pipeline
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled Exception"); 

                var exceptionToStatusCodeMap = new Dictionary<Type, int>
                {
                    { typeof(ArgumentNullException), StatusCodes.Status400BadRequest },
                    { typeof(UnauthorizedAccessException), StatusCodes.Status401Unauthorized },
                    { typeof(MethodAccessException), StatusCodes.Status403Forbidden },
                    { typeof(FileNotFoundException), StatusCodes.Status404NotFound },
                    { typeof(ServiceValidationException), StatusCodes.Status400BadRequest }
                };

                int statusCode = exceptionToStatusCodeMap.TryGetValue(ex.GetType(), out var mappedStatusCode) ? mappedStatusCode : StatusCodes.Status500InternalServerError;

                context.Response.ContentType = "application/json";
                context.Response.StatusCode = statusCode;

                var errorResponse = new
                {
                    error = ex.Message
                };

                await context.Response.WriteAsync(JsonConvert.SerializeObject(errorResponse));
            }
        }

        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            // Customize the error response to the client
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;

            var errorResponse = new
            {
                error = "An error occurred.",
                message = exception.Message // You can customize the message
            };

            return context.Response.WriteAsync(JsonConvert.SerializeObject(errorResponse));
        }
    }
}
