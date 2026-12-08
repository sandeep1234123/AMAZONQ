using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Integration
{
    public class RequestDetails<TParameters>
        where TParameters : class
    {
        [JsonPropertyName("operation")]
        public string Operation { get; set; }
        [JsonPropertyName("parameters")]
        public TParameters Parameters { get; set; }
        [JsonPropertyName("schedule")]
        public RequestTimeSlot Schedule { get; set; }

        [JsonPropertyName("targetDevices")]
        public string[] TargetDevices { get; set; }
    }
}
