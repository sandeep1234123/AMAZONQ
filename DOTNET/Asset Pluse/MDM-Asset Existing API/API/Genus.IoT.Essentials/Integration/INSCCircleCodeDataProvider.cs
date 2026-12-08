using Microsoft.Extensions.Logging;
using System.Data;

namespace Genus.IoT.Essentials.Integration
{
    public interface INSCCircleCodeDataProvider
    {
        ILogger Logger { get; set; }
        DataSet GetMeterInstallationData(long startingIDButNotIncluded, int? batchSize = null);
    }
}
