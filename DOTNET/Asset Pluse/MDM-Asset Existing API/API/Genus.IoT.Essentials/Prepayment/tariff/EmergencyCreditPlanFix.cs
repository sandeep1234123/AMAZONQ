namespace Genus.IoT.Essentials.Prepayment
{
    public class EmergencyCreditPlanFix :
        IEmergencyCreditPlan
    {
        public decimal MaxEmergencyCreditAmount { get; private set; }

        public EmergencyCreditPlanFix(decimal maxEmergencyCreditAmount)
        {
            this.MaxEmergencyCreditAmount = maxEmergencyCreditAmount;
        }

        public EmergencyCreditStatus IsEmergencyCreditOver(decimal currentBalance, decimal sanctionLoad)
        {
            return new EmergencyCreditStatus(this.MaxEmergencyCreditAmount, currentBalance, DateTime.Now);
        }
    }
}
