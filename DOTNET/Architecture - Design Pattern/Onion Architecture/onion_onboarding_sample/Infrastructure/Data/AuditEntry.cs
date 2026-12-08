using Domain.Entities;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System;
using System.Collections.Generic;

public class AuditEntry
{
    public AuditEntry(EntityEntry entry)
    {
        Entry = entry;
    }

    public EntityEntry Entry { get; }
    public string UserId { get; set; } = "system";
    public string TableName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;

    public Dictionary<string, object?> KeyValues { get; set; } = new();
    public Dictionary<string, object?> OldValues { get; set; } = new();
    public Dictionary<string, object?> NewValues { get; set; } = new();

    public AuditLog ToAuditLog()
    {
        return new AuditLog
        {
            UserId = UserId,
            TableName = TableName,
            Action = Action,
            Timestamp = DateTime.UtcNow,
            KeyValues = KeyValues.Count > 0 ? KeyValues : null,
            OldValues = OldValues.Count > 0 ? OldValues : null,
            NewValues = NewValues.Count > 0 ? NewValues : null
        };
    }
}
