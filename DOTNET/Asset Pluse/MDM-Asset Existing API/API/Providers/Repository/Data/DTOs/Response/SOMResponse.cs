using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json.Serialization;
namespace Providers.Repository.Data.DTOs.Response;

using System.Text.Json.Serialization;

public class SOMResponse
{
    [JsonPropertyName("message")]
    public string Message { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; }

    [JsonPropertyName("token")]
    public string Token { get; set; }

    [JsonPropertyName("generated_time")]
    public string Generated_Time { get; set; }

    [JsonPropertyName("expire_time")]
    public string Expire_Time { get; set; }
}