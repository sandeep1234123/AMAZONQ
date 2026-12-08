using System;
using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Processes
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RunStatus
    {
        None,
        Success,
        Failed,
        Expired,
        Disabled,
    }
}


//Scheduled
//Started
//Stopped