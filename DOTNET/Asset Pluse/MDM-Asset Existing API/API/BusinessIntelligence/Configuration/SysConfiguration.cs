using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Configuration
{
    public class SysConfiguration
    {
        public bool IsThumbnailGenerate { get; set; }
        public string Environment { get; set; }
        public bool Notification { get; set; }
        public bool NwtCheck { get; set; }
        public string UtilityName { get; set; }
        public int UtilityId { get; set; }
        public int BlkImprtPrcssOverTimeLmtMin { get; set; }
        public string OfficeHierarchySeparator { get; set; }
        public string CommaSeparateInstallationTypesForNWDevice { get; set; }
        public string SPMBaseUrl { get; set; }
        public string MSEDCLBaseUrl { get; set; }
        public string NFMSBaseURL {  get; set; }
        public string RJBaseUrl { get; set; }
        public string MIDataShareFileName { get;set; }
        public string MIDataShareFileNameSM { get; set; }
        public string AMISPCode { get; set; }
        public string AppServiceKey { get; set; }
        public string NSCBaseUrl { get; set; }

        public string WFMBaseUrl { get; set; }
        public int JhatpatSyncCount { get; set; }
        public string WFMToken  { get; set; }

    }
}
