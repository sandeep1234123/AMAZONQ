namespace Genus.IoT.Essentials.Prepayment
{
    public interface ITax
    {
        string Name { get; set; }

        bool AppliesAfterRebate { get; set; }

        AmountAndDescription CalculateTax(Subject subject);
    }
}
