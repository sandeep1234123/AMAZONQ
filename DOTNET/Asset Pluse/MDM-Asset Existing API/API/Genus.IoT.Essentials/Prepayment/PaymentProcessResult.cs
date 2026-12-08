using System;
using Genus.IoT.Essentials.Metering;

namespace Genus.IoT.Essentials.Prepayment
{
    public class PaymentProcessResult
    {
        public decimal BalanceBeforePayment { get; set; }
        public decimal ArrearBeforePayment { get; set; }
        public decimal LpscBeforePayment { get; set; }
        public decimal BalanceAfterPayment { get; set; }
        public decimal ArrearAfterPayment { get; set; }
        public decimal LpscAfterPayment { get; set; }

        public RelayStatus RelayStatusBefore { get; set; }
        public DateTime? RelayStatusSinceBefore { get; set; }
        public string RelayJobRequestIDBefore { get; set; }

        public RelayOperation RelayOperationRequest { get; set; } = RelayOperation.None;
    }
}
