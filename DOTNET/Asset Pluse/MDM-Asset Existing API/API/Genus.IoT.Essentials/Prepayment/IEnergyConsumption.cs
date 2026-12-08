namespace Genus.IoT.Essentials.Prepayment
{
    public interface IEnergyConsumption
    {
        decimal ImportEnergy { get; }
        decimal ExportEnergy { get; }
        decimal NetEnergy { get; set; }
    }
}
