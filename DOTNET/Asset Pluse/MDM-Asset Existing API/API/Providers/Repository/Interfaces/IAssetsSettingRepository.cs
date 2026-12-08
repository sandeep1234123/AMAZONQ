using Providers.Common.Data;
using Providers.Repository.Data;

namespace Providers.Repository.Interfaces
{
    public interface IAssetsSettingRepository
    {
        public bool SaveAssetsSetting(string assetDeatails);
    }
}