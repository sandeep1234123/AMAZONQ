namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class DTAnalysisConfiguration : AnalysisConfiguration
    {

    }
    public class FeederAnalysisConfiguration : AnalysisConfiguration
    {

    }
    public class AnalysisConfiguration
    {
        public double VoltageRating { get; set; }
        public int MinPowerOutageDurationInMins { get; set; }
        public ParameterStudyCriteria HighestCurrent { get; set; }

        public decimal[] LoadingStats { get; set; }
        public int UnloadedCriteriaMins { get; set; }
        public int OverloadedCriteriaMins { get; set; }
        public int UnbalancedCriteriaMins { get; set; }

        public ParameterStudyCriteria PhaseVoltage { get; set; }
        public ParameterStudyCriteria VoltageImbalance { get; set; }

    }
}
