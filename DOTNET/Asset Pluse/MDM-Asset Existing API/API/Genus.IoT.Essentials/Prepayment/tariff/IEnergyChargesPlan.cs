namespace Genus.IoT.Essentials.Prepayment
{
    public interface IEnergyChargesPlan
    {
        AmountAndDescription CalculateEnergyCharges(Subject subject);
    }
}
