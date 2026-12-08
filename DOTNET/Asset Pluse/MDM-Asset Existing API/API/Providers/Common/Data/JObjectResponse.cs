using Newtonsoft.Json.Linq;
using System.Text.Json.Serialization;

namespace Providers.Common.Data
{
    public class JObjectResponse : ResponseBase
    {
        public JObject Data { get; set; }
    }

    public class ResponseJObject
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("meterNumber")]
        public string MeterNumber { get; set; }

        [JsonPropertyName("sqlState")]
        public string SqlState { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; }

        [JsonPropertyName("detail")]
        public string Detail { get; set; }

        [JsonPropertyName("hint")]
        public string Hint { get; set; }
    }
}