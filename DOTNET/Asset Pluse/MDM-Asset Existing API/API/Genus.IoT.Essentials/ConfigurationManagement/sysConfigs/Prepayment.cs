namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class Prepayment : Feature
    {
        internal Prepayment(Feature feature) : base(feature) { }
        public bool SupportDual
       {
            get
            {
               return  GetAttribute<bool>("SupportDual", false);
            }
            set
            {
                SetAttribute("SupportDual", value);
            }
       }

        public bool PredictDisconnectDate
        {
            get
            {
                return GetAttribute<bool>("PredictDisconnectDate", false);
            }
            set
            {
                SetAttribute("PredictDisconnectDate", value);
            }
        }

        public bool IsLedgerProcessingEnabled
        {
            get
            {
                return GetAttribute<bool>("IsLedgerProcessingEnabled", false);
            }
            set
            {
                SetAttribute("IsLedgerProcessingEnabled", value);
            }
        }

        public uint LedgerProcessingBatchSize
        {
            get
            {
                return GetAttribute<uint>("LedgerProcessingBatchSize", 100);
            }
            set
            {
                SetAttribute("LedgerProcessingBatchSize", value);
            }
        }

        public uint LedgerProcessingBatchGapInSeconds
        {
            get
            {
                return GetAttribute<uint>("LedgerProcessingBatchGapInSeconds", 10);
            }
            set
            {
                SetAttribute("LedgerProcessingBatchGapInSeconds", value);
            }
        }

        public uint LedgerProcessingLockDurationInSeconds
        {
            get
            {
                return GetAttribute<uint>("LedgerProcessingLockDurationInSeconds", 10);
            }
            set
            {
                SetAttribute("LedgerProcessingLockDurationInSeconds", value);
            }
        }

        public bool SetSlabRate
        {
            get
            {
                return GetAttribute<bool>("SetSlabRate", false);
            }
            set
            {
                SetAttribute("SetSlabRate", value);
            }
        }

        public bool SetTotalBalanceAtRecharge
        {
            get
            {
                return GetAttribute<bool>("SetTotalBalanceAtRecharge", false);
            }
            set
            {
                SetAttribute("SetTotalBalanceAtRecharge", value);
            }
        }

        public bool SetLowBalanceAlert
        {
            get
            {
                return GetAttribute<bool>("SetLowBalanceAlert", false);
            }
            set
            {
                SetAttribute("SetLowBalanceAlert", value);
            }
        }
    }
}

//{
//    "Name": "Prepayment",
//  "IsEnabled": false,
//  "Attributes": {
//        "SupportDual": true,
//    "PredictDisconnectDate": true,
//    "IsLedgerProcessingEnabled": true,
//    "LedgerProcessingBatchSize": 50,
//    "LedgerProcessingBatchGapInSeconds": 120,
//    "LedgerProcessingLockDurationInSeconds": 130,
//    "SetSlabRate": true,
//    "SetTotalBalanceAtRecharge": true,
//    "SetLowBalanceAlert": true
//  }
//}
