using Npgsql;

public class DatabaseConfig
{
    public string MDMConnection                { get; set; }
    public string AssetConnection              { get; set; }
    public string SPMConnection                { get; set; }
    public string ConsumerManagementConnection { get; set; }
    public string MDMReadConnection            { get; set; }
    public string HESConnection                { get; set; }

    /// <summary>
    /// Returns MDMConnection with pooling enabled and a 60-second connection
    /// open timeout, overriding Pooling=false in the JSON config.
    /// Fixes NpgsqlException "The operation has timed out" caused by
    /// Pooling=false creating a fresh TCP connection on every query.
    /// CommandTimeout stays 0 (unlimited) for long-running queries.
    /// </summary>
    public string BuildMDMConnection(
        int connectionTimeoutSeconds = 60,
        int minPoolSize = 1,
        int maxPoolSize = 20)
    {
        var b = new NpgsqlConnectionStringBuilder(MDMConnection)
        {
            Pooling                = true,
            MinPoolSize            = minPoolSize,
            MaxPoolSize            = maxPoolSize,
            ConnectionIdleLifetime = 300,   // recycle idle connections after 5 min
            Timeout                = connectionTimeoutSeconds,
            CommandTimeout         = 0      // keep unlimited command timeout
        };
        return b.ConnectionString;
    }
}
