using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Text;
namespace API.CustomeFilter
{
    public class BasicAuthAttribute : Attribute, IAuthorizationFilter
    {
        private readonly string _username;
        private readonly string _password;

        // Constructor to inject configuration values
        //public BasicAuthAttribute(IConfiguration config)
        //{
        //    _username = config["BasicAuth:Username"];
        //    _password = config["BasicAuth:Password"];
        //}
        public bool IsAllowedAMISPCodeForJBVNL(string amispCode)
        {
            var allowedCodes = new List<string> { "JBVNL" };
            return allowedCodes.Contains(amispCode);
        }
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            // 🔹 Resolve config from DI at runtime
            var config = context.HttpContext.RequestServices.GetService(typeof(IConfiguration)) as IConfiguration;
            string username = config["BasicAuth:Username"];
            string password = config["BasicAuth:Password"];

            // If Authorization header is missing → reject
            if (!context.HttpContext.Request.Headers.ContainsKey("Authorization"))
            {
                context.Result = new ChallengeResult();
                return;
            }

            // Try to parse the Authorization header
            if (!AuthenticationHeaderValue.TryParse(context.HttpContext.Request.Headers["Authorization"], out var headerValue))
            {
                context.Result = new ChallengeResult();
                return;
            }

            // Ensure it is Basic Auth
            if (!"Basic".Equals(headerValue.Scheme, StringComparison.OrdinalIgnoreCase))
            {
                context.Result = new ChallengeResult();
                return;
            }

            try
            {
                // Decode base64 credentials
                var credentialBytes = Convert.FromBase64String(headerValue.Parameter ?? "");
                var decodedString = Encoding.UTF8.GetString(credentialBytes);
                var credentials = decodedString.Split(':', 2);

                // Validate against config
                if (credentials.Length == 2 &&
                    credentials[0] == username &&
                    credentials[1] == password)
                {
                    return; //  success
                }
            }
            catch
            {
                // ignore, will fail below
            }

            // Return challenge if authentication fails
            context.Result = new ChallengeResult();
        }
    }
}
