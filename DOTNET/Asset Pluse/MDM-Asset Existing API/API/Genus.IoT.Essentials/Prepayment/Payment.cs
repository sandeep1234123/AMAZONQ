using System;

namespace Genus.IoT.Essentials.Prepayment
{
    public class Payment
    {
        public string InternalID { get; set; }
        public string ConsumerNumber { get; set; }
        public string MeterNumber { get; set; }

        public DateTime ReceiveDateTime { get; set; }
        public DateTime PaymentDateTime { get; set; }
        public Decimal PaymentAmount { get; set; }

        public string PaymentType { get; set; } // 'recharge','rechargeCancel'
        public string PaymentRemark { get; set; } // Transaction head
        public string ReceiptNo { get; set; }
        public string TransactionID { get; set; }
        public string PaymentSource { get; set; }
        public string PaymentMode { get; set; }
        public string RechargeOrArrear { get; set; }
        public string OriginalRequest { get; set; }
    }
}
