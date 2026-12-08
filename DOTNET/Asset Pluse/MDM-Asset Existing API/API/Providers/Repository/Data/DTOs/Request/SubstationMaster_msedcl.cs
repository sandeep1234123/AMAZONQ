using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace Providers.Repository.Data.DTOs.Request
{
    public class SubstationMaster_msedcl
    {
        #nullable enable
        public string? REQUEST_ID { get; set; }
        public string? BU { get; set; }
        public string? SUBSTATION_CODE { get; set; }
        public string? SUBSTATION_NAME { get; set; }
        public string? COMMISSIONING_DATE { get; set; }
        public Decimal? SUBSTATION_LAT { get; set; }
        public Decimal? SUBSTATION_LONG { get; set; }
        public string? SUBSTATION_RATING { get; set; }
        public Decimal? INSTALLED_CAPACITY { get; set; }
        public string? STATUS_FLAG { get; set; }
        #nullable restore
    }
}
