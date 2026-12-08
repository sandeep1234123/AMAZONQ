using Microsoft.Extensions.Configuration;

namespace Genus.IoT.Essentials.Notifications
{
    public class BaseMessageHandlerConfiguration
    {
        public int TakeTimeoutInMilliSeconds { get; set; } = 10000;
        public int WorkingThreadCount { get; set; } = 2;
        public int MessageQueueCapacity { get; set; } = 200;
        public IConfiguration SharedSettings { get; }

        public BaseMessageHandlerConfiguration(IConfiguration sharedSettings)
        {
            SharedSettings = sharedSettings;
        }
    }
}
