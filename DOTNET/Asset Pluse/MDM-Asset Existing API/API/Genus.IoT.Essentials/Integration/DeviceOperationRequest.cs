using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Genus.IoT.Essentials.DataStructures;

namespace Genus.IoT.Essentials.Integration
{
    public class DeviceOperationRequest : IDeviceOperationRequest
    {
        [JsonIgnore]
        public string Supply { get; set; } = "Mains";
        [JsonPropertyName("operation")]
        public string Operation { get; set; }
        public Dictionary<String, Object> Parameters { get; set; }
        public DeviceSelection DeviceSelection { get; set; }
        public RequestSchedule Schedule { get; set; }

        public DeviceOperationRequest()
        {
        }

        public DeviceOperationRequest(string deviceID)
        {
            Parameters = new Dictionary<string, object>();
            DeviceSelection = new DeviceSelection();
            DeviceSelection.DeviceIDs = new string[] { deviceID };
        }
    }
}
