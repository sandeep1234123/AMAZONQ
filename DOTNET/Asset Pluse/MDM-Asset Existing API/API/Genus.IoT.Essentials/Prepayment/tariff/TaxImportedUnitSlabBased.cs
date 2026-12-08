namespace Genus.IoT.Essentials.Prepayment
{
    public class TaxImportedUnitSlabBased : SlabBasedChargePlan,
       ITax
    {
        public string Name { get; set; }

        public bool AppliesAfterRebate { get; set; } = false;

        public AmountAndDescription CalculateTax(Subject subject)
        {
            AmountAndDescription amountAndDesc = null;
            decimal unitPrice;

            decimal importedUnits = (subject.Unbilled as IEnergyConsumption).ImportEnergy;

            if (importedUnits > 0)
            {
                Slab<decimal> applicableSlab = GetApplicableSlab(subject.SanctionLoad);
                unitPrice = applicableSlab.Value;
                decimal taxAmount = Math.Round(importedUnits * unitPrice, 2);

                amountAndDesc = new AmountAndDescription();
                amountAndDesc.Amount = taxAmount;
                amountAndDesc.CalculationName = $"{Name}";
                amountAndDesc.Rate = $"₹ {unitPrice:0.00} / {subject.BillingParameter}";
                amountAndDesc.CalculationDetails = $"₹ {unitPrice:0.00} * {importedUnits:0.00} units = ₹ {taxAmount}";
            }

            return amountAndDesc;
        }
    }
}


