using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.MyProvider
{
    public class MeterSwapIntegrationService: BaseApplicationService, IMeterSwapIntegrationService
    {
        private readonly IMeterSwapIntegrationRepository repository;
        private readonly SysConfiguration sysConfiguration;

        public MeterSwapIntegrationService(IMeterSwapIntegrationRepository repository,
                                      IOptions<SysConfiguration> sysConfiguration,
                                      ApplicationUser user,
                                      IConfiguration configuration)
            : base(user, configuration)
        {
            this.repository = repository;
            this.sysConfiguration = sysConfiguration.Value;
        }

        public async Task<MeterSwapResponseModel> SaveMeterSwapAsync(MeterSwapRequestModel request)
        {
            switch (request.operationType.ToUpper())
            {
                case "CONSUMERSWAPPING": return await repository.SaveMeterSwapAsync(request);
                case "METERCHANGE": return await repository.SaveMeterChangeAsync(request);
                case "SINGLECONSUMER": return await repository.SaveSingleConsumerAsync(request);
            }
            return null;
            //bool hasOfficeHierarchy = request.Changes.Any(c =>
            //    c.ChangeType.Equals(ChangeTypeConstants.OfficeHierarchy, StringComparison.OrdinalIgnoreCase));

            //bool hasNetworkHierarchy = request.Changes.Any(c =>
            //    c.ChangeType.Equals(ChangeTypeConstants.NetworkHierarchy, StringComparison.OrdinalIgnoreCase));

            //bool hasNetAndOffcHierarchy = hasOfficeHierarchy && hasNetworkHierarchy;

            //if (hasNetworkHierarchy && !hasOfficeHierarchy)
            //    throw new ArgumentException("If 'NetworkHierarchy' is included, 'OfficeHierarchy' must also be present.");
            //if (request.Changes.All(c =>
            //   c.ChangeType.Equals(ChangeTypeConstants.MeterInstallation, StringComparison.OrdinalIgnoreCase)))
            //{
            //    return await repository.SaveHierarchyAssociateMeterChangesAsyncV3(request);
            //}
            //else
            //{
            //    //Async repository call (single DB operation)
            //    return await repository.SaveHierarchyChangesAsyncV3(request, hasNetAndOffcHierarchy);
            //}
        }
    }
}
