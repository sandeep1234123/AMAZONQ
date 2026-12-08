using System;

namespace Genus.IoT.Essentials.Prepayment
{
    public class MonthlyChargeRecord
    {
        public string ConsumerNumber { get; set; }
        public string MeterNumber { get; set; }

        public DateTime BillingDate { get; set; }
        public DateTime ReadingDate { get; set; }

        public decimal OpeningKWh { get; set; }
        public decimal ClosingKWh { get; set; }

        public decimal OpeningKVAh { get; set; }
        public decimal ClosingKVAh { get; set; }

        public decimal OpeningKWhExport { get; set; }
        public decimal ClosingKWhExport { get; set; }

        public decimal OpeningKVAhExport { get; set; }
        public decimal ClosingKVAhExport { get; set; }
        public decimal MDkW { get; set; }
        public DateTime MDkWDate { get; set; }
        public decimal MDkVA { get; set; }
        public DateTime MDkVADate { get; set; }
        public decimal SanctionLoad { get; set; }

        public string TariffCode { get; set; }
        public string BillingParameter { get; set; }

        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }

        public decimal EnergyCharges { get; set; }
        public decimal FixedCharges { get; set; }
        public decimal ElectricityDuty { get; set; }
        public decimal GreenEnergyCess { get; set; }

        public decimal GreenPowerCharge { get; set; }
        public decimal FPPCA { get; set; }
        public decimal PrepaymentRebate { get; set; }

        public decimal SolarHeaterRebate { get; set; }
        
        public decimal ArrearSettled { get; set; }
        public decimal ArrearRemaining { get; set; }
        public decimal ArrearSurchargeDeductedLastMonth { get; set; }
        public decimal NewSurchargeOnArrearRemaining { get; set; }

        public decimal ArrearEDSettled { get; set; }
        public decimal ArrearEDRemaining { get; set; }
        public decimal ArrearEDSurchargeDeductedLastMonth { get; set; }
        public decimal NewSurchargeOnArrearEDRemaining { get; set; }

        public decimal TotalLastMonthLPSCSettled { get; set; }

        public decimal LPSCSettled { get; set; }
        public decimal LPSCRemaining { get; set; }

        public decimal DepartmentFixedCharges { get; set; }

        public decimal ChargedToDepartment { get; set; }
        public decimal CappingUnitsSettled { get; set; }
        public decimal CappingUnitsRemaining { get; set; }

        
        public decimal GovtSubsidyOnEC { get; set; }
        public decimal GovtSubsidyOnFC { get; set; }
        public decimal GovtSubsidyOnFPPCA { get; set; }
        public decimal GovtSubsidyPrepaymentRebateRecovered { get; set; }
        public decimal GovtSubsidySolarHeaterRebateRecovered { get; set; }

        public decimal TotalGovtSubsidy { get; set; }

        public decimal Amount { get; set; }
        public string RelayStatus { get; set; }
    }
}
