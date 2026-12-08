namespace AssetPulse.Domain.Health;

public class ApiHealthStatus
{
    public long Id { get; set; }
    public string ApiName { get; set; } = string.Empty;
    public string HealthStatus { get; set; } = string.Empty;
    public double ResponseTime { get; set; }
    public double CpuUsage { get; set; }
    public double MemoryUsage { get; set; }
    public string DatabaseStatus { get; set; } = string.Empty;
    public string RedisStatus { get; set; } = string.Empty;
    public string RabbitMqStatus { get; set; } = string.Empty;
    public string KafkaStatus { get; set; } = string.Empty;
    public DateTime LastChecked { get; set; } = DateTime.UtcNow;
}

public class UtilityStatus
{
    public long Id { get; set; }
    public string UtilityName { get; set; } = string.Empty;
    public string ApiName { get; set; } = string.Empty;
    public string HealthStatus { get; set; } = string.Empty;
    public double ResponseTime { get; set; }
    public double Availability { get; set; }
    public DateTime? LastSuccessfulCall { get; set; }
    public DateTime? LastFailedCall { get; set; }
}
