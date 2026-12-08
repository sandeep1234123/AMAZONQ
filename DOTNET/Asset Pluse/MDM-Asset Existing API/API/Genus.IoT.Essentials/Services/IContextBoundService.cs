using Genus.IoT.Essentials.ConfigurationManagement;
using Genus.IoT.Essentials.IdentityManagement;

namespace Genus.IoT.Essentials.Services
{
    public interface IContextBoundService
    {
        ApplicationUser Context { get;}
        TenantConfiguration TenantConfiguration { get;  }
    }
}
