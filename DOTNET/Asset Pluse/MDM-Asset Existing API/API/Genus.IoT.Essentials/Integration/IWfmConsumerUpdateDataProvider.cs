using Microsoft.Extensions.Logging;
using System.Data;

namespace Genus.IoT.Essentials.Integration
{
    public interface IWfmConsumerUpdateDataProvider
    {
        ILogger Logger { get; set; }
        DataSet GetConsumerToSendWfm(long startingIDButNotIncluded, int? batchSize = null);
    }
}
