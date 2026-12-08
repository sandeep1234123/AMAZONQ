namespace Genus.IoT.Essentials.Prepayment
{
    public interface IRebate
    {
        string Name { get; set; }

        AmountAndDescription CalculateRebate(Subject subject, ChargeCalculation charges);
    }
}
