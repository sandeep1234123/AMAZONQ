using System;

namespace Genus.MDM.ODR.Controller.Model;

public sealed class PendingRCDCJobModel
{
    public long id { get; set; }

    public string? meterid { get; set; }

    public string? payload { get; set; }

    public string? bridgetype { get; set; }

    public int jobstatus { get; set; }

    public DateTime createddate { get; set; }

    public string? createdby { get; set; }

    public string? clientid { get; set; }

    public int attemptcount { get; set; }

    /// <summary>Populated from mdas.meter_rcdc_jobs.startdate.</summary>
    public DateTime? startdate { get; set; }

    /// <summary>
    /// Set to startdate+3days on RabbitMQ failure (status=2).
    /// Retry is eligible while enddate > NOW().
    /// Set to NOW() when cancelled by a RECONNECT (status=3).
    /// </summary>
    public DateTime? enddate { get; set; }

    public string officehierarchy { get; set; } = string.Empty;
    public string networkhierarchy { get; set; } = string.Empty;
}
