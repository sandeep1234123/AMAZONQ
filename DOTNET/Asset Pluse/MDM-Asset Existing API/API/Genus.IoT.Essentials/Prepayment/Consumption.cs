global using System;

namespace Genus.IoT.Essentials.Prepayment
{
    public class Consumption : IEnergyConsumption
    {
        public BillingParameter BillingParameter { get; set; }
        public decimal KWh { get; set; }
        public decimal KVAh { get; set; }
        public decimal KWhE { get; set; }
        public decimal KVAhE { get; set; }
        public DateTime ReadingDate { get; set; }
        public decimal MDkW { get; set; }
        public DateTime MDkWDate { get; set; }
        public decimal MDkVA { get; set; }
        public DateTime MDkVADate { get; set; }
        public int Span { get; set; }

        

        decimal IEnergyConsumption.ImportEnergy
        {
            get
            {
                decimal energy;

                if(BillingParameter == BillingParameter.kWh)
                {
                    energy = KWh;
                }
                else
                {
                    energy = KWh;
                }

                return energy;
            }
        }

        decimal IEnergyConsumption.ExportEnergy
        {
            get
            {
                decimal energy;

                if (BillingParameter == BillingParameter.kWh)
                {
                    energy = KWhE;
                }
                else
                {
                    energy = KVAhE;
                }

                return energy;
            }
        }

        decimal IEnergyConsumption.NetEnergy { get; set; }

        public Consumption CreateClone()
        {
            Consumption consumption = new Consumption()
            {
                BillingParameter = this.BillingParameter,
                KWh = this.KWh,
                KVAh = this.KVAh,
                KWhE = this.KWhE,
                KVAhE = this.KVAhE,
                ReadingDate = this.ReadingDate,
                MDkW = this.MDkW,
                MDkWDate = this.MDkWDate,
                MDkVA = this.MDkVA,
                MDkVADate = this.MDkVADate,
                Span = this.Span
            };

            (consumption as IEnergyConsumption).NetEnergy = (this as IEnergyConsumption).NetEnergy;

            return consumption;
        }
    }
}
