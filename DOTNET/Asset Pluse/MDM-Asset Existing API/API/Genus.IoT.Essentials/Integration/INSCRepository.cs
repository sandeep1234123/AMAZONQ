using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface INSCRepository
    {
        ILogger Logger { get; set; }
        void UpdateNSCApplication(string applicationId, string validationStatus, string remarks);
    }
}
