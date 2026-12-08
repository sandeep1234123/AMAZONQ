using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Response
{
    public class WFMInstallationReportResponse
    {
        public string Region { get; set; }
        public string Zone { get; set; }
        public string Circle { get; set; }
        public string InstallationType { get; set; }
        public string Src { get; set; }
        public string InstlType { get; set; }
        public long TotalInstallation { get; set; }
        public string PendingForApprovalInWFM { get; set; }
        public long DataPushToMSEDCL { get; set; }
        public long ConsumerInError { get; set; }
        public long RejectedByMSEDCL { get; set; }
    }
}
