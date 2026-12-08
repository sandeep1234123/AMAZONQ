using BusinessIntelligence.Interface;
using ClosedXML.Excel;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using Microsoft.Extensions.Configuration;
using OfficeOpenXml;
using Providers.Repository;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using WS_NotificationService.Data;
using WS_NotificationService.Interfaces;

namespace BusinessIntelligence
{
    public class MCOService : BaseApplicationService, IMCOService
    {
        private readonly IMDMSyncServices SyncServices;
        private readonly IMCORepository repository;
        private readonly IFileService fileService;
        private readonly IConfiguration _configuration;

        public MCOService(IMCORepository mcoRepository, IMDMSyncServices mDMSyncServices, IFileService fileService, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            this.SyncServices = mDMSyncServices;
            this.repository = mcoRepository;
            this.fileService = fileService;
            this._configuration = configuration;
        }

        public MCOCountResponse GetMCOCounts()
        {
            return repository.GetMCOCounts();
        }
        #region Get
        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);

        }
        protected override DataTable GetMCODesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.GetMCO(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        protected override DataTable GetDesiredErrorRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.GetErrorRecords(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);

        }
        protected override DataTable GetDesiredErrorRecordsSM(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.GetErrorRecordsSM(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);

        }
        protected override DataTable GetDesiredRecordsSm(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.GetSm(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);

        }


        public DataSet Get(string meterNumber)
        {
            return repository.Get(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataSet GetMCOresyncbymeternumber(string meterNumber)
        {
            return repository.GetMCOresyncbymeternumber(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        public DataSet GetErrorFile(string meterNumber)
        {
            return repository.GetErrorFile(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable Search(RangeRequest request)
        {
            return repository.Search(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        public DataTable SearchMCOResync(RangeRequest request)
        {
            return repository.SearchMCOResync(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        public DataTable SearchSM(RangeRequest request)
        {
            return repository.SearchSM(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public async Task<string> ExportInitialMasterLast24HoursAsync()
        {
            DataTable dataTable = repository.GetInitialMasterLast24Hours();

            if (dataTable == null || dataTable.Rows.Count == 0)
                return "No records found in last 24 hours.";

            string folderPath = _configuration["ExcelSettings:MCOErrorFilePathAfterCorrectionNonSM"];
            if (!string.IsNullOrEmpty(folderPath))
            {
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);
            }
            else
            {
                return string.Empty;
            }

            string fileName = $"InitialMaster_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
            string fullPath = Path.Combine(folderPath, fileName);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("InitialMaster");
                worksheet.Cell(1, 1).InsertTable(dataTable);
                worksheet.Columns().AdjustToContents();
                workbook.SaveAs(fullPath);
            }

            return $"Excel file saved successfully at: {fullPath}";
        }
        public async Task<string> ExportInitialMasterSMLast24HoursAsync()
        {
            DataTable dataTable = repository.GetInitialMasterSMLast24Hours();

            if (dataTable == null || dataTable.Rows.Count == 0)
                return "No records found in last 24 hours.";

            string folderPath = _configuration["ExcelSettings:MCOErrorFilePathAfterCorrectionSM"];

            if (!string.IsNullOrEmpty(folderPath))
            {
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);
            }
            else
            {
                return string.Empty;
            }

            string fileName = $"InitialMaster_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
            string fullPath = Path.Combine(folderPath, fileName);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("InitialMaster");
                worksheet.Cell(1, 1).InsertTable(dataTable);
                worksheet.Columns().AdjustToContents();
                workbook.SaveAs(fullPath);
            }

            return $"Excel file saved successfully at: {fullPath}";
        }
        //public async Task<bool> ImportLatestExcelAsync()
        //{
        //    string folderPath = _configuration["ExcelSettings:MCOFilePath"];

        //    if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
        //        throw new DirectoryNotFoundException("CSV folder not found.");

        //    var latestFile = new DirectoryInfo(folderPath)
        //        .GetFiles("*.csv")
        //        .OrderByDescending(f => f.LastWriteTime)
        //        .FirstOrDefault();

        //    if (latestFile == null)
        //        throw new FileNotFoundException("No CSV file found.");

        //    var records = new List<MCO_AccID>();

        //    using var reader = new StreamReader(latestFile.FullName);

        //    //bool isHeader = true;

        //    while (!reader.EndOfStream)
        //    {
        //        var line = await reader.ReadLineAsync();
        //        if (string.IsNullOrWhiteSpace(line))
        //            continue;

        //        //if (isHeader)
        //        //{
        //        //    isHeader = false;
        //        //    continue;
        //        //}

        //        var columns = line.Split(',');

        //        string firstColumnValue = columns[0].Trim();

        //        if (string.IsNullOrEmpty(firstColumnValue))
        //            continue;

        //        records.Add(new MCO_AccID
        //        {
        //            AccountID = firstColumnValue
        //        });
        //    }

        //    if (records.Count == 0)
        //        return false;


        //    await repository.InsertAsync(records);

        //    return true;
        //}
        public async Task<bool> ImportLatestExcelAsync()
        {
            string folderPath = _configuration["ExcelSettings:MCOFilePath"];

            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
                throw new DirectoryNotFoundException("CSV folder not found.");

            var latestFile = new DirectoryInfo(folderPath)
                .GetFiles("*.csv")
                .OrderByDescending(f => f.LastWriteTime)
                .FirstOrDefault();

            if (latestFile == null)
                throw new FileNotFoundException("No CSV file found.");

            var records = new List<MCO_AccID>();

            using var reader = new StreamReader(latestFile.FullName);

            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var columns = line.Split(',');

                // ✅ AccountID = first column
                string accountId = columns.Length > 0
                    ? columns[0].Trim()
                    : null;

                // ✅ EL column = Excel column EL → index 115
                string errorFile = columns.Length > 141
                    ? columns[141].Trim()
                    : null;

                if (string.IsNullOrEmpty(accountId))
                    continue;

                records.Add(new MCO_AccID
                {
                    AccountID = accountId,
                    ErrorFile = errorFile
                });
            }

            if (records.Count == 0)
                return false;

            await repository.InsertAsync(records);

            return true;
        }

        public async Task<bool> ImportLatestExcelAsyncSM()
        {
            string folderPath = _configuration["ExcelSettings:MCOFilePathSM"];

            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
                throw new DirectoryNotFoundException("CSV folder not found.");

            var latestFile = new DirectoryInfo(folderPath)
                .GetFiles("*.csv")
                .OrderByDescending(f => f.LastWriteTime)
                .FirstOrDefault();

            if (latestFile == null)
                throw new FileNotFoundException("No CSV file found.");

            var records = new List<MCO_AccID>();

            using var reader = new StreamReader(latestFile.FullName);

            //bool isHeader = true;

            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                //if (isHeader)
                //{
                //    isHeader = false;
                //    continue;
                //}

                var columns = line.Split(',');

                // string firstColumnValue = columns[0].Trim();
                // ✅ AccountID = first column
                string accountId = columns.Length > 0
                    ? columns[0].Trim()
                    : null;

                // ✅ EL column = Excel column EL → index 115
                string errorFile = columns.Length > 115
                    ? columns[141].Trim()
                    : null;

                //    if (string.IsNullOrEmpty(firstColumnValue))
                //        continue;

                //    records.Add(new MCO_AccID
                //    {
                //        AccountID = firstColumnValue
                //    });
                //}

                //if (records.Count == 0)
                //    return false;
                if (string.IsNullOrEmpty(accountId))
                    continue;

                records.Add(new MCO_AccID
                {
                    AccountID = accountId,
                    ErrorFile = errorFile
                });
            }

            if (records.Count == 0)
                return false;


            await repository.InsertAsyncSM(records);

            return true;
        }

        public DataTable GetMeterStatusHistory(string meterNumber)
        {
            return repository.GetStatusHistory(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public string GetMeterStatus(string meterNumber)
        {
            return repository.GetMeterStatus(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        #endregion

        #region Add
        protected override bool ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            Meter meterDetails = parameters["Entity"] as Meter;

            if (string.IsNullOrWhiteSpace(meterDetails.MeterNumber))
            {
                errors.Add("'MeterNumber' is required");
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }

        protected override string AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            Meter meterDetails = parameters["Entity"] as Meter;
            meterDetails.MeterStatus = TenantConfiguration?.SysConfig?.Misc?.DefaultMeterState ?? "Inventory";
            meterDetails.Remarks = TenantConfiguration?.SysConfig?.Misc?.GetAttribute<string>("DefaultMeterRemark", "");

            if (!String.IsNullOrEmpty(meterDetails.DeliveryChallanNumber) && meterDetails.DeliveryChallanFile != null)
            {
                if (meterDetails.DeliveryChallanFile.IsTemporary == true || (!string.IsNullOrEmpty(meterDetails.DeliveryChallanFile.FilePath) && (meterDetails.DeliveryChallanFile.FilePath.ToLower().StartsWith("http://") || meterDetails.DeliveryChallanFile.FilePath.ToLower().StartsWith("https://"))))
                {
                    UploadedFile image = meterDetails.DeliveryChallanFile;
                    UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName { FileName = image.FileName, UpdatedFileName = image.FileName, FilePath = image.FilePath, FileType = image.FileType, IsTemporary = image.IsTemporary };
                    meterDetails.DeliveryChallanFile = fileService.SaveFile(meterimage);
                }
            }

            if (!String.IsNullOrEmpty(meterDetails.DispatchInstructionNumber) && meterDetails.DispatchInstructionFile != null)
            {
                if (meterDetails.DispatchInstructionFile.IsTemporary == true || (!string.IsNullOrEmpty(meterDetails.DispatchInstructionFile.FilePath) && (meterDetails.DispatchInstructionFile.FilePath.ToLower().StartsWith("http://") || meterDetails.DispatchInstructionFile.FilePath.ToLower().StartsWith("https://"))))
                {
                    UploadedFile image = meterDetails.DispatchInstructionFile;
                    UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName { FileName = image.FileName, UpdatedFileName = image.FileName, FilePath = image.FilePath, FileType = image.FileType, IsTemporary = image.IsTemporary };
                    meterDetails.DispatchInstructionFile = fileService.SaveFile(meterimage);
                }
            }

            if (!String.IsNullOrEmpty(meterDetails.InspectionReport) && meterDetails.InspectionReportFile != null)
            {
                if (meterDetails.InspectionReportFile.IsTemporary == true || (!string.IsNullOrEmpty(meterDetails.InspectionReportFile.FilePath) && (meterDetails.InspectionReportFile.FilePath.ToLower().StartsWith("http://") || meterDetails.InspectionReportFile.FilePath.ToLower().StartsWith("https://"))))
                {
                    UploadedFile image = meterDetails.InspectionReportFile;
                    UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName { FileName = image.FileName, UpdatedFileName = image.FileName, FilePath = image.FilePath, FileType = image.FileType, IsTemporary = image.IsTemporary };
                    meterDetails.InspectionReportFile = fileService.SaveFile(meterimage);
                }
            }

            repository.Add(meterDetails, Context.TenantID, Context.UserID);

            return meterDetails.MeterNumber;
        }

        #endregion Add

        #region Update
        public bool BulkUpdateSyncStatus(List<string> accountIds)
        {
            if (accountIds == null || accountIds.Count == 0)
                throw new ArgumentException("AccountId list cannot be empty.");

            return repository.BulkUpdateSyncStatus(accountIds);
        }

        public bool BulkUpdateSyncStatusSM(List<string> accountIds)
        {
            if (accountIds == null || accountIds.Count == 0)
                throw new ArgumentException("AccountId list cannot be empty.");

            return repository.BulkUpdateSyncStatusSM(accountIds);
        }



        protected override bool ValidateUpdateResourceRequest(Dictionary<string, Object> parameters, string operationName)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            InitialMaster mcoDetails = parameters["Entity"] as InitialMaster;

            if (string.IsNullOrWhiteSpace(mcoDetails.AccountID))
            {
                errors.Add("'accountid' is required");
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }
        protected override bool ValidateUpdateResourceRequestSM(Dictionary<string, Object> parameters, string operationName)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            InitialMasterSM mcoDetails = parameters["Entity"] as InitialMasterSM;

            if (string.IsNullOrWhiteSpace(mcoDetails.AccountId))
            {
                errors.Add("'accountid' is required");
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }
        protected override bool UpdateResource(Dictionary<string, object> parameters, string operationName)
        {
            InitialMaster entity = parameters["Entity"] as InitialMaster;

            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            return repository.Update(entity, Context.TenantID, Context.UserID);
        }
        protected override bool UpdateResourceSM(Dictionary<string, object> parameters, string operationName)
        {
            InitialMasterSM entity = parameters["Entity"] as InitialMasterSM;

            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            return repository.UpdateSM(entity, Context.TenantID, Context.UserID);
        }

        public bool UpdateMCOResync(string meterNumber)
        {
            return repository.UpdateMCOResync(meterNumber);
        }
        //protected override bool UpdateResource(Dictionary<String, Object> parameters, string operationName)
        //{
        //    Meter meterDetails = parameters["Entity"] as Meter;

        //    if (!String.IsNullOrEmpty(meterDetails.DeliveryChallanNumber) && meterDetails.DeliveryChallanFile != null)
        //    {
        //        if (meterDetails.DeliveryChallanFile.IsTemporary == true || (!string.IsNullOrEmpty(meterDetails.DeliveryChallanFile.FilePath) && 
        //            (meterDetails.DeliveryChallanFile.FilePath.ToLower().StartsWith("http://") || meterDetails.DeliveryChallanFile.FilePath.ToLower().StartsWith("https://"))))
        //        {
        //            UploadedFile image = meterDetails.DeliveryChallanFile;
        //            UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName { FileName = image.FileName, UpdatedFileName = image.FileName, FilePath = image.FilePath, FileType = image.FileType, IsTemporary = image.IsTemporary };
        //            meterDetails.DeliveryChallanFile = fileService.SaveFile(meterimage);
        //        }
        //    }

        //    if (!String.IsNullOrEmpty(meterDetails.DispatchInstructionNumber) && meterDetails.DispatchInstructionFile != null)
        //    {
        //        if (meterDetails.DispatchInstructionFile.IsTemporary == true || (!string.IsNullOrEmpty(meterDetails.DispatchInstructionFile.FilePath) && (meterDetails.DispatchInstructionFile.FilePath.ToLower().StartsWith("http://") || meterDetails.DispatchInstructionFile.FilePath.ToLower().StartsWith("https://"))))
        //        {
        //            UploadedFile image = meterDetails.DispatchInstructionFile;
        //            UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName { FileName = image.FileName, UpdatedFileName = image.FileName, FilePath = image.FilePath, FileType = image.FileType, IsTemporary = image.IsTemporary };
        //            meterDetails.DispatchInstructionFile = fileService.SaveFile(meterimage);
        //        }
        //    }

        //    if (!String.IsNullOrEmpty(meterDetails.InspectionReport) && meterDetails.InspectionReportFile != null)
        //    {
        //        if (meterDetails.InspectionReportFile.IsTemporary == true || (!string.IsNullOrEmpty(meterDetails.InspectionReportFile.FilePath) && (meterDetails.InspectionReportFile.FilePath.ToLower().StartsWith("http://") || meterDetails.InspectionReportFile.FilePath.ToLower().StartsWith("https://"))))
        //        {
        //            UploadedFile image = meterDetails.InspectionReportFile;
        //            UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName { FileName = image.FileName, UpdatedFileName = image.FileName, FilePath = image.FilePath, FileType = image.FileType, IsTemporary = image.IsTemporary };
        //            meterDetails.InspectionReportFile = fileService.SaveFile(meterimage);
        //        }
        //    }

        //    return repository.Update(meterDetails, Context.TenantID, Context.UserID);
        //}

        #endregion

        #region Delete

        protected override (bool, string) DeleteAssociation(Dictionary<string, object> parameters, string operationName)
        {
            Meter meterDetails = parameters["Entity"] as Meter;
            try
            {
                SyncServices.ProcessMeterRemoveDataAsync(meterDetails.MeterNumber);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Meter Remove API call failed: {ex.Message}");
            }
            return repository.DeleteAssociation(meterDetails.MeterNumber);

        }

        protected override (bool, string) DeleteResource(Dictionary<string, object> parameters, string operationName)
        {
            Meter meterDetails = parameters["Entity"] as Meter;

            return repository.DeleteMeter(meterDetails.MeterNumber);
        }

        #endregion Delete
    }
}
