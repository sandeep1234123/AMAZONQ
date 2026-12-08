global using Genus.IoT.Essentials.Extensions;

namespace Genus.IoT.Essentials.Prepayment
{
    public class ConsumptionBasedSwitchOverComparer : ISwitchOverComparer
    {
        private readonly decimal swithcOverConsumption;
        private readonly bool doProRata;

        public ConsumptionBasedSwitchOverComparer(decimal swithcOverConsumption, bool doProRata = false)
        {
            this.swithcOverConsumption = swithcOverConsumption;
            this.doProRata = doProRata;
        }

        public bool ShouldSwitchNow(Subject subject)
        {
            decimal threshold = swithcOverConsumption;
           
            if (doProRata)
            {
                if (subject.Unbilled.ReadingDate.IsFirstMonthReading(subject.DateOfConversion))
                {
                    decimal daysInMonth = subject.DateOfConversion.DaysInMonthOfConversionDate();
                    decimal daysRemainingInMonth = daysInMonth - subject.DateOfConversion.Day;

                    threshold = Math.Round(daysRemainingInMonth / daysInMonth, 2) * swithcOverConsumption;
                }
            }

            IEnergyConsumption billed = subject.Billed;
            IEnergyConsumption unbilled = subject.Unbilled;

            return unbilled.NetEnergy + billed.NetEnergy > threshold;
        }
    }
}
