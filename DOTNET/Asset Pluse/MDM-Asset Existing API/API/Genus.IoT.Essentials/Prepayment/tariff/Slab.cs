namespace Genus.IoT.Essentials.Prepayment
{
    public class Slab<TType>
    {
        public Range<TType> Range { get; set; }

        public decimal Value { get; set; }

        public Slab()
        { }

        public Slab(TType start, TType end, decimal value)
        {
            Range = new Range<TType>(start, end);
            Value = value;
        }
    }
}
