using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Interfaces;
using BusinessIntelligence.Interface;

namespace BusinessIntelligence.MyProvider
{
    public class LTCTInstallationService : BaseApplicationService, ILTCTInstallationService
    {
        private readonly IMeterInstallationRepository repository;

        public LTCTInstallationService(IMeterInstallationRepository installationRepository, ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
            this.repository = installationRepository;
        }
        #region GetListMethod

        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.GetLTCTInstallatedMeters(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        public DataSet GetDetails(string meterNumber)
        {
            return repository.Get(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable SearchLTCTInstallated(RangeRequest request)
        {
            return repository.SearchLTCTInstallated(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        #endregion
    }
}
