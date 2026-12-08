using System;
using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Genus.IoT.Essentials.Services;
using System.Collections.Generic;
using Providers.Repository.Interfaces;
using Providers.Repository.Data.DTOs.Request;
using BusinessIntelligence.Interface;
using System.IO;
using BusinessIntelligence.WorkFlowMapping;
using Microsoft.Extensions.Options;
using BusinessIntelligence.Configuration;
using System.Linq;

namespace BusinessIntelligence.MyProvider
{
    public class MoveOutService : BaseApplicationService, IMoveOutService
    {
        private readonly IMoveOutRepository repository;
        private readonly IFileService fileService;
        private readonly IMeterService meterService;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly SysConfiguration sysConfiguration;

        public MoveOutService(IMoveOutRepository moveOutrepository, IMeterService meterService, MeterInstallationWorkFlow masterInstallationWorkFlow, IFileService fileService, IOptions<SysConfiguration> sysConfiguration, ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
            this.repository = moveOutrepository;
            this.fileService = fileService;
            this.meterService = meterService;
            this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            this.sysConfiguration = sysConfiguration.Value;
        }

        #region GetListMethod
        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataSet GetMoveOutMeterDetails(string meterNumber, string consumerNumber, DateTime? moveOutDate)
        {
            return repository.Get(meterNumber, consumerNumber, moveOutDate, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable SearchMoveOutMeter(RangeRequest request)
        {
            return repository.Search(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        #endregion

        #region Add
        protected override bool ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            MeterMoveOut moveOutDetails = parameters["Entity"] as MeterMoveOut;

            if (string.IsNullOrWhiteSpace(moveOutDetails.MeterNumber))
            {
                errors.Add("'MeterNumber' is required. ");
            }
            else
            {
                var applicableStatuses = masterInstallationWorkFlow.GetApplicableStatuses("MoveOut");

                if (applicableStatuses.Count > 0)
                {
                    string meterStatus = meterService.GetMeterStatus(moveOutDetails.MeterNumber);

                    if (!string.IsNullOrWhiteSpace(meterStatus))
                    {
                        if (!applicableStatuses.Contains(meterStatus))
                        {
                            errors.Add($"Meter Number '{moveOutDetails.MeterNumber}' status is not applicable for installation, ApplicableStatuses - {string.Join(',', applicableStatuses)}");
                        }
                    }
                    else
                    {
                        errors.Add($"Meter Number '{moveOutDetails.MeterNumber}' is not exist in our system ");
                    }
                }
            }


            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }

        protected override string AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            MeterMoveOut moveOutDetails = parameters["Entity"] as MeterMoveOut;

            if (moveOutDetails.MoveOutMeterImages != null && moveOutDetails.MoveOutMeterImages.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = null;

                foreach (var image in moveOutDetails.MoveOutMeterImages)
                {
                    if (image.Value != null)
                    {
                        if (uploadedFiles == null)
                        {
                            uploadedFiles = new List<UploadedFileWithUpdatedFileName>();
                        }

                        UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName { FileName = image.Value.FileName, FilePath = image.Value.FilePath, FileType = image.Value.FileType, IsTemporary = image.Value.IsTemporary };

                        if (image.Value.IsTemporary == true)
                        {
                            meterimage.UpdatedFileName = $"{Path.GetFileNameWithoutExtension(meterimage.FileName)}_{image.Key}_{moveOutDetails.MeterNumber}_{moveOutDetails.MoveOutDate.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)}{Path.GetExtension(meterimage.FileName)}";
                            image.Value.FileName = meterimage.UpdatedFileName;
                            uploadedFiles.Add(meterimage);
                        }
                        else
                        {
                            if (meterimage.FilePath.ToLower().StartsWith("http://") || meterimage.FilePath.ToLower().StartsWith("https://"))
                            {
                                uploadedFiles.Add(meterimage);
                            }
                        }
                    }
                }

                fileService.SaveFiles(uploadedFiles);
            }

            if (moveOutDetails.MoveOutMeterVideo != null)
            {
                UploadedFileWithUpdatedFileName video = new UploadedFileWithUpdatedFileName { FileName = moveOutDetails.MoveOutMeterVideo.FileName, FilePath = moveOutDetails.MoveOutMeterVideo.FilePath, FileType = moveOutDetails.MoveOutMeterVideo.FileType, IsTemporary = moveOutDetails.MoveOutMeterVideo.IsTemporary };
                if (moveOutDetails.MoveOutMeterVideo.IsTemporary == true)
                {

                    video.UpdatedFileName = $"{Path.GetFileNameWithoutExtension(video.FileName)}_Video_{moveOutDetails.MeterNumber}_{moveOutDetails.MoveOutDate.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)}{Path.GetExtension(video.FileName)}";
                    moveOutDetails.MoveOutMeterVideo = fileService.SaveFile(video);
                    moveOutDetails.MoveOutMeterVideo.FileName = video.UpdatedFileName;
                }
                else
                {
                    if (video.FilePath.ToLower().StartsWith("http://") || video.FilePath.ToLower().StartsWith("https://"))
                    {
                        moveOutDetails.MoveOutMeterVideo = fileService.SaveFile(video);
                    }
                }
            }

            if (moveOutDetails.MoveOutDate == DateTime.MinValue)
            {
                moveOutDetails.MoveOutDate = DateTime.Now;
            }

            repository.Add(moveOutDetails, masterInstallationWorkFlow.GetFinalStatus("MoveOut", moveOutDetails.ReasonToMoveOut), Context.TenantID, Context.UserID);

            string InstallationType = repository.GetMoveOutMeterDetails(moveOutDetails.MeterNumber, moveOutDetails.MoveOutDate, Context.TenantID, Context.UserID);

            //Sandeep Network Meters - If NM moveout then put details in network meter table
            if (!string.IsNullOrEmpty(sysConfiguration.CommaSeparateInstallationTypesForNWDevice) && sysConfiguration.CommaSeparateInstallationTypesForNWDevice.Trim().Split(',').ToList().Contains(InstallationType))
            {
                repository.GetMoveOutMeterDetails(moveOutDetails.MeterNumber, moveOutDetails.MoveOutDate, Context.TenantID, Context.UserID);
            }

            return moveOutDetails.MeterNumber;
        }

        #endregion Add
    }
}
