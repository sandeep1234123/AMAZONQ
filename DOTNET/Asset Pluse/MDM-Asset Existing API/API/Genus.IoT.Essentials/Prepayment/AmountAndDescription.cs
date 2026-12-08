using System;

namespace Genus.IoT.Essentials.Prepayment
{
    public class AmountAndDescription
    {
        public decimal Amount { get; set; }
        public string? CalculationName { get; set; }
        public string Rate { get; set; }
        public Object CalculationDetails { get; set; }
    }
}
