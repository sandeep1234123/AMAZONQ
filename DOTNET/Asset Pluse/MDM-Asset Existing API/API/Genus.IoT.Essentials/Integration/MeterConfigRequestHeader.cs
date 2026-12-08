using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Integration
{
    public class MeterConfigRequestHeader : RequestHeader
    {
        [JsonPropertyName("meterConfigOperation")]
        [JsonConverter(typeof(ExternalOperationJsonConverter))]
        public ExternalOperation MeterConfigOperation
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
