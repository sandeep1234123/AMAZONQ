namespace Genus.IoT.Essentials.Prepayment
{
    public class Range<TType>
    {
        public TType Start { get; set; }
        public TType End { get; set; }
        public Range()
        { }
        public Range(TType start, TType end)
        {
            this.Start = start;
            this.End = end;
        }
    }
}
