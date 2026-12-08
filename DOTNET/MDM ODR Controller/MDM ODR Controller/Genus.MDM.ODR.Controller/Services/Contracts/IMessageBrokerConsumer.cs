using System.Threading;
using System.Threading.Tasks;

namespace Genus.MDM.RCDC.Scheduler.Services.Contracts
{
    public interface IMessageBrokerConsumer
    {
        Task StartConsuming(CancellationToken cancellationToken);
    }
}
