using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.Model;

public sealed class DisconnectRule
{
    public long Id { get; set; }

    public string RuleType { get; set; } = string.Empty;

    public string? PayloadText { get; set; }

    public bool IsActive { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? CreatedDate { get; set; }

    public DateTime? PayloadDate { get; set; }

    public decimal PayloadValue { get; set; }

    public int RulePriority { get; set; }
}