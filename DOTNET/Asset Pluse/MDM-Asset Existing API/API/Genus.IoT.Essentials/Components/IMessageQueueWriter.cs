using System.Threading;

namespace Genus.IoT.Essentials.Components
{
    public interface IMessageQueueWriter<TMessage>
    {
        bool WriteMessage(string queueName, TMessage message, int timeAllowedToWriteInMilliSecs, 
            CancellationToken cancelSignal);
    }
}
