
using Microsoft.AspNetCore.Http;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface ICommonService
    {
        //string CultureData(string CultureName);

        //public StringResponse grid();

        //string  UserProfile();

        //public StringResponse searchmeter();



        Task Process(CommonParameterRequest  commonParameterRequest);
        Task<List<CommonParameterRequest>> ProcessGetAllAsync( string status);
        Task<List<IncrementalCommonParameters>> GetData(string AMISPCode);
        Task<List<UPPCLRequestknoUpdateParameters>> GetDataknoUpdate();
        Task WFMProcess(List<IncrementalCommonParameters> requests, string adapterSource);
        Task WFMknoUpdateProcess(List<UPPCLCommonParameterknoUpdate> requests, string adapterSource);
        Task<OnboardingTrendResponse> GetOnboardingTrendAsync();
        Task<string> GetOnboardingTrendDetailsAsync(string type, bool? ackFailed);
        Task<OnboardingTrendDetailsL1L2Response> GetOnboardingTrendDetailsAsyncl1l2(string type,string status);

        //public JObjectResponse MeterList();

    }
}
