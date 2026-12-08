using System;

namespace Providers.Repository.Data.DTOs.Request
{
    public class SapRequest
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

        public int? CreatedBy { get; set; }

        public DateTime? CreatedOn { get; set; }

        public int? ModifiedBy { get; set; }

        public DateTime? ModifiedOn { get; set; }

        public string MeterNumber { get; set; }   // mtrno

        public string PackageName { get; set; }   // pkgname
    }
}