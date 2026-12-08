using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Genus.IoT.Essentials.DataStructures;

namespace Genus.IoT.Essentials.Integration
{
    public interface IDeviceOperationRequest
    {
        //[JsonPropertyName("operation")]
        string Operation { get; set; }
        // [JsonPropertyName("parameters")]
        Dictionary<String, Object> Parameters { get; set; }
        //[JsonPropertyName("schedule")]
        RequestSchedule Schedule { get; set; }
        // [JsonPropertyName("deviceSelection")]
        DeviceSelection DeviceSelection { get; set; }
    }

    public class MyJsonConverter : JsonConverter<IDeviceOperationRequest>
    {
        public override IDeviceOperationRequest Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            DeviceOperationRequest json = JsonSerializer.Deserialize<DeviceOperationRequest>(ref reader, options);
            IDeviceOperationRequest deviceOperationRequest = json as IDeviceOperationRequest;

            return deviceOperationRequest;
        }

        public override void Write(Utf8JsonWriter writer, IDeviceOperationRequest value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(JsonSerializer.Serialize(value));
        }
    }
}
