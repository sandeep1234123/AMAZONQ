namespace Genus.IoT.Essentials.Prepayment
{
    public class EnergyChargesPlanSlab : SlabBasedChargePlan, IEnergyChargesPlan
    {
        public AmountAndDescription CalculateEnergyCharges(Subject subject)
        {
            decimal totalSolarUnitsCredit = subject.SolarUnitsCredit;
            decimal oldSolarUnitsAdjusted = 0;
            decimal newSolarUnitsCredit = 0;

            IEnergyConsumption billed = subject.Billed;
            IEnergyConsumption unbilled = subject.Unbilled;
            //unbilled.NetEnergy = unbilled.ImportEnergy - unbilled.ExportEnergy;

            Dictionary<string, object> solarUnitsMgmt = new Dictionary<string, object>();
            if(unbilled.NetEnergy > 0 && subject.SolarUnitsCredit > 0)
            {
                if(Math.Abs(unbilled.NetEnergy) > subject.SolarUnitsCredit)
                {
                    oldSolarUnitsAdjusted = subject.SolarUnitsCredit;
                    newSolarUnitsCredit = 0;
                    totalSolarUnitsCredit = 0;
                    unbilled.NetEnergy = Math.Abs(unbilled.NetEnergy) - subject.SolarUnitsCredit;
                }  
                else
                {
                    oldSolarUnitsAdjusted = Math.Abs(unbilled.NetEnergy);
                    newSolarUnitsCredit = 0;
                    totalSolarUnitsCredit = subject.SolarUnitsCredit - Math.Abs(unbilled.NetEnergy);
                    unbilled.NetEnergy = 0;
                }

                solarUnitsMgmt.Add("oldSolarUnitsAdjusted", oldSolarUnitsAdjusted);
                solarUnitsMgmt.Add("newSolarUnitsCredit", newSolarUnitsCredit);
                solarUnitsMgmt.Add("totalSolarUnitsCredit", totalSolarUnitsCredit);
            }
            else if(unbilled.NetEnergy < 0)
            {
                oldSolarUnitsAdjusted = 0;
                newSolarUnitsCredit = Math.Abs(unbilled.NetEnergy);
                totalSolarUnitsCredit += newSolarUnitsCredit;

                solarUnitsMgmt.Add("oldSolarUnitsAdjusted", oldSolarUnitsAdjusted);
                solarUnitsMgmt.Add("newSolarUnitsCredit", newSolarUnitsCredit);
                solarUnitsMgmt.Add("totalSolarUnitsCredit", totalSolarUnitsCredit);

                unbilled.NetEnergy = 0;
            }

            decimal applicableEnergyCharges = 0;
            List<Dictionary<string, object>> slabCalculationDesc = new List<Dictionary<string, object>>();

            decimal consumptionToLookForInSlabs = billed.NetEnergy;

            if (unbilled.NetEnergy > 0)
            {
                decimal slabFactor = CalculateSlabFactor(subject);
                do
                {
                    decimal unitsToBeChargedInThisSlab = 0;

                    Slab<decimal> applicableSlab = GetApplicableSlab(consumptionToLookForInSlabs + Convert.ToDecimal(0.0001), slabFactor);

                    if (applicableSlab != null)
                    {
                        if (billed.NetEnergy + unbilled.NetEnergy > applicableSlab.Range.End * slabFactor)
                        {
                            unitsToBeChargedInThisSlab = applicableSlab.Range.End * slabFactor - consumptionToLookForInSlabs;
                        }
                        else
                        {
                            unitsToBeChargedInThisSlab = billed.NetEnergy + unbilled.NetEnergy - consumptionToLookForInSlabs;
                        }

                        decimal charges = Math.Floor(unitsToBeChargedInThisSlab * applicableSlab.Value * 100) / 100;
                        applicableEnergyCharges += charges;
                        slabCalculationDesc.Add(new Dictionary<string, object>()
                        {
                            { "SlabStart",applicableSlab.Range.Start * slabFactor },
                            { "SlabEnd", applicableSlab.Range.End * slabFactor},
                            { "SlabRate", applicableSlab.Value},
                            { "UnitsCharged", unitsToBeChargedInThisSlab},
                            { "Amount", charges}
                        });

                        consumptionToLookForInSlabs += unitsToBeChargedInThisSlab;
                    }
                    else
                    {
                        //TODO: Generate Alert
                        break;
                    }
                }
                while (consumptionToLookForInSlabs < billed.NetEnergy + unbilled.NetEnergy);
            }
            else
            {
                slabCalculationDesc.Add(new Dictionary<string, object>()
                {
                    { "ExportEnergy",$"{unbilled.ExportEnergy:0.00}" },
                    { "ImportEnergy", $"{unbilled.ImportEnergy:0.00}"}
                });
            }

            AmountAndDescription amountAndDescription = new AmountAndDescription()
            {
                CalculationName = "Energy Charges",
                Amount = applicableEnergyCharges,
                CalculationDetails =  new { slabs = slabCalculationDesc, solarUnitsMgmt = solarUnitsMgmt }
            };

            return amountAndDescription;
        }

        private decimal CalculateSlabFactor(Subject subject)
        {
            decimal slabFactor = 1;

            if (subject.Unbilled.ReadingDate.IsFirstMonthReading(subject.DateOfConversion))
            {
                decimal daysInMonth = subject.DateOfConversion.DaysInMonthOfConversionDate();
                decimal daysRemainingInMonth = daysInMonth - subject.DateOfConversion.Day;

                slabFactor = Math.Round(daysRemainingInMonth / daysInMonth, 2);
            }

            return slabFactor;
        }
    }
}
