global using System.Collections.Generic;

namespace Genus.IoT.Essentials.Prepayment
{
    public class Tariff
    {
        public int InternelID { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public BillingParameter BillingParameter { get; set; }
        public decimal MinimumSanctionLoad { get; set; }
        public decimal MaximumSanctionLoad { get; set; }
        public decimal OverLoadLimit { get; set; }
        public DateTime ActivatedDate { get; set; }
        public DateTime? ActiveUntil { get; set; }
        public string? Version { get; set; }
        public HolidayCalendar Calendar { get; set; }
        public List<Weekend> WeekEnds { get; set; }
        public TimeSpan HappyHourStart { get; set; }
        public TimeSpan HappyHourEnd { get; set; }
        public IEnergyChargesPlan EnergyChargesPlan { get; set; }
        public IFixedChargesPlan FixedChargesPlan { get; set; }

        public ITax ED { get; set; }
        public ITax GreenCess { get; set; }
        public ITax FPPC { get; set; }
        public IRebate PrepaidRebate { get; set; }

        public List<ITax> Taxes { get; set; }
        public List<IRebate> Rebates { get; set; }
        public ILowBalanceThresholdPlan LowBalancePlan { get; set; }
        public IEmergencyCreditPlan EmergencyCreditPlan { get; set; }

        public IDisconnectionPlan DisconnectionPlan { get; set; }
        public bool ForceAutoDisconnect { get; set; }
        public bool ForceAutoConnect { get; set; }
        public decimal InitialBalance { get; set; }

        public bool HasSwitchOver { get; set; }
        public ISwitchOverComparer SwitchOverComparer { get; set; }
        public String SwitchOverTariff { get; set; }
        public bool ProrataEnergyChargesForFirstMonth { get; set; } = false;
        public bool NoFixedChargesForFirstMonth { get; set; } = false;
        public int GracePeriod { get;set; }
        public bool DeductArrearEmiDuringGracePeriod { get;set; }

        public Tariff()
        {
            Taxes = new List<ITax>();
            Rebates = new List<IRebate>();
        }
    }
}
