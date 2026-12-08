using System;
using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface IOnGoingSyncDataProvider
    {
        ILogger Logger { get; set; }
        DataSet GetOnGoingSyncData(long startingIDButNotIncluded, int? batchSize = null);
    }
}
