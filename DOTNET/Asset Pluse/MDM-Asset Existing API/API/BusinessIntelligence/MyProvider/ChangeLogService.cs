using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BusinessIntelligence.MyProvider
{
    public class ChangeLogService : BaseApplicationService, IChangeLogService
    {

  
        private readonly IChangeLogRepository repository;

        public ChangeLogService(IChangeLogRepository installationRepository, ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
            this.repository = installationRepository;
        }
        public async Task<List<ChangeLog>> GetAllChangeLogsAsync(ChangeLogRequest request)
        {
            var logs = await repository.GetAllAsync(request);

            // Optionally, parse FullPayload here for readable values for Angular
            foreach (var log in logs)
            {
                if (!string.IsNullOrEmpty(log.FullPayload))
                {
                    // Example: just to show status clearly, you can extend parsing logic
                    if (log.ChangeType.Contains("MeterInstallation"))
                        log.ChangeType = "Meter Installation";
                    else if (log.ChangeType.Contains("OfficeHierarchy"))
                        log.ChangeType = "Office Hierarchy";
                    else if (log.ChangeType.Contains("NetworkHierarchy"))
                        log.ChangeType = "Network Hierarchy";
                }
            }

            return logs;
        }
    }
}

