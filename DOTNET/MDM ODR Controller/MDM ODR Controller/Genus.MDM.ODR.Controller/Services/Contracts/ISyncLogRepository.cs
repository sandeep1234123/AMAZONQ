using Genus.MDM.ODR.Controller.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.Services.Contracts;

public interface ISyncLogRepository
{
    Task<long> CreatePendingAsync(
        SyncLogOdr log,
        CancellationToken cancellationToken);

    Task<List<SyncLogOdr>> GetRetryableAsync(
        int batchSize,
        CancellationToken cancellationToken);

    Task MarkSentAsync(
        long[] ids, string jobId, CancellationToken cancellationToken);

    Task MarkFailedAsync(
        string jobId,
        string error,
        CancellationToken cancellationToken);

    Task MarkDeadAsync(
        string jobId,
        string error,
        CancellationToken cancellationToken);

    Task MarkRejectedAsync(long[] ids, string reason, CancellationToken cancellationToken);
}
