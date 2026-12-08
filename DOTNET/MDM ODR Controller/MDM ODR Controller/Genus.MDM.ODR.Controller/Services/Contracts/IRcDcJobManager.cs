using Genus.MDM.ODR.Controller.Model;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Genus.MDM.RCDC.Scheduler.Services.Contracts;

public interface IRcDcJobManager
{
    Task<int> PublishDisconnectionJobs(
        CancellationToken cancellationToken);

    Task<int> PublishReconnectJobs(
        CancellationToken cancellationToken);

    Task<int> RetryFailedPublishes(
        CancellationToken cancellationToken);

    //Task<string> UpdateRCDCJobs(
    //    List<PendingRCDCJobModel> eligibleJobs,
    //    string jobId,
    //    string jobType,
    //    CancellationToken cancellationToken);
}