using Genus.MDM.ODR.Controller.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.Services.Contracts;

public interface IDisconnectRuleRepository
{
    Task<List<DisconnectRule>> GetActiveRulesAsync(
        CancellationToken cancellationToken);

    Task<int> GetTodayUsageAsync(
        CancellationToken cancellationToken);

    Task<int> GetTodayUserUsageAsync(
        string createdBy,
        CancellationToken cancellationToken);

    Task<int> GetTodayClientUsageAsync(
        string clientId,
        CancellationToken cancellationToken);
}