using System;

namespace BusinessIntelligence.SPM.Data
{
    public class ConsumerRegistration
    {
        public string RequestId { get; set; }
        public DateTime RequestDateTime { get; set; } = DateTime.Now;
        public string ConsumerNumber { get; set; } //AccountID
        public DateTime PrePaymentStartDate { get; set; }= DateTime.Now;
        #nullable enable
        public string? MeterSrno { get; set; }
        public float? SanctionedLoad { get; set; } = 0;
        public string? SanctionedLoadUnit { get; set; } //loadunit
        public string? TariffCategory { get; set; } //supplyTypecode
        public float? InitialReading { get; set; } = 0;
        public float? InitialBalance { get; set; } = 0; //initialBalance PrepaidOpeningbalance
        public float? Arrears { get; set; }
        public float? LPSC { get; set; }
        public string? IsPrivilageConsumer { get; set; }= "0"; //0
        public string? GreenEnergyflag { get; set; }
        public string? NetMeterFlag { get; set; }
        public string? ShuntCapacitorflag { get; set; }
        public string? EdApplicable { get; set; }
        #nullable restore

    }
}
