namespace Genus.IoT.Essentials.Prepayment
{
    public class Subject
    {
        public string ConsumerNumber { get; set; }
        public string ConsumerName { get; set; }
        public string MeterID { get; set; }
        public string TariffCode { get; set; }
        public string BillingParameter { get; set; }

        public string MeteringMode { get; set; }
        public DateTime MeteringModeSince { get; set; }

        public DateTime DateOfConversion { get; set; }
        public decimal SanctionLoad { get; set; }

        public RelayStatus RelayStatus { get; set; }
        public DateTime RelayStatusSince { get; set; }

        public bool IsOnLowBalance { get; set; }
        public DateTime InOnLowBalanceSince { get; set; }

        public bool IsOnEmergencyCredit { get; set; }
        public DateTime InOnEmergencyCreditSince { get; set; }

        public string LastTransactionType { get; set; }
        public DateTime LastTransactionDateTime { get; set; }
        public Reading LastProcessed { get; set; }
        public Consumption Billed { get; set; }
        public Reading Unprocessed { get; set; }
        public Consumption Unbilled { get; set; }

        public ChargeCalculation ChargeCalculation { get; set; }

        public decimal CurrentBalance { get; set; }
        public decimal RemainingArrear { get; set; }
        public decimal RemainingLpsc { get; set; }
        public decimal ArrearEMI { get; set; }
        public bool IsEDApplicable { get; set; } = true;
        public DateTime EDFlagSince { get; set; }
        public bool IsGreenEnergyCessApplicable { get; set; } = true;
        public DateTime GreenEnergyCessFlagSince { get; set; }

        public DateTime LastBillDateTime { get; set; }
        public decimal LastPaymentAmount { get; set; }
        public DateTime LastPaymentDateTime { get; set; }
    
        public bool UseSwitchOverTariff { get; set; }

        public decimal SolarUnitsCredit { get; set; } = 0;

        public decimal InitialArrear { get; set; } = 0;
        public decimal InitialLPSc { get; set; } = 0;

        public decimal? MdkVA { get; set; }
        public decimal? MdkW { get; set; }

        public Tariff Tariff { get; set; }
    }
}
