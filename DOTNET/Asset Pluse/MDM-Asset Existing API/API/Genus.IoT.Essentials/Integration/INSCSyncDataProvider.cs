using Microsoft.Extensions.Logging;
using System.Data;

namespace Genus.IoT.Essentials.Integration
{
    public interface INSCSyncDataProvider
    {
        ILogger Logger { get; set; }
        DataSet GetNSCApplicationsForAck(long startingIDButNotIncluded, int? batchSize = null);
    }
}
