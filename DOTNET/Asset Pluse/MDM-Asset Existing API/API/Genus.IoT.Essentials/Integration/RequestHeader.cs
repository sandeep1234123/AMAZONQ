using System;
using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Integration
{
    public class RequestHeader
    {
        [JsonPropertyName("messageId")]
        public string MessageID { get; set; }
        [JsonPropertyName("messageDateTime")]
        public DateTime RequestDateTime { get; set; }
        [JsonPropertyName("correlationId")]
        public string CorrelationID { get; set; }
        [JsonIgnore]
        public ExternalOperation Operation { get; set; }
    }
}
