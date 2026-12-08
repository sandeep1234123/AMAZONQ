namespace Genus.IoT.Essentials.Prepayment
{
    public class TaxConsumedUnitSlabBased : SlabBasedChargePlan,
       ITax
    {
        public string Name { get; set; }

        public bool AppliesAfterRebate { get; set; } = false;

        public AmountAndDescription CalculateTax(Subject subject)
        {
            AmountAndDescription amountAndDesc = null;
            decimal unitPrice = 0;

            decimal consumption = (subject.Unbilled as IEnergyConsumption).NetEnergy;

            if (consumption > 0)
            {
                Slab<decimal> applicableSlab = GetApplicableSlab(subject.SanctionLoad);
                unitPrice = applicableSlab.Value;
                decimal taxAmount = Math.Round(consumption * unitPrice, 2);

                amountAndDesc = new AmountAndDescription();
                amountAndDesc.Amount = taxAmount;
                amountAndDesc.CalculationName = $"{Name} Tax (AfterRebate? {AppliesAfterRebate})";
                amountAndDesc.CalculationDetails = $"₹ {unitPrice:0.00} * {consumption:0.00} units = ₹ {taxAmount}";
            }

            return amountAndDesc;
        }
    }
}


