using System;
using System.ComponentModel;

namespace BusinessIntelligence.SPM.Data.Request
{
    public class ConsumerRegistrationUppclRequest
    {
        public string RequestId { get; set; }
        //public DateTime RequestDateTime { get; set; } = DateTime.Now;
        public string RequestDateTime { get; set; }
        public string ConsumerNumber { get; set; }
        public string MeterNumber { get; set; }
        //public DateTime PrepaymentStartDate { get; set; } = DateTime.Now;
        public string PrepaymentStartDate { get; set; }
        public decimal SanctionedLoad { get; set; }
        [DefaultValue("KWH")]
        public string SanctionedLoadUnit { get; set; }
        public string TariffCategory { get; set; }
        public decimal InitialReading { get; set; }
        public decimal InitialBalance { get; set; }
        [DefaultValue(false)]
        public bool IsPrivilegeConsumer { get; set; }
        public decimal Arrear { get; set; }
        public string CallerId { get; set; }
        public decimal Lpsc { get; set; } = 0;
        public string GreenEnergyFlag { get; set; }
        public string ShuntCapacitorFlag { get; set; }
        public string EdApplicable { get; set; }
        public string? NetMeterFlag { get; set; }
        public string? PrepaidPostpaidflag { get; set; }
        public int? PowerLoomCount { get; set; }
        public long? MobileNumber { get; set; }
        public long? WhatsAppNumber { get; set; }
        public string? EmailId { get; set; }
        public string? MeterPhase { get; set; }
        public string LocationCode { get; set; }
        public string? Param1 { get; set; }
        public string? Param2 { get; set; }
        public string? Param3 { get; set; }
        //meteringVoltage
        public string? Param4 { get; set; }
        //supplyVoltage
        public string? Param5 { get; set; }
        //1.17 version consumerType  This element will pass the value whether Consumer is Temporary or Permanent.T - Temporary P - Permanent
        public string? ConsumerType { get; set; }
        //public DateTime? FromDate { get; set; } = DateTime.Now;
        public string? FromDate { get; set; }
        //public DateTime? ToDate { get; set; } = DateTime.Now;
        public string? ToDate { get; set; }
        //public DateTime? CustomerEntryDate { get; set; } = DateTime.Now;
        public string? CustomerEntryDate { get; set; }
        //public DateTime? OffSeasonstartDate { get; set; } = DateTime.Now;
        public string? OffSeasonstartDate { get; set; }
        //public DateTime? OffSeasonendDate { get; set; } = DateTime.Now;
        public string? OffSeasonendDate { get; set; }
        public string? OffSeasonbenifitFlag { get; set; }
        public string? OffSeasonviolationCount { get; set; }
        public decimal? OffSeasonload { get; set; }
    }

}

