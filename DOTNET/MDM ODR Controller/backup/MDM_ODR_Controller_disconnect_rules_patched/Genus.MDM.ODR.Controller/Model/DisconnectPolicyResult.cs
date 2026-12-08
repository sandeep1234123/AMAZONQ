using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.Model;

public sealed class DisconnectPolicyResult
{
    public bool IsEligible { get; set; }

    public string RejectionReason { get; set; } = string.Empty;

    public List<DisconnectRule> AppliedRules { get; set; } = new();

    public static DisconnectPolicyResult Allowed(
        List<DisconnectRule> rules)
    {
        return new DisconnectPolicyResult
        {
            IsEligible = true,
            AppliedRules = rules
        };
    }

    public static DisconnectPolicyResult Rejected(
        string reason,
        List<DisconnectRule> rules)
    {
        return new DisconnectPolicyResult
        {
            IsEligible = false,
            RejectionReason = reason,
            AppliedRules = rules
        };
    }
}