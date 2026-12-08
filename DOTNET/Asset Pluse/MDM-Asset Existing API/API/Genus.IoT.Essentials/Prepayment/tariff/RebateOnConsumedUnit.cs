namespace Genus.IoT.Essentials.Prepayment
{
    public class RebateOnConsumedUnits :
        IRebate
    {
        public string Name { get; set; }

        public decimal UnitPrice { get; set; }

        public AmountAndDescription CalculateRebate(Subject subject, ChargeCalculation charges)
        {

            AmountAndDescription amountAndDesc = null;

            decimal consumption = (subject.Unbilled as IEnergyConsumption).NetEnergy;

            if (consumption > 0)
            {
                decimal rebateAmount = Math.Round(consumption * UnitPrice, 2);

                amountAndDesc = new AmountAndDescription();
                amountAndDesc.Amount = rebateAmount;
                amountAndDesc.Rate = $"₹ {UnitPrice:0.00} / {subject.BillingParameter}";
                amountAndDesc.CalculationName = $"{Name}";
                amountAndDesc.CalculationDetails = $"₹ {UnitPrice:0.00} * {consumption:0.00} units = ₹ {rebateAmount}";
            }

            return amountAndDesc;
        }
    }
}
