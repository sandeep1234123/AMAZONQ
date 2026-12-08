namespace Genus.IoT.Essentials.Prepayment
{
    public class PaymentModeChangeRequest : ChangeRequest
    {
        public PaymentModeChangeRequest() 
        {
            base.ChangeType = ChangeType.PaymentMode;
        }
        public Metering.PaymentMode PaymentMode { get; set; }
        public string TariffCode { get; set; }
        public decimal SanctionLoad { get; set; }

        public Metering.MeteringMode InitialMeteringMode { get; set; }
        
        public decimal InitialReadingkWh { get; set; }
        public decimal InitialReadingkVAh { get; set; }
        public decimal InitialReadingkWhExport { get; set; }
        public decimal InitialReadingkVAhExport { get; set; }

        public decimal InitialBalance { get; set; }
        public decimal InitialArrear { get; set;}
        public decimal InitialLPSC { get; set;}
        public decimal ArrearEMI { get; set; }

        public bool IsEDApplicable { get; set; }
        public bool IsGEChargeApplicable { get; set; }
    }
}
