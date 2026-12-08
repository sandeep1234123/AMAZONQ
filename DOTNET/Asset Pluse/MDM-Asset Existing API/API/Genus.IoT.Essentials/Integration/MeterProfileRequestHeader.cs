using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Integration
{
    public class MeterProfileRequestHeader : RequestHeader
    {
        [JsonPropertyName("meterProfile")]
        [JsonConverter(typeof(ExternalOperationJsonConverter))]
        public ExternalOperation MeterProfile
        {
            get
            {
                return ExternalOperation.None;
            }
            set
            {
                base.Operation = value;
            }
        }
    }
}
