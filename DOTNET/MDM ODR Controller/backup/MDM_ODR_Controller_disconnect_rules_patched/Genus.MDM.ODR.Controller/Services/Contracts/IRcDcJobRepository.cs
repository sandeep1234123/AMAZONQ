using Genus.MDM.ODR.Controller.Model;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.Services.Contracts;

public interface IRcDcJobRepository
{
    Task<List<PendingRCDCJobModel>> GetPendingDisconnectJobsAsync(
        int batchSize,
        CancellationToken cancellationToken);

    Task<List<PendingRCDCJobModel>> GetPendingReconnectJobsAsync(
        int batchSize,
        CancellationToken cancellationToken);

    /// <summary>Returns status=2 DISCONNECT jobs whose startdate is within the 3-day retry window.</summary>
    Task<List<PendingRCDCJobModel>> GetRetryableDisconnectJobsAsync(
        int batchSize,
        CancellationToken cancellationToken);

    Task IncrementAttemptCountAsync(
        IEnumerable<long> jobIds,
        CancellationToken cancellationToken);

    Task MarkPlannedAsync(
        IEnumerable<long> jobIds,
        string jobId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Sets jobstatus=2 and enddate=startdate+3days on RabbitMQ publish failure.
    /// Jobs remain retryable until enddate expires.
    /// </summary>
    Task MarkPublishFailedAsync(
        IEnumerable<long> jobIds,
        CancellationToken cancellationToken);

    /// <summary>
    /// Cancels (status=3, enddate=NOW()) any open DISCONNECT jobs for the given
    /// meter that are still within their 3-day retry window (status -1, 0, or 2).
    /// Called when a CONNECT/RECONNECT request arrives for the same meter.
    /// Returns the number of rows cancelled.
    /// </summary>
    Task<int> CancelDisconnectJobsForMeterAsync(
        string meterId,
        CancellationToken cancellationToken);
}
