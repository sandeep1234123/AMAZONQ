using BusinessIntelligence.Configuration;
using BusinessIntelligence.Helpers;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data.Assets;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR.Protocol;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
//using Newtonsoft.Json;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Enum;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace BusinessIntelligence.MyProvider
{
    public class BulkImportService : BaseApplicationService, IBulkImportService
    {
        private readonly IBulkImportFactory bulkImportFactory;
        private IBulkDataProcessor bulkDataProcessor;
        private readonly IBulkImportRepository repository;
        private readonly AssetTemplatesInfo assetTemplatesInfo;
        private readonly SysConfiguration sysConfiguration;
        private readonly IExcelHelper spreadsheet;
        private IConfiguration configuration { get; }
        DateTime startDate = DateTime.Now;

        public BulkImportService(IBulkImportFactory bulkImportFactory, IBulkDataProcessor bulkDataProcessor, IBulkImportRepository repository, AssetTemplatesInfo assetTemplatesInfo, IOptions<SysConfiguration> sysConfiguration, IExcelHelper spreadsheet, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            this.spreadsheet = spreadsheet;
            this.repository = repository;
            this.assetTemplatesInfo = assetTemplatesInfo;
            this.configuration = configuration;
            this.bulkImportFactory = bulkImportFactory;
            this.bulkDataProcessor = bulkDataProcessor;
            this.sysConfiguration = sysConfiguration.Value;
        }

        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable GetBulkImportLogList(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.GetBulkImportLogList(rangeRequest, isCountRequired);
        }

        public DataTable GetBulkImportLogListForMeterByLogId(int logid)
        {
            return repository.GetBulkImportLogListForMeterByLogId(logid);
        }

        public List<BulkUploadAsset> GetAssetTypes()
        {
            List<BulkUploadAsset> response = new List<BulkUploadAsset>();
            return assetTemplatesInfo.GetAssetsInfo()?.Select(x => new BulkUploadAsset { AssetType = x.Name, DisplayName = x.DisplayName, Description = x.Description }).ToList();
        }

        public DataTable GetImportFileDetails(string fileName)
        {
            DataTable fileDetails = repository.GetImportFile(null, fileName);

            if (fileDetails.Rows.Count > 0)
            {
                string absoluteFilePath = fileDetails.Rows[0].ReadString("FilePath");
                string storedFileName = fileDetails.Rows[0].ReadString("FileName");

                if (!string.IsNullOrWhiteSpace(absoluteFilePath))
                {
                    string filePath = Path.Combine(absoluteFilePath, storedFileName);

                    if (fileDetails.Columns.Contains("FilePath"))
                    {
                        fileDetails.Columns["FilePath"].ReadOnly = false;
                    }

                    if (File.Exists(filePath))
                    {
                        fileDetails.Rows[0]["FilePath"] = filePath;
                    }
                    else
                    {
                        throw new FileNotFoundException($"File Name: '{fileName}' not found at expected location ('{filePath}')");
                    }
                }
            }

            return fileDetails;
        }

        public MemoryStream GetAssetTypeByName(string assestType)
        {
            MemoryStream stream = new MemoryStream();
            var template = assetTemplatesInfo.GetAssetsInfo(assestType);

            var templateparameters = template.Parameters.ToList().Select(x => x.Key).ToList();

            stream = spreadsheet.CreateExcelFile(templateparameters);

            return stream;

        }


        #region Add

        protected override bool ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            startDate = DateTime.Now;
            List<string> errors = new List<string>();

            AssetsRequest request = parameters["Entity"] as AssetsRequest;

            errors.AddRange(ValidateFileDetails(request));

            if (errors.Count > 0)
            {
                repository.UpdateBulkdata(request.FileName, request.FilePath, request.AssetType, ResponseStatus.Failed.ToString(), JsonSerializer.Serialize(errors), startDate, DateTime.Now, request.CreatedDate, Context.TenantID, Context.UserID);
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }
            else
            {
                request.bulkUploadId = repository.UpdateBulkdata(request.FileName, request.FilePath, request.AssetType, ResponseStatus.InProcess.ToString(), $"File in process - {DateTime.Now}", startDate, null, request.CreatedDate, Context.TenantID, Context.UserID);
            }

            return isValidRequest;
        }

        protected override string AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            AssetsRequest request = parameters["Entity"] as AssetsRequest;

            bulkDataProcessor.ImportFileData(request);

            return request.AssetType;
        }

        private List<string> ValidateFileDetails(AssetsRequest request)
        {
            bulkDataProcessor = bulkImportFactory.GetParserInstance(request.AssetType);
            bulkDataProcessor.startDate = startDate;
            return bulkDataProcessor.ValidateFileDetails(request);
        }

        public string SaveImportFile(IFormFile file, string assetType)
        {
            string result = null;
            string ext = Path.GetExtension(file.FileName);
            List<string> errors = new List<string>();

            if (ext.ToLower() != ".xlsx" && ext.ToLower() != ".xls")
            {
                errors.Add("Required only excel file, Please follow sample file format");
            }

            if (string.IsNullOrWhiteSpace(assetType))
            {
                errors.Add("'AssetType' is required");
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray());
            }

            string filePath = GetFileStoreBaseLocation("UploadImportFile");
            string fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{new Random().Next(100, 1000)}{ext}";
            EnsureDirectory(filePath);

            using (var stream = new FileStream(Path.Combine(filePath, fileName), FileMode.Create))
            {
                file.CopyTo(stream);
            }

            AssetsRequest request = new AssetsRequest { AssetType = assetType, FilePath = filePath, FileName = fileName };
            errors.AddRange(ValidateFileDetails(request));

            if (errors.Count > 0)
            {
                repository.InsertBulkLogs(fileName, filePath, request.AssetType, ResponseStatus.Failed.ToString(), JsonSerializer.Serialize(errors), null, null, Context.TenantID, Context.UserID);
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), null);
            }
            else
            {
                repository.InsertBulkLogs(fileName, filePath, request.AssetType, ResponseStatus.Upload.ToString(), "FILE IN A QUEUE", null, null, Context.TenantID, Context.UserID);
            }

            return result;
        }


        public async Task<object> InsertMeterBulkAsync(List<MeterData> meters, string clientIp)
        {
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(meters);
            var result =await repository.InsertbulkMeter("SELECT * FROM public.fn_bulkmeterinsert(@meters_data,@clientIp)", json,clientIp);
            return result;

            }
        public AssetsRequest GetUploadFileForProcess()
        {
            AssetsRequest assetsRequest = null;

            DataTable dt = repository.GetImportFile(ResponseStatus.InProcess.ToString());

            if (dt.Rows.Count == 0)
            {
                DataTable dataTable = repository.GetImportFile(ResponseStatus.Upload.ToString());
                DataRow dataRow = dataTable.Rows.Count > 0 ? dataTable.Rows[0] : null;

                if (dataRow != null)
                {
                    assetsRequest = new AssetsRequest
                    {
                        FileName = dataRow.ReadString("FileName"),
                        FilePath = dataRow.ReadString("FilePath"),
                        AssetType = dataRow.ReadString("ActionName"),
                        CreatedDate = dataRow.ReadDateTime("CreatedDate")
                    };
                }
            }
            else
            {
                foreach (DataRow dr in dt.Rows)
                {
                    DateTime? importStartDate = dr.ReadNullableDateTime("ImportStartDate");
                    if (importStartDate.HasValue && importStartDate.Value.AddMinutes(sysConfiguration.BlkImprtPrcssOverTimeLmtMin) > DateTime.Now)
                    {
                        repository.UpdateImportFileStatus(dr.ReadString("FileName"), dr.ReadString("FilePath"), dr.ReadString("ActionName"), ResponseStatus.Failed.ToString(), $"Manually Update Status, Date & Time - {DateTime.Now}", dr.ReadNullableDateTime("CreatedDate"));
                    }
                }
            }

            return assetsRequest;
        }

        #endregion Add

        public string ImportAssetDataService()
        {
            string result = null;
            AssetsRequest assetsRequest = GetUploadFileForProcess();
            if (assetsRequest != null)
            {
                Dictionary<string, object> dictionary = new Dictionary<string, object>();
                dictionary.Add("Entity", assetsRequest);

                if (ValidateAddNewResourceRequest("", dictionary))
                {
                    result = AddNewRequest(new RequestContext(), null, dictionary);
                }
            }

            return result;
        }

        public string ImportAssetData(IFormFile file, string assetType)
        {
            string result = null;
            string ext = Path.GetExtension(file.FileName);

            if (ext.ToLower() == ".xlsx" || ext.ToLower() == ".xls")
            {
                EnsureDirectory(GetFileStoreBaseLocation("UploadImportFile"));

                using (var stream = new FileStream(Path.Combine(GetFileStoreBaseLocation("UploadImportFile"), file.FileName), FileMode.Create))
                {
                    file.CopyTo(stream);
                }

                AssetsRequest request = new AssetsRequest { AssetType = assetType };
                request.FilePath = Path.Combine(GetFileStoreBaseLocation("UploadImportFile"), file.FileName);
                Dictionary<string, object> dictionary = new Dictionary<string, object>();
                dictionary.Add("Entity", request);

                if (ValidateAddNewResourceRequest("", dictionary))
                {
                    result = AddNewRequest(new RequestContext(), null, dictionary);
                }
            }

            return result;
        }

        public DataTable Search(RangeRequest request)
        {
            return repository.Search(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        private DataTable CreateDataTableTemplate(AssetTemplateInfo assets)
        {
            DataTable xlsRecords = new DataTable();
            foreach (var dt in assets.Parameters)
            {
                xlsRecords.Columns.Add(dt.Value);
            }

            xlsRecords.Columns.Add("bulkuploadid");
            return xlsRecords;
        }

        private void EnsureDirectory(string directoryPath)
        {
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }
        }

        public string GetFileStoreBaseLocation(string importType)
        {
            string fileStoreBaseLocation = configuration.GetFolder("DefaultImport");

            switch (importType.ToLower())
            {
                case "templatesamplefile":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("ImportTemplateSampleFile");
                        break;
                    }
                case "uploadimportfile":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("UploadImportFile");
                        break;
                    }
                case "midatasharepath":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("MIDataSharePath");
                        break;
                    }
                case "midatasharepathsm":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("MIDataSharePathSM");
                        break;
                    }
            }

            return fileStoreBaseLocation;
        }


    }
}
