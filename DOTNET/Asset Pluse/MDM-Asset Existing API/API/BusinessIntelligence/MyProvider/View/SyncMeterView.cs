using Genus.IoT.Essentials.Web.Views;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence.MyProvider.Data
{
    public class SyncMeterView : View
    {
        public Dictionary<string, SyncDetails> SyncDetails { get; set; }
    }

    public class SyncStatus
    {
        public decimal Synced { get; set; }
        public decimal NotSynced { get; set; }
        public decimal SyncedCount { get; set; }
        public decimal NotSyncedCount { get; set; }
        public decimal MeterCount { get; set; }
        public decimal InitialSyncPending { get; set; }
        public decimal InitialSyncReceived { get; set; }
    }

    public class SyncDetails
    {
        public SyncStatus SyncStatus { get; set; }
        public List<KeyValuePair<string, decimal>> SyncPendingDetails { get; set; }
        public Dictionary<string, decimal> SyncPendingRemarks { get; set; }
    }

}
