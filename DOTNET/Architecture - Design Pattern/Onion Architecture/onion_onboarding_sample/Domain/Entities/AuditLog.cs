using System;
using System.Collections.Generic;

namespace Domain.Entities;

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = null!;
    public string TableName { get; set; } = null!;
    public string Action { get; set; } = null!;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // EF Core will map these to JSONB
    // Make nullable to match PostgreSQL nullable JSONB columns
    public Dictionary<string, object>? KeyValues { get; set; }
    public Dictionary<string, object>? NewValues { get; set; }
    public Dictionary<string, object>? OldValues { get; set; }
}
