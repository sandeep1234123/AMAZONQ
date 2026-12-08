namespace Genus.IoT.Essentials.Prepayment
{
    public class Charges
    {
        public string Type { get; set; }
        public Slab<decimal>[] Slabs { get; set; }
    }
}
