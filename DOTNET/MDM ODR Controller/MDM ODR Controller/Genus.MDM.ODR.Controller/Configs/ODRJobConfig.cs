namespace Genus.MDM.RCDC.Scheduler.Configs;

// ============================================================
//// FILE: Configs/ODRJobConfig.cs
//  ConnectJobCronExpression    = "0 */1 * ? * *"
//                              ↓
//                         Every 1 minute

//DisconnectJobCronExpression = "0 */2 * ? * *"
//                              ↓
//                         Every 2 minutes
// ============================================================


public sealed class ODRJobConfig
{
    public bool IsConnectJobActive { get; set; }

    public string ConnectJobCronExpression { get; set; }
        = "0 */1 * ? * *";

    public bool IsDisconnectJobActive { get; set; }

    public string DisconnectJobCronExpression { get; set; }
        = "0 */2 * ? * *";

    public int BatchSize { get; set; } = 2000;

    public int RetryBatchSize { get; set; } = 500;

    public int MaxRetryAttempts { get; set; } = 5;
}

