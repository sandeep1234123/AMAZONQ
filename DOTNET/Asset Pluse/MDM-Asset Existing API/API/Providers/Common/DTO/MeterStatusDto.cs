using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json.Serialization;
namespace Providers.Common.DTO
{
    public class MeterStatusDto
    {
        [JsonPropertyName("meter_serial_no")]
        public string MeterSerialNo { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("transaction_timestamp")]
        public DateTime TransactionTimestamp { get; set; }
    }

    public class MeterStatusResponse
    {
        public int Total { get; set; }
        public int Failed { get; set; }
        public List<MeterStatusDetailResult> Results { get; set; }
        public int Success { get; set; }
    }

    public class MeterStatusDetailResult
    {
        public string Status { get; set; }
        public int Condition_Id { get; set; }
        public string Meter_Serial_No { get; set; }
    }
}
