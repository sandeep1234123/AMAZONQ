using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Integration
{
    public class MeterStateRequestHeader : RequestHeader
    {
        [JsonPropertyName("meterStateOperation")]
        [JsonConverter(typeof(ExternalOperationJsonConverter))]
        public ExternalOperation MeterStateOperation
        {
            get
            {
                return base.Operation;
            }
            set
            {
                base.Operation = value;
            }
        }
    }
}
