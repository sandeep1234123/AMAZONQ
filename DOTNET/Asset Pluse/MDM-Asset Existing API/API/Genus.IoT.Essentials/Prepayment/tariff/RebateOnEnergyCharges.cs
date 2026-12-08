namespace Genus.IoT.Essentials.Prepayment
{
    public class RebateOnEnergyCharges :
        IRebate
    {
        public string Name { get; set; }

        public decimal Percent { get; set; }

        public AmountAndDescription CalculateRebate(Subject subject, ChargeCalculation charges)
        {
            AmountAndDescription amountAndDesc = null;

            decimal energyCharges = charges.EnergyCharges.Amount;

            if (energyCharges > 0)
            {
                decimal rebateAmount = Math.Round((energyCharges * Percent) / 100, 2);

                amountAndDesc = new AmountAndDescription();
                amountAndDesc.Amount = rebateAmount;
                amountAndDesc.CalculationName = $"{Name}";
                amountAndDesc.Rate = $"{Percent:0.000} %";
                amountAndDesc.CalculationDetails = $"{Percent:0.000}% of ₹ {energyCharges:0.00} = ₹ {rebateAmount}";
            }

            return amountAndDesc;
        }
    }
}
