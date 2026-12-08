namespace Genus.IoT.Essentials.Prepayment
{
    
    public class MeteringModeChangeRequest : ChangeRequest
    {
        public Metering.MeteringMode Mode { get; set; }
        public decimal? ExportUnitRate { get; set; }
    }
}
