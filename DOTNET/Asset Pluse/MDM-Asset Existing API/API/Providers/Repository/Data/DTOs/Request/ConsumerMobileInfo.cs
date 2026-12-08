using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class ConsumerMobileInfoDto
    {
        public string ConsumerNumber { get; set; }
        public string MobileNumber { get; set; }
        public string IsAppRegistered { get; set; }
        public bool JioConsumerStatus { get; set; }
    }

    public class ConsumerMobileUpdateInfoDto
    {
        public string ConsumerNumber { get; set; }
        public string NewMobileNumber { get; set; }
        public string Reason { get; set; }
    }

    public class ApiResponse
    {
        public bool IsSuccess { get; set; }
        public string ErrorCode { get; set; }
        public string Message { get; set; }

        public static ApiResponse Success(string message) =>
            new ApiResponse { IsSuccess = true, Message = message };

        public static ApiResponse Fail(string code, string message) =>
            new ApiResponse { IsSuccess = false, ErrorCode = code, Message = message };
    }

    public class BulkResultRow
    {
        public string ConsumerNumber { get; set; }
        public string Status { get; set; }
        public string FailureReason { get; set; }
        public string SuccessReason { get; set; }
    }

    public class BulkUpdateResponse
    {
        public int TotalRecords { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public int AlreadyExistCount { get; set; }
        public int NotInsertedCount { get; set; }
        public string ResultFilePath { get; set; }
        public List<BulkResultRow> resultRowList { get; set; }

    }

    public class ConsumerMobileUpdateAuditDto
    {
        public long AuditId { get; set; }
        public string ConsumerNumber { get; set; }
        public string OldMobile { get; set; }
        public string NewMobile { get; set; }
        public string Reason { get; set; }
        public DateTime UpdatedAt { get; set; }
    }


}
