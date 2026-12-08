using System.Net;

namespace Providers.Repository.Data.DTOs.Response
{
    public class StatusResponse
    {
        public HttpStatusCode status { get; set; }
        public string message { get; set; }
    }
}
