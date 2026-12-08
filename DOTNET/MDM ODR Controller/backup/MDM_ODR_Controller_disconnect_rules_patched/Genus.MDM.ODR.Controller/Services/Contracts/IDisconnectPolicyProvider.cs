using Genus.MDM.ODR.Controller.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.Services.Contracts;

public interface IDisconnectPolicyProvider
{
    /// <summary>Loads active rules then evaluates all non-hierarchy rules for the job.</summary>
    Task<DisconnectPolicyResult> EvaluateAsync(
        PendingRCDCJobModel job,
        CancellationToken cancellationToken);

    /// <summary>
    /// Evaluates all non-hierarchy rules using a pre-loaded rule list.
    /// Hierarchy is pre-filtered in bulk via GetHierarchyAllowedMetersAsync.
    /// </summary>
    Task<DisconnectPolicyResult> EvaluateAsync(
        PendingRCDCJobModel job,
        List<DisconnectRule> rules,
        CancellationToken cancellationToken);

    /// <summary>
    /// Bulk hierarchy check for all meters in the batch.
    /// Returns the set of meterIds that ARE ALLOWED (match the hierarchy payload).
    /// Meters NOT in the returned set are blocked by hierarchy.
    /// If no hierarchy rule has a payload configured, returns all meterIds (no restriction).
    /// </summary>
    Task<HashSet<string>> GetHierarchyAllowedMetersAsync(
        IEnumerable<string> meterIds,
        List<DisconnectRule> rules,
        CancellationToken cancellationToken);

    

    Task<List<DisconnectRule>> GetActiveRulesAsync(
        CancellationToken cancellationToken);
}

