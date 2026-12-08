using Genus.IoT.Essentials.Web.Views;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence.MyProvider.Data
{
    public class SapRequestView : View
    {
        public int Id { get; set; }
        public string MessageId { get; set; }
        public string UtilityCode { get; set; }
        public string RequestType { get; set; }
        public string BPNumber { get; set; }
        public string RequestPayload { get; set; }
        public string ResponsePayload { get; set; }
        public bool? SyncRequired { get; set; }
        public int? SyncAttempts { get; set; }
        public DateTime? LastSyncDate { get; set; }
        public string Status { get; set; }
        public bool? SapSuccess { get; set; }
        public string SapErrorCode { get; set; }
        public string SapErrorMessage { get; set; }
        public bool? IsEdited { get; set; }
        public string CreatedBy { get; set; }     // FIXED
        public DateTime? CreatedOn { get; set; }
        public string ModifiedBy { get; set; }    // FIXED
        public DateTime? ModifiedOn { get; set; }
        public string MeterNumber { get; set; }
        public string PackageName { get; set; }
    }

}
