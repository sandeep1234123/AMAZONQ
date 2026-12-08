namespace Genus.IoT.Essentials.Prepayment
{
    public interface IEmergencyCreditPlan
    {
        EmergencyCreditStatus IsEmergencyCreditOver(decimal currentBalance, decimal sanctionLoad);
    }
}
