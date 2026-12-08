using Providers.Common.Data;

namespace BusinessIntelligence.Interface
{
    public interface IAssetsSettingService
    {
        BooleanResponse SaveAssetsSetting(string assetDeatails);
    }
}