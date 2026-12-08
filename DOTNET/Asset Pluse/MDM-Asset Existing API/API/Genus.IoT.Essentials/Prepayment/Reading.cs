using System;

namespace Genus.IoT.Essentials.Prepayment
{
    public class Reading
    {
        public Int64 RecordID { get; set; }
        public string MeterID { get; set; }
        public decimal KWh { get; set; }
        public decimal KVAh { get; set; }
        public decimal KWhE { get; set; }
        public decimal KVAhE { get; set; }
        public DateTime ReadingDate { get; set; }
        public decimal MDkW { get; set; }
        public DateTime MDkWDate { get; set; }
        public decimal MDkVA { get; set; }
        public DateTime MDkVADate { get; set; }

        public bool IsBilling { get; set; }

        public Reading CreateClone()
        {
            return new Reading()
            {
                KWh = this.KWh,
                KVAh = this.KVAh,
                KWhE = this.KWhE,
                KVAhE = this.KVAhE,
                ReadingDate = this.ReadingDate,
                MDkW = this.MDkW,
                MDkWDate = this.MDkWDate,
                MDkVA = this.MDkVA,
                MDkVADate = this.MDkVADate,

                IsBilling = this.IsBilling,
            };
        }
    }
}
