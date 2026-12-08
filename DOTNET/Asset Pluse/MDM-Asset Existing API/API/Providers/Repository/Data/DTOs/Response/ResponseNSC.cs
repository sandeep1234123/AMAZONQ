using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Response
{
    public class ResponseNSC
    {
        public string StatusCode { get; set; }
        public string Status { get; set; }
        public string StatusMsg { get; set; }
        public string RegistrationNumber { get; set; }
    }
}
