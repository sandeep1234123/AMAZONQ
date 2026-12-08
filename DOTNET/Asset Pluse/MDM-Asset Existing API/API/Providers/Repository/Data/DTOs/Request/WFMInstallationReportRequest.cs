using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    internal class WFMInstallationReportRequest
    {
        public string? Region { get; set; }
        public string? Zone { get; set; }
        public string? Circle { get; set; }
    }
}
