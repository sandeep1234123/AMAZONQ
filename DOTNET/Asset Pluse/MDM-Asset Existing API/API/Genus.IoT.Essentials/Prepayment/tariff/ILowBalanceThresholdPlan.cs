namespace Genus.IoT.Essentials.Prepayment
{
    public interface ILowBalanceThresholdPlan
    {
        LowBalanceStatus IsLowBalance(decimal currentBalance, decimal sanctionLoad);
    }
}
