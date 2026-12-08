using System;
using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface IMCORejectionDataProvider
    {
        ILogger Logger { get; set; }
        DataSet GetMCOErrorRoutingData(long startingIDButNotIncluded, int? batchSize = null);
    }
}
