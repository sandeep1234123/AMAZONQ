using System;
using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Genus.IoT.Essentials.Services;
using System.Collections.Generic;
using Providers.Repository.Interfaces;
using Providers.Repository.Data.DTOs.Request;
using BusinessIntelligence.Interface;
using WS_NotificationService.Configuration;
using BusinessIntelligence.Configuration;
using WS_NotificationService;
using WS_NotificationService.Data;
using System.Text.Json;
using WS_NotificationService.Interfaces;

namespace BusinessIntelligence
{
    public class SyncMeterService : BaseApplicationService, ISyncMeterService
    {
        private readonly ISyncMeterRepository repository;

        public SyncMeterService(ISyncMeterRepository vendorRepository, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            repository = vendorRepository;
        }

        public DataSet GetSyncMeterDashboard( )
        {
            return repository.GetSyncMeterDashboard();
        }

        public DataTable DownloadConsumerSyncRemarksDetails()
        {
            return repository.DownloadConsumerSyncRemarksDetails();
        }

        public DataTable GetDTSyncRemarksDetails()
        {
            return repository.GetDTSyncRemarksDetails();
        }

        public DataTable GetFeederSyncRemarksDetails()
        {
            return repository.GetFeederSyncRemarksDetails();
        }
    }
}
