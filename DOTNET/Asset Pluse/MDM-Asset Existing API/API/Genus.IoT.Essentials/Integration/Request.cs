using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Integration
{
    public class Request<THeader, TParameters>
        where TParameters : class
        where THeader : RequestHeader
    {
        [JsonPropertyName("header")]
        public THeader Header { get; set; }
        [JsonPropertyName("details")]
        public RequestDetails<TParameters> Details { get; set; }
    }
}
