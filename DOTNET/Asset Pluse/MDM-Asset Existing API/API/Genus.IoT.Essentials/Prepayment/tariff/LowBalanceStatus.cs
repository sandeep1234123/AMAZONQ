namespace Genus.IoT.Essentials.Prepayment
{
    public class LowBalanceStatus
    {
        public decimal ApplicableLowBalanceThreshold { get; private set; }

        public decimal Balance { get; private set; }

        public DateTime BalanceAsOn { get; private set; }

        public bool IsBalanceLow { get; private set; }

        public DateTime OnLowBalanceSince { get; private set; }

        public LowBalanceStatus(decimal applicableThreshold, decimal balanceConsider, DateTime dateOfConsideration)
        {
            this.ApplicableLowBalanceThreshold = applicableThreshold;
            this.Balance = balanceConsider;
            this.BalanceAsOn = dateOfConsideration;

            this.IsBalanceLow = this.Balance < this.ApplicableLowBalanceThreshold;

            if(this.IsBalanceLow )
            {
                OnLowBalanceSince = DateTime.Now;
            }
        }
    }
}
