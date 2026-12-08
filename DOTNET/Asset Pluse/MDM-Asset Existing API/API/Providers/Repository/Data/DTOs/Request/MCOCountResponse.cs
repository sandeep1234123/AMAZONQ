using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class MCOCountResponse
    {
        public int MeterInstallationCount { get; set; }
        public int InitialMasterCount { get; set; }
    }


    public class MCO_AccID
    {
        public string? AccountID { get; set; }
        public string ErrorFile { get; set; }   // comes from EL column
    }
}
