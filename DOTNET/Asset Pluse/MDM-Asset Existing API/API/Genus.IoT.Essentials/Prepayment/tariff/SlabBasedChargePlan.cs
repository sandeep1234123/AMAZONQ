namespace Genus.IoT.Essentials.Prepayment
{
    public class SlabBasedChargePlan : BaseChargesPlan
    {
        public SortedList<int, Slab<decimal>> Slabs { get; set; }

        protected Slab<decimal> GetApplicableSlab(decimal valueToLookFor, decimal factor = 1)
        {
            Slab<decimal> applicableSlab = null;

            foreach (Slab<decimal> slab in Slabs.Values)
            {
                if (valueToLookFor > slab.Range.Start * factor && valueToLookFor <= slab.Range.End * factor)
                {
                    applicableSlab = slab;
                    break;
                }
            }

            return applicableSlab;
        }
    }
}
