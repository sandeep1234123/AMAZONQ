using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Mapper
{
    public interface IMeterInstallationMapper
    {
        MeterInstallationPayload Map(MeterInstallation source);

        bool IsAllowedAMISPCode(string amispCode);
        //Task<ResponseNSC> SendMeterInstallationAsync(MeterInstallationPayload payload);
        void SendMeterInstallation(MeterInstallationPayload payload);
        Task<string> RetrySendMeterInstallationAsync(MeterInstallationPayload payload);

        //void RetrySendMeterInstallation(MeterInstallationPayload payload);
        //void AddCommunicationLog(string changeType, string appId, string requestPayload, string responsePayload, bool isSuccess);
        //public void RetryFailedRecords(string changeType, string targetUrl, string authType, string authValue);
        public void RetryFailedRecords(string changeType, string targetUrl, string authType, // "AppServiceKey", "Basic", "Bearer"
             string authValue, Func<string, HttpRequestMessage> requestBuilder = null, int? syncCount = 5);

        #region JBVNL
        TDestination Map<TDestination>(OnboardingRequest source);
        //Consumer MapToConsumer(OnboardingRequest source);
        //Meter MapToMeter(OnboardingRequest source);
        //MeterInstallation MapToMeterInstallation(OnboardingRequest source);
        #endregion JBVNL
    }

}
