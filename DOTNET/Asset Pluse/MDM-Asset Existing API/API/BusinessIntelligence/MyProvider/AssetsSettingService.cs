using BusinessIntelligence.Interface;
using Providers.Common.Data;
using Providers.Repository.Interfaces;

namespace BusinessIntelligence.MyProvider
{
    internal class AssetsSettingService : IAssetsSettingService
    {
        public readonly IAssetsSettingRepository _assetsSettingRepository;
        public AssetsSettingService(IAssetsSettingRepository assetsSettingRepository)
        {
            _assetsSettingRepository = assetsSettingRepository;           
        }

        public BooleanResponse SaveAssetsSetting(string assetDeatails)
        {
            try
            {
                return new BooleanResponse { Data = _assetsSettingRepository.SaveAssetsSetting(assetDeatails) };
            }
            catch (System.Exception ex)
            {

                return new BooleanResponse { Status = ResponseStatus.Failed, Message = ResponseStatus.Failed.ToString(), ErrorDescription = ex.Message };
            }
        }
    }
}
