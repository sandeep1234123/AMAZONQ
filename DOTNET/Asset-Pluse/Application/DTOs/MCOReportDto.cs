using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.DTOs
{
    public class MCOReportDto
    {
        public string PhaseType { get; set; } = string.Empty;

        public string InstallationType { get; set; } = string.Empty;

        public long TotalMI { get; set; }

        public long MCOSent { get; set; }

        public long MCOReceived { get; set; }
    }
}
