using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Integration
{
    public class MeterState
    {
        [JsonPropertyName("meterID")]
        public string MeterID { get; set; }
        
        [JsonPropertyName("operation")]
        public string Operation { get; set; }
        
        [JsonPropertyName("operationResult")]
        public string OperationResult { get; set; }

        [JsonPropertyName("failureReason")]
        public string FailureReason { get; set; }

        [JsonPropertyName("elements")]
        public Dictionary<String, Object> Elements { get; set; }
    }

}
