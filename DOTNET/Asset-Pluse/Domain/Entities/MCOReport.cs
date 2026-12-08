using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Domain.Entities
{
    [Keyless]
    public class MCOReport
    {
        public string PhaseType { get; set; } = string.Empty;

        public string InstallationType { get; set; } = string.Empty;

        public long TotalMI { get; set; }

        public long MCOSent { get; set; }

        public long MCOReceived { get; set; }
        public MCOReport(string PhaseType, string InstallationType, long TotalMI, long MCOSent, long MCOReceived)
        {
            this.PhaseType = PhaseType ?? throw new ArgumentException("Required");
            this.InstallationType = InstallationType;
            this.TotalMI = TotalMI;
            this.MCOSent = MCOSent;
            this.MCOReceived= MCOReceived;
        }
    }
}
