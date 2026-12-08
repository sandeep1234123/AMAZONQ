namespace Genus.IoT.Essentials.Prepayment
{
    public class FixedChargesPlanStandard :
          IFixedChargesPlan
    {
        public decimal MonthlyCharge { get; }
        public FixedChargesPlanStandard(decimal monthlyCharge)
        {
            MonthlyCharge = monthlyCharge;
        }
        public AmountAndDescription CalculateFixedCharges(Subject subject)
        {
            string remarks = string.Empty;
            string calculation = string.Empty;
            decimal applicableFixedCharges = 0;

            if (subject.Unbilled.ReadingDate.IsFirstMonthReading(subject.DateOfConversion))
            {
                remarks = "First Month";
            }
            else
            {
                int daysInMonth = subject.Unprocessed.ReadingDate.DaysInMonthOfReadingDate();
                applicableFixedCharges = (MonthlyCharge / daysInMonth) * subject.Unbilled.Span;
                applicableFixedCharges = Math.Round(applicableFixedCharges, 2);

                calculation = $"(Monthly Charge {MonthlyCharge} / Days In Month ({daysInMonth})) * Number Of Days ({subject.Unbilled.Span})";
            }

            Dictionary<string, object> fixChargeDetails = new Dictionary<string, object>()
            {
                { "MonthlyCharge", $"₹ {MonthlyCharge:0.00}"},
                { "NoOfDays", subject.Unbilled.Span},
                { "Calculation",calculation},
                { "Amount", applicableFixedCharges},
                { "Remarks", remarks}
            };

            AmountAndDescription amountAndDescription = new AmountAndDescription()
            {
                CalculationName = "Fixed Charges",
                Amount = applicableFixedCharges,
                CalculationDetails = fixChargeDetails
            };

            return amountAndDescription;
        }
    }
}
