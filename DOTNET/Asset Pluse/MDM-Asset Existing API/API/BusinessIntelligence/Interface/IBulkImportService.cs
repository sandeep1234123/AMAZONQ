using BusinessIntelligence.MyProvider.Data.Assets;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Microsoft.AspNetCore.Http;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IBulkImportService : IBaseApplicationService
    {
        List<BulkUploadAsset> GetAssetTypes();
        MemoryStream GetAssetTypeByName(string assestType);
        AssetsRequest GetUploadFileForProcess();
        DataTable GetImportFileDetails(string fileName);
        string ImportAssetData(IFormFile file, string assetType);
        string SaveImportFile(IFormFile file, string assetType);
        string ImportAssetDataService();
        DataTable Search(RangeRequest request);
        string GetFileStoreBaseLocation(string importType);
        Task<object> InsertMeterBulkAsync(List<MeterData> meters,string clientIp);
        DataTable GetBulkImportLogList(RangeRequest rangeRequest, bool isCountRequired);
        DataTable GetBulkImportLogListForMeterByLogId(int logid);
    }
}
