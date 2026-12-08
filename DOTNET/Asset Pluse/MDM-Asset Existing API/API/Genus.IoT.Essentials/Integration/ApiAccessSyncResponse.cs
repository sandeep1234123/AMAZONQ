using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Integration
{
    public class ApiAccessSyncResponse<TDetails>
        where TDetails : class
    {
        [JsonPropertyName("status")]
        [JsonPropertyOrder(1)]
        public int StatusCode { get; set; }
        [JsonPropertyName("title")]
        [JsonPropertyOrder(2)]
        public string Title { get; set; }
        [JsonPropertyName("instance")]
        [JsonPropertyOrder(3)]
        public string Instance { get; set; }
        [JsonPropertyName("details")]
        [JsonPropertyOrder(4)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TDetails Details { get; set; }
        [JsonPropertyName("errors")]
        [JsonPropertyOrder(4)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string> Errors { get; set; }
        public ApiAccessSyncResponse(string instanceID,
            string title = "Accepted", int status = 200)
        {
            Instance = instanceID;
            Title = title;
            StatusCode = status;
        }
    }
    public class ApiAccessSyncResponse : ApiAccessSyncResponse<string>
    {
        public ApiAccessSyncResponse(string instanceID,
            string title = "Accepted", int status = 200) : base(instanceID, title, status)
        {
        }
    }
}