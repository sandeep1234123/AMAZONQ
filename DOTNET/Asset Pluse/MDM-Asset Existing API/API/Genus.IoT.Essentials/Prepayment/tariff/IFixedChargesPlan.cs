namespace Genus.IoT.Essentials.Prepayment
{
    public interface IFixedChargesPlan
    {
        AmountAndDescription CalculateFixedCharges(Subject subject);
    }
}
