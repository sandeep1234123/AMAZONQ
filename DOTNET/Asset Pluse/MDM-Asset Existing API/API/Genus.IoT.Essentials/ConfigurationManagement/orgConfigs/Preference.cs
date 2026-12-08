namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class Preference : Feature
    {
        internal Preference(Feature feature) : base(feature) { }
        public decimal Prepayment_MinRechargeAmount
        {
            get
            {
                return GetAttribute<decimal>("Prepayment_MinRechargeAmount", 0);
            }
            set
            {
                SetAttribute("Prepayment_MinRechargeAmount", value);
            }
        }

        public decimal Prepayment_MaxArrearPercentage
        {
            get
            {
                return GetAttribute<decimal>("Prepayment_MaxArrearPercentage", 50);
            }
            set
            {
                SetAttribute("Prepayment_MaxArrearPercentage", value);
            }
        }

        public uint Prepayment_MaxDaysToPredictFor
        {
            get
            {
                return GetAttribute<uint>("Prepayment_MaxDaysToPredictFor", 30);
            }
            set
            {
                SetAttribute("Prepayment_MaxDaysToPredictFor", value);
            }
        }

        public uint Prepayment_DaysAverageForPrediction
        {
            get
            {
                return GetAttribute<uint>("Prepayment_DaysAverageForPrediction", 7);
            }
            set
            {
                SetAttribute("Prepayment_DaysAverageForPrediction", value);
            }
        }

        public uint Control_LoadProfileLookBackPeriodInDays
        {
            get
            {
                return GetAttribute<uint>("Control_LoadProfileLookBackPeriodInDays", 7);
            }
            set
            {
                SetAttribute("Control_LoadProfileLookBackPeriodInDays", value);
            }
        }

        public uint Control_DailyEnergyLookBackPeriodInDays
        {
            get
            {
                return GetAttribute<uint>("Control_DailyEnergyLookBackPeriodInDays", 7);
            }
            set
            {
                SetAttribute("Control_DailyEnergyLookBackPeriodInDays", value);
            }
        }

        public uint Control_MaxDisconnectionAllowedInBatch
        {
            get
            {
                return GetAttribute<uint>("Control_MaxDisconnectionAllowedInBatch", 10000);
            }
            set
            {
                SetAttribute("Control_MaxDisconnectionAllowedInBatch", value);
            }
        }
    }
}
