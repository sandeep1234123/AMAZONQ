using System;
using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface IConsumerSyncDataProvider
    {
        ILogger Logger { get; set; }
        DataSet GetConsumerData(long startingIDButNotIncluded, int? batchSize = null);
    }
}
