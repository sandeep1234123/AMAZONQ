namespace Genus.Message.Broker.Model
{
    public class PrepaidParameterRequest
    {
        public string MeterId { get; set; }
        public int CurrentBalance { get; set; } // In Paise
        public string CurrentBalanceDate { get; set; }
        public int? LastRechargeAmount { get; set; }
        public string? LastRechargeDate { get; set; }
        public int? BalanceAtLastRecharge { get; set; }
        public int? IsLowBalance { get; set; } // Optional
        public short? RelaySwitchAction { get; set; } // Optional
        public int? LoadLimitValue { get; set; } // Optional
        public string? jobid { get; set; }
        public string? clientid { get; set; }
        public int? priority { get; set; }
        public string? callbackurl { get; set; }
    }


    public class PrepaidParameterJobModel
    {
        public long id { get; set; } = 0;
        public string meterid { get; set; }
        public int currentbalance { get; set; } // In Paise
        public DateTime currentbalancedate { get; set; }
        public int? lastrechargeamount { get; set; }
        public DateTime? lastrechargedate { get; set; }
        public int? balanceatlastrecharge { get; set; }
        public int? islowbalance { get; set; } // Optional
        public short? relayswitchaction { get; set; } // Optional
        public int? loadlimitvalue { get; set; } // Optional
        public string jobid { get; set; }
        public string clientid { get; set; }
        public int? priority { get; set; }
        public string? callbackurl { get; set; }
        public string? bridgetype { get; set; }
        public string? createdby { get; set; }
        public long? jobscheduleid { get; set; }
        public int jobstatus { get; set; } = 0;
    }
}
