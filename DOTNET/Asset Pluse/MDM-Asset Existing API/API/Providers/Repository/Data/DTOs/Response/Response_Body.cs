using System.Collections.Generic;
using System.Data;
using System.Net;

namespace Providers.Repository.Data.DTOs.Response
{
    public class Response_Body
    {
        public IEnumerable<dynamic> data { get; set; }
        public HttpStatusCode status { get; set; }
        public string message { get; set; }
        public string tabledata { get; set; }
        public DataTable gridData { get; set; }
        public int totalRecords { get; set; }
        public string meterType { get; set; }
        public string profileName { get; set; }
        public int configId { get; set; }
        public object classData { get; set; }
        public string discom { get; set; }
        public string reportFilters { get; set; }

    }
}
