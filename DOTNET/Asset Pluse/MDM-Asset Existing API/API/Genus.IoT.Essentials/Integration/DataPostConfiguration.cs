using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Integration
{
    public class DataPostConfiguration
    {
        [JsonPropertyName("url")]
        public string Url { get; set; }
        
        [JsonPropertyName("timeOutInSecs")]
        public int TimeOutInSecs { get; set; }

        [JsonPropertyName("retryCount")]
        public int RetryCount { get; set; }
        
        [JsonPropertyName("retryDelayInSecs")]
        public int RetryDelayInSecs { get; set; }

        [JsonPropertyName("userId")]
        public string UserID { get; set; }

        [JsonPropertyName("password")]
        public string Password { get; set; }
    }
}


