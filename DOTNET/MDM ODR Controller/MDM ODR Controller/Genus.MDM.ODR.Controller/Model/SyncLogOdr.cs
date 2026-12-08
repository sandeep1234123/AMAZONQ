using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.Model;

public sealed class SyncLogOdr
{
    public long Id { get; set; }

    public string JobId { get; set; } = string.Empty;

    public string Operation { get; set; } = "DISCONNECT";

    public string Status { get; set; } = string.Empty;

    public int MeterCount { get; set; }

    public string MeterIds { get; set; } = "[]";

    public string MeterJobIds { get; set; } = "[]";

    public string RequestPayload { get; set; } = "{}";

    public string? RuleSnapshot { get; set; }

    public string? CreatedBy { get; set; }

    public string? ClientId { get; set; }

    public int AttemptCount { get; set; }

    public DateTime? LastAttemptDate { get; set; }

    public DateTime? NextRetryDate { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime UpdatedDate { get; set; }

    public DateTime? SentDate { get; set; }
}
