using BusinessIntelligence.MyProvider.Data.Assets;
using Microsoft.AspNetCore.Http;
using Providers.Common.Data;
using System.IO;

namespace BusinessIntelligence.Interface
{
    public interface IAssetsService
    {
        //BooleanResponse ManageAssetData(IFormFile myFile, string assetName);
        AssetTypeResponse GetAssetTypes();
        MemoryStream GetAssetTypeByName(string assestType);
        AssetResponse ManageAssetData(AssetsRequest request);
    }
}