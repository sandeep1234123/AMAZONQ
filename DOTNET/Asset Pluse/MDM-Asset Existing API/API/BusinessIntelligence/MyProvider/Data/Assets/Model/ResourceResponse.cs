using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Transactions;
using Microsoft.AspNetCore.Mvc;

namespace BusinessIntelligence.MyProvider.Data.Assets.Model
{
    public class ResourceResponse
    {
        public string RequestId { get; set; }
        public string MeterNo { get; set; }
        public string ResponseCode { get; set; }
        public string ResponseMsg { get; set; }

        public ResourceResponse(string requestId, string meterNo, string responseCode, string responseMsg)
        {
            RequestId = requestId;
            MeterNo = meterNo;
            ResponseCode = responseCode;
            ResponseMsg = responseMsg;
        }

        public static JsonResult CreateResponse(string requestId, string meterNo, string responseCode, string responseMsg)
        {
            return new JsonResult(new ResourceResponse(requestId, meterNo, responseCode, responseMsg));
        }
        
    }

        public class AmispResponse
        {
        
            public string TransactionID { get; set; }  // Unique token value for each request
            public string ConsumerNo { get; set; }  // Unique token value for each request

            public string Status { get; set; }  // "Success" if all readings received, else "Fail"

            public string ErrorMessage { get; set; }  // Error message if status is "Fail"

            public AmispResponse()
            {
                ConsumerNo = string.Empty;
                Status = "Fail";
                ErrorMessage = string.Empty;
            }
        }

    // NEW BULK RESPONSE MODEL
    public class PN33BulkResponse
    {
        public int Success { get; set; }

        public int Error { get; set; }

        public List<PN33ErrorDetail> ErrorList { get; set; }

        public PN33BulkResponse()
        {
            Success = 0;
            Error = 0;
            ErrorList = new List<PN33ErrorDetail>();
        }
    }

    // NEW ERROR DETAIL MODEL
    public class PN33ErrorDetail
    {
        public string ConsumerNo { get; set; }

        public string ErrorDesc { get; set; }

        public PN33ErrorDetail()
        {
            ConsumerNo = string.Empty;
            ErrorDesc = string.Empty;
        }
    }
}

