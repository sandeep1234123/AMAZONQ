using Microsoft.Extensions.Logging;
using System;

namespace Genus.IoT.Integration
{
    public interface IOnGoingSyncRepository
    {
        ILogger Logger { get; set; }
       
        void InitialOnGoingSync(string consumerID, DateTime lastSyncDateTime, ConsumerDetail consumerDetail);
    }
}
