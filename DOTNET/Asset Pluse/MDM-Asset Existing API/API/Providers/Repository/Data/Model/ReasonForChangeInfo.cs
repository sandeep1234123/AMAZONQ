using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model
{
    public class RfcCodeInfo
    {
        public string RFCCode { get; set; }
        public string DisplayName { get; set; }
        public string MeterStatus { get; set; }
        public string OldMeterStatusEvent { get; set; }
    }


    public static class RfcCodeLookup
    {
        public static readonly Dictionary<string, RfcCodeInfo> RfcCodes = new Dictionary<string, RfcCodeInfo>
        {
            { "MBRN", new RfcCodeInfo { RFCCode = "MBRN", DisplayName = "Meter Burnt", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } },
            { "MDOT", new RfcCodeInfo { RFCCode = "MDOT", DisplayName = "Meter Display out", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } },
            { "MHOL", new RfcCodeInfo { RFCCode = "MHOL", DisplayName = "Meter Hole", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } },
            { "MTBR", new RfcCodeInfo { RFCCode = "MTBR", DisplayName = "Meter Terminal Burnt", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } },
            { "THEFT", new RfcCodeInfo { RFCCode = "THEFT", DisplayName = "Theft Suspected / Confirmed", MeterStatus = "Faulty", OldMeterStatusEvent = "HandoverToUtility" } },
            { "MTMP", new RfcCodeInfo { RFCCode = "MTMP", DisplayName = "Meter Tamper", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } },
            { "LDCG", new RfcCodeInfo { RFCCode = "LDCG", DisplayName = "Meter Replacement due to Load Change", MeterStatus = "OK", OldMeterStatusEvent = "Inventory" } },
            { "NCOM", new RfcCodeInfo { RFCCode = "NCOM", DisplayName = "Not Communicating After Installation", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } },
            { "TCRQ", new RfcCodeInfo { RFCCode = "TCRQ", DisplayName = "Tariff Category Reclassification", MeterStatus = "OK", OldMeterStatusEvent = "Inventory" } },
            { "MTDM", new RfcCodeInfo { RFCCode = "MTDM", DisplayName = "Physical Damage", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } },
            { "RPLN", new RfcCodeInfo { RFCCode = "RPLN", DisplayName = "Repetitive Billing Anomalies", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } },
            { "MERR", new RfcCodeInfo { RFCCode = "MERR", DisplayName = "Meter Error / Calibration Fault (RTC Drift)", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } },
            { "COMF", new RfcCodeInfo { RFCCode = "COMF", DisplayName = "Communication Failure", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } },
            { "MTFR", new RfcCodeInfo { RFCCode = "MTFR", DisplayName = "Meter Firmware Upgrade Required", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } },
            { "QACF", new RfcCodeInfo { RFCCode = "QACF", DisplayName = "Quality Check Failed", MeterStatus = "Faulty", OldMeterStatusEvent = "Scrapped" } }
        };

        public static RfcCodeInfo GetByCode(string rfcCode)
        {
            return RfcCodes.TryGetValue(rfcCode, out var info) ? info : null;
        }
    }

}
