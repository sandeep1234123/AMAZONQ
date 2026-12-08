using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model
{
    public class HierarchyChangeRequestSync
    {
        public string Dtcfdr { get; set; }
        public string OfficeHierarchy { get; set; }
        public string SubstationCode { get; set; }
        public string SubstationName { get; set; }
        public string FeederCode { get; set; }
        public string FeederName { get; set; }
        public string FeederCategory { get; set; }
        public string FeederSupplyVoltage { get; set; }
        public string DtcCode { get; set; }
        public string DtcName { get; set; }
        public string DtcAddress { get; set; }
        public int? DtcKva { get; set; }
        public float? Latitude { get; set; }
        public float? Longitude { get; set; }
        public string MeterNo { get; set; }
        public string MeterMake { get; set; }
        public int Mf { get; set; }
        public string MeterCtRatio { get; set; }
        public string MeterPtRatio { get; set; }
        public string ExternalCtRatio { get; set; }
        public string ExternalPtRatio { get; set; }
        public int RequestType { get; set; }
        public DateTime EffectiveDate { get; set; }
    }


}
