namespace Genus.IoT.Essentials.Prepayment
{
    public class EmergencyCreditStatus
    {
        public decimal? ApplicableEmergencyCreditAmount { get; private set; }

        public bool IsOnEmergenyCredit { get; set; }
        public DateTime OnEmergenyCreditSince { get; private set; }

        public decimal Balance { get; private set; }

        public DateTime BalanceAsOn { get; private set; }

        public bool IsEmergencyCreditExhausted { get; private set; }

        public EmergencyCreditStatus(decimal applicableEmergencyCredit, decimal balanceConsider, DateTime dateOfConsideration)
        {
            this.ApplicableEmergencyCreditAmount = applicableEmergencyCredit;
            this.Balance = balanceConsider;
            this.BalanceAsOn = dateOfConsideration;

            this.IsOnEmergenyCredit = balanceConsider < 0 ? true : false;
            if(IsOnEmergenyCredit)
            {
                OnEmergenyCreditSince = DateTime.Now;
            }

            this.IsEmergencyCreditExhausted = this.Balance < (this.ApplicableEmergencyCreditAmount * -1);
        }
    }
}
