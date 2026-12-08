namespace Genus.IoT.Essentials.Prepayment
{
    public class FixedChargesPlanSlab : SlabBasedChargePlan, IFixedChargesPlan
    {
        public AmountAndDescription CalculateFixedCharges(Subject subject)
        {
            decimal applicableFixedCharges = 0;
            Dictionary<string, object> fixChargeDetails;;
            string remarks = string.Empty;

            DateTime readingDate = subject.Unbilled.ReadingDate;

            Slab<decimal> applicableSlab = GetApplicableSlab(subject.SanctionLoad);
            if (readingDate.IsFirstMonthReading(subject.DateOfConversion))
            {
                remarks = "First Month";
            }
            else
            {
                if (applicableSlab is not null)
                {
                    applicableFixedCharges = 
                        Math.Round(applicableSlab.Value * subject.SanctionLoad * 
                        subject.Unbilled.Span/ readingDate.DaysInMonthOfReadingDate() , 2);
                }
                else
                {
                    //TODO: Generate Alert
                }
            }
          
            fixChargeDetails = new Dictionary<string, object>() 
            {
                { "SlabStart", applicableSlab?.Range.Start},
                { "SlabEnd", applicableSlab?.Range.End},
                { "SlabRate", $"{applicableSlab?.Value}/{subject.BillingParameter.Replace("h", "", StringComparison.InvariantCultureIgnoreCase)}/month" },
                { "SanctionLoad", subject.SanctionLoad},
                { "NoOfDays", subject.Unbilled.Span},
                { "Amount", applicableFixedCharges},
                { "Remarks", remarks},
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
