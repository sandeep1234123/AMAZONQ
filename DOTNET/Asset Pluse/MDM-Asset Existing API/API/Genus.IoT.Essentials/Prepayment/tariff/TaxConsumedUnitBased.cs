namespace Genus.IoT.Essentials.Prepayment
{
    public class TaxConsumedUnitBased :
       ITax
    {
        public string Name { get; set; }

        public bool AppliesAfterRebate { get; set; } = false;

        public decimal UnitPrice { get; set; }

        public AmountAndDescription CalculateTax(Subject subject)
        {
            AmountAndDescription amountAndDesc = null;

            decimal consumption = (subject.Unbilled as IEnergyConsumption).NetEnergy;

            if (consumption > 0)
            {
                decimal taxAmount = Math.Round(consumption * UnitPrice, 2);

                amountAndDesc = new AmountAndDescription();
                amountAndDesc.Amount = taxAmount;
                amountAndDesc.Rate = $"₹ {UnitPrice:0.00} / {subject.BillingParameter}";
                amountAndDesc.CalculationName = $"{Name}";
                amountAndDesc.CalculationDetails = $"₹ {UnitPrice:0.00} * {consumption:0.00} units = ₹ {taxAmount}";
            }

            return amountAndDesc;
        }
    }
}


