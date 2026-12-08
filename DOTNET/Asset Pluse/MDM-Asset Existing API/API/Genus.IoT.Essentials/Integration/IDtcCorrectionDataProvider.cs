using System;
using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface IDtcCorrectionDataProvider
    {
        ILogger Logger { get; set; }
        DataSet GetDtcsCorrectionData(long startingIDButNotIncluded, int? batchSize = null);
    }
}
