using Microsoft.Extensions.Logging;
using System.Data;

namespace Genus.IoT.Essentials.Integration
{
    public interface IPaymentMisDataProvider
    {
        ILogger Logger { get; set; }
        DataSet GetPaymentMisData(long startingIDButNotIncluded, int? batchSize = null);
    }
}
