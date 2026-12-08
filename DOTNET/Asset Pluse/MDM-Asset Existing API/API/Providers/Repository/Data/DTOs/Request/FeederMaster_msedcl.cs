using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class FeederMaster_msedcl
    {
        #nullable enable
        public string? REQUEST_ID { get; set; }
        public string? BU { get; set; }
        public string? SUBSTATION_CODE { get; set; }
        public string? FEEDER_CODE { get; set; }
        public string? FEEDER_NAME { get; set; }
        public int? FEEDER_TYPE { get; set; }
        public string? FEEDER_COMMISSIONING_DATE { get; set; }
        public int? FEEDER_VOLTAGE_LEVEL { get; set; }
        public string? FEEDER_MERC_FLAG { get; set; }
        public string? FEEDER_STATUS_FLAG { get; set; }
        #nullable enable
    }

}
