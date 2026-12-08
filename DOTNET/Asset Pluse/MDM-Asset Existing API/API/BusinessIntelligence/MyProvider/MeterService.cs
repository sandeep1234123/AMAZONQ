using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using Microsoft.Extensions.Configuration;
using Providers.Common.Data;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Threading.Tasks;
using WS_NotificationService.Data;
using WS_NotificationService.Interfaces;

namespace BusinessIntelligence
{
    public class MeterService : BaseApplicationService, IMeterService
    {
        private readonly IMDMSyncServices SyncServices;
        private readonly IMeterRepository _meterRepository;
        private readonly IFileService fileService;

        public MeterService(IMeterRepository meterRepository, IMDMSyncServices mDMSyncServices, IFileService fileService, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            this.SyncServices = mDMSyncServices;
            this._meterRepository = meterRepository;
            this.fileService = fileService;
        }

        #region Get
        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return _meterRepository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataSet Get(string meterNumber)
        {
            return _meterRepository.Get(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable Search(RangeRequest request)
        {
            return _meterRepository.Search(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }


        public DataTable ProjectName(RangeRequest request)
        {
            return _meterRepository.ProjectName(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable GetMeterStatusHistory(string meterNumber)
        {
            return _meterRepository.GetStatusHistory(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public string GetMeterStatus(string meterNumber)
        {
            return _meterRepository.GetMeterStatus(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public MeterStatusResult? GetMeterStatusCondition(string meterNumber)
        {
            return _meterRepository.GetMeterStatusCondition(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public string checkMeterCreatedby(string meterNumber)
        {
            return _meterRepository.checkMeterCreatedby(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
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

            _meterRepository.Add(meterDetails, Context.TenantID, Context.UserID);

            return meterDetails.MeterNumber;
        }

        #endregion Add

        #region Update
        protected override bool ValidateUpdateResourceRequest(Dictionary<string, Object> parameters, string operationName)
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

        protected override bool UpdateResource(Dictionary<String, Object> parameters, string operationName)
        {
            Meter meterDetails = parameters["Entity"] as Meter;

            if (!String.IsNullOrEmpty(meterDetails.DeliveryChallanNumber) && meterDetails.DeliveryChallanFile != null)
            {
                if (meterDetails.DeliveryChallanFile.IsTemporary == true || (!string.IsNullOrEmpty(meterDetails.DeliveryChallanFile.FilePath) &&
                    (meterDetails.DeliveryChallanFile.FilePath.ToLower().StartsWith("http://") || meterDetails.DeliveryChallanFile.FilePath.ToLower().StartsWith("https://"))))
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

            return _meterRepository.Update(meterDetails, Context.TenantID, Context.UserID);
        }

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
            return _meterRepository.DeleteAssociation(meterDetails.MeterNumber);

        }

        protected override (bool, string) DeleteResource(Dictionary<string, object> parameters, string operationName)
        {
            Meter meterDetails = parameters["Entity"] as Meter;

            return _meterRepository.DeleteMeter(meterDetails.MeterNumber);
        }
        #endregion Delete

        public async Task<ApiResponses> ProcessMeterStatusBatchAsync(List<MeterStatusDto> request)
        {
            var jsonResult = await _meterRepository.MeterStatusBatchAsync(request);
            if (jsonResult != null)
            {
                var response = JsonSerializer.Deserialize<MeterStatusResponse>(
                                jsonResult.ToString(),
                                new JsonSerializerOptions
                                {
                                    PropertyNameCaseInsensitive = true
                                });
                if (response != null && response.Success > 0)
                    return ApiResponses.SuccessResponse("Meter status changed successfully", jsonResult);
                else
                {
                    return ApiResponses.SuccessResponse("Meter status change failed", jsonResult);
                }
            }
            return ApiResponses.Failure("Meter status change failed");
        }
    }
}
