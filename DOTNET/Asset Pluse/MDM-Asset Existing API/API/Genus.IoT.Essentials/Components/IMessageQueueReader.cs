using System;
using System.Threading;

namespace Genus.IoT.Essentials.Components
{
    public interface IMessageQueueReader<TMessage>
    {
        void StartReadingMessages(string queueName, Action<TMessage> callback, CancellationToken cancellationToken);
    }
}
