using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Integration;
using Microsoft.AspNetCore.Http;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Data;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IConsumerManagementRepository
    {
        DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false);
        string GetAddConsumer(string consumerNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        string GetAddConsumer(MeterInstallation installationDetails, int tenantID, int userID, bool isDebuggingEnabled = false);
        int UpdateConsumer(InitialMasterSync initialMasterDetails, int tenantID, int userID);
        Task<int> UpdateConsumerAsync(InitialMasterSync initialMasterDetails, int tenantID, int userID);
        int UpdateConsumerRJ(InitialMasterSync_RJ initialMasterDetails, int tenantID, int userID);
        void UpdateKnoConsumer(InitialMasterSync initialMasterDetails, string applicationId,int tenantID, int userID);
        Task UpdateKnoConsumerAsync(InitialMasterSync initialMasterDetails, string applicationId,int tenantID, int userID);
        string Add(Consumer consumerDetails, int tenantID, int userID);
        string ConsumerCallService(string accountID, string meternumber);
        Task UpdateConsumerAsync(Consumer consumer);
        ConsumerMobileInfoDto GetConsumerMobileInfo(string consumerNumber);
        ApiResponse UpdateConsumerMobileInfo(ConsumerMobileUpdateInfoDto request);
        BulkUpdateResponse BulkUpdateConsumerMobile(IFormFile file);
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);

        Task<bool> UpdateConsumerAsync(ConsumerParameter Consumer);
        Task<bool> UpsertAsync(ConsumerParameter Consumer);
        Task<bool> UpsertAsync(ConsumerknoParameter Consumer);


    }
}