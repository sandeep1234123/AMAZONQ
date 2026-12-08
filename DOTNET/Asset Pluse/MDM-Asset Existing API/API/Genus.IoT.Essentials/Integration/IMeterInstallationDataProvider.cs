using System;
using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface IMeterInstallationDataProvider
    {
        ILogger Logger { get; set; }
        DataSet GetMeterInstallationData(long startingIDButNotIncluded, int? batchSize = null);
    }
}
