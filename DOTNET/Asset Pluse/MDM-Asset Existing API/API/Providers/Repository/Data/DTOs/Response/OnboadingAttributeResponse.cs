using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Response
{
    public class BaseAck
    {
        public long RequestID { get; set; }
        public string AccountNo { get; set; }
        public string UtilityCode { get; set; }
        //public string? MeterNumber { get; set; }   // optional, only for meter mode
        public string? ServiceType { get; set; }   // optional, only for onboarding
        public string ResultCode { get; set; }
        public string ResultCodeDescription { get; set; }
    }

    public class CACAck
    {
        public long RequestID { get; set; }
        public string AccountNo { get; set; }
        public string UtilityCode { get; set; }
        //public string? MeterNumber { get; set; }   // optional, only for meter mode
        public string ResultCode { get; set; }
        public string ResultCodeDescription { get; set; }
    }

    // Onboarding
    public class ConsumerOnboardingResponse
    {
        public string TransactionID { get; set; }   // newly added
        public List<BaseAck> OnboardingResponse { get; set; } = new(); // corrected property name
    }

    // Attribute Change
    public class AttributeChangeResponse
    {
        public List<CACAck> CACResponse { get; set; } = new();
    }


}
