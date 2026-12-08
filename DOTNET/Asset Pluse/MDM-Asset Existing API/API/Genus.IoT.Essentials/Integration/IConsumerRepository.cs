using Microsoft.Extensions.Logging;
using System;

namespace Genus.IoT.Integration
{
    public interface IConsumerRepository
    {
        ILogger Logger { get; set; }
        void InitialConsumerSync(string consumerID, DateTime lastSyncDateTime, ConsumerDetail consumerDetail);
    }
}
