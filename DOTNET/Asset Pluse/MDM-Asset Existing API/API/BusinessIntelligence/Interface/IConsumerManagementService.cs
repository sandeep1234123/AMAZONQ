using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Integration;
using Microsoft.AspNetCore.Http;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Data;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IConsumerManagementService : IBaseApplicationService
    {
        DataTable Search(RangeRequest request);
        string GetAddConsumer(string consumerNumber);
        string GetAddConsumer(MeterInstallation installationDetails);
        int UpdateConsumer(InitialMasterSync initialMasterDetails);
        Task<int> UpdateConsumerAsync(InitialMasterSync initialMasterDetails);
        int UpdateConsumerRJ(InitialMasterSync_RJ initialMasterDetails);
        string ConsumerCallService(string accountID, string meternumber);
        void ModifyKnoConsumer(InitialMasterSync initialMasterSync,string applicationId);
        Task ModifyKnoConsumerAsync(InitialMasterSync initialMasterSync,string applicationId);
        Task UpdateConsumerAsync(Consumer consumer);
        ConsumerMobileInfoDto GetConsumerMobileInfo(string consumerNumber);
        ApiResponse UpdateConsumerMobileInfo(ConsumerMobileUpdateInfoDto request);
        BulkUpdateResponse BulkUpdateConsumerMobile(IFormFile file);
        Task<bool> UpdateConsumerAsync(ConsumerParameter Consumer);

    }
}
