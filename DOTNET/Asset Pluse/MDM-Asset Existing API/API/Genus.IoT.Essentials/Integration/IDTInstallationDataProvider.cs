using Microsoft.Extensions.Logging;
using System.Data;

namespace Genus.IoT.Essentials.Integration
{
    public interface IDTInstallationDataProvider
    {
        ILogger Logger { get; set; }
        DataSet GetDTInstallationData(long startingIDButNotIncluded, int? batchSize = null);
    }
}
