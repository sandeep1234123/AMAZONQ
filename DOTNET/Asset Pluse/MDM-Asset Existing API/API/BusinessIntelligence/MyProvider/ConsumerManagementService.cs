using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Integration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Threading.Tasks;
using WS_NotificationService;
using WS_NotificationService.Configuration;
using WS_NotificationService.Data;
using WS_NotificationService.Interfaces;

namespace BusinessIntelligence
{
    public class ConsumerManagementService : BaseApplicationService, IConsumerManagementService
    {
        private readonly IConsumerManagementRepository repository;

        public ConsumerManagementService(IConsumerManagementRepository consumerManagementRepository, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            repository = consumerManagementRepository;
        }

        #region Get

        public DataTable Search(RangeRequest request)
        {
            return repository.Search(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        #endregion

        #region Add

        public string GetAddConsumer(string consumerNumber)
        {
            return repository.GetAddConsumer(consumerNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public string GetAddConsumer(MeterInstallation installationDetails)
        {
            return repository.GetAddConsumer(installationDetails, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        public ConsumerMobileInfoDto GetConsumerMobileInfo(string consumerNumber)
        {
            return repository.GetConsumerMobileInfo(consumerNumber);
        }
        public ApiResponse UpdateConsumerMobileInfo(ConsumerMobileUpdateInfoDto request)
        {
            return repository.UpdateConsumerMobileInfo(request);
        }
        public BulkUpdateResponse BulkUpdateConsumerMobile(IFormFile file)
        {
            return repository.BulkUpdateConsumerMobile(file);
        }
        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        
        public int UpdateConsumer(InitialMasterSync consumerNumber)
        {
            return repository.UpdateConsumer(consumerNumber, Context.TenantID, Context.UserID);
        }
        public async Task<int> UpdateConsumerAsync(InitialMasterSync consumerNumber)
        {
            return await repository.UpdateConsumerAsync(consumerNumber, Context.TenantID, Context.UserID);
        }
        public int UpdateConsumerRJ(InitialMasterSync_RJ consumerNumber)
        {
            return repository.UpdateConsumerRJ(consumerNumber, Context.TenantID, Context.UserID);
        }
        public string ConsumerCallService(string accountID, string meternumber)
        {
            return repository.ConsumerCallService(accountID, meternumber);
        }
        
        public void ModifyKnoConsumer(InitialMasterSync initialMasterSync, string applicationId)
        {
            repository.UpdateKnoConsumer(initialMasterSync, applicationId, Context.TenantID, Context.UserID);
        }

        public async Task ModifyKnoConsumerAsync(InitialMasterSync initialMasterSync, string applicationId)
        {
           await repository.UpdateKnoConsumerAsync(initialMasterSync, applicationId, Context.TenantID, Context.UserID);
        }
        public Task UpdateConsumerAsync(Consumer consumer)
        {
            // Only pass the Consumer object as per the repository interface
            return repository.UpdateConsumerAsync(consumer);
        }

        public async Task<bool> UpdateConsumerAsync(ConsumerParameter Consumer)
        {
            // Basic validation
            if (string.IsNullOrWhiteSpace(Consumer.Kno))
                throw new ArgumentException("KNO is required");

            return await repository.UpdateConsumerAsync(Consumer);
        }
        #endregion Add
    }
}
