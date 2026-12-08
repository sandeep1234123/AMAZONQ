using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Interfaces;
using BusinessIntelligence.Interface;

namespace BusinessIntelligence
{
    public class DTInstallationService : BaseApplicationService, IDTInstallationService
    {
        private readonly IMeterInstallationRepository repository;

        public DTInstallationService(IMeterInstallationRepository installationRepository, ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
            this.repository = installationRepository;
        }

        #region GetListMethod
        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.GetDTInstallatedMeters(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataSet GetDetails(string meterNumber)
        {
            return repository.Get(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable SearchDTInstallated(RangeRequest request)
        {
            return repository.SearchDTInstallated(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        #endregion


    }
}
