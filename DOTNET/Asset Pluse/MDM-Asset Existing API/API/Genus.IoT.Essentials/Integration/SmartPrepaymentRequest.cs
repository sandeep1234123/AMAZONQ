using System;

namespace Genus.IoT.Essentials.Integration
{
    public class SmartPrepaymentRequest
    {
        public decimal? LastRechargeAmount { get; set; }
        public DateTime? LastRechargeDateTime { get; set; }
        public Decimal? TotalAmountAtLastRecharge { get; set; }
        public decimal? LatestBalanceAmount { get; set; }
        public DateTime? LatestBalanceDateTime { get; set; }
        public bool? Connect { get; set; }
        public bool? Disconnect { get; set; }
    }
}
