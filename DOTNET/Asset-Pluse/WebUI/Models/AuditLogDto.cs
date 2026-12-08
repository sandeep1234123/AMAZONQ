using System.Text.Json.Serialization;

public class AuditLogDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; }
    public string TableName { get; set; } = string.Empty;
    public string Action { get; set; }
    public DateTime Timestamp { get; set; }

    [JsonConverter(typeof(ObjectDictionaryConverter))]
    public Dictionary<string, object>? KeyValues { get; set; }

    [JsonConverter(typeof(ObjectDictionaryConverter))]
    public Dictionary<string, object>? OldValues { get; set; }

    [JsonConverter(typeof(ObjectDictionaryConverter))]
    public Dictionary<string, object>? NewValues { get; set; }
}
