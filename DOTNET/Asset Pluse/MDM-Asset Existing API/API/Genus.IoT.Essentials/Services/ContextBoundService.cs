using Genus.IoT.Essentials.ConfigurationManagement;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;

namespace Genus.IoT.Essentials.Services
{
    public abstract class ContextBoundService : IContextBoundService
    {
        public ApplicationUser Context { get; }

        public TenantConfiguration TenantConfiguration
        {
            get
            {
                return this.Context.Configuration;
            }
        }
        protected IConfiguration Configuration { get; }

        public ContextBoundService(ApplicationUser user)
        {
            Context = user;
        }
    }
}
