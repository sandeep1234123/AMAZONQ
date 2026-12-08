using System;
using System.Net.Http;

namespace Genus.IoT.Essentials.Integration
{
    public class APIAccessResult
    {
        public ServiceExecutionStatus Status { get; set; }
        public HttpRequestMessage Request { get; set; }
        public HttpResponseMessage Response { get; set; }
        public long RoundTripTimeInMilliSeconds { get; set; }
        public Exception Error { get; set; }
        public string HttpStatus { get; set; }

        public string GetErrorMessage()
        {
            string errorMessage = $"Error accessing the API: {Request.RequestUri}. ServiceExecutionStatus:{Status}. RoundTrip: {RoundTripTimeInMilliSeconds} ms.";

            if (Response is not null)
            {
                errorMessage += $" HttpStatusCode: {Response.StatusCode}";
            }

            if (Error is not null)
            {
                errorMessage += $"Exception Message: {Error.Message}, StackTrace: {Error.StackTrace}";

                if (Error.InnerException is not null)
                {
                    errorMessage += $"Inner Exception Message: {Error.InnerException.Message}, " +
                        $"Inner Exception Stack Trace: {Error.InnerException.StackTrace}";

                }
            }

            return errorMessage;
        }
    }
}
