namespace Genus.IoT.Essentials.Prepayment
{
    public class LowBalanceThresholdPlanFix :
        ILowBalanceThresholdPlan
    {
        public decimal LowBalanceThreshold { get; private set; }

        public LowBalanceThresholdPlanFix(decimal lowBalanceThreshold)
        {
            this.LowBalanceThreshold = lowBalanceThreshold;
        }
        public LowBalanceStatus IsLowBalance(decimal currentBalance, decimal sanctionLoad)
        {
            return new LowBalanceStatus(this.LowBalanceThreshold, currentBalance, DateTime.Now);
        }
    }
}
