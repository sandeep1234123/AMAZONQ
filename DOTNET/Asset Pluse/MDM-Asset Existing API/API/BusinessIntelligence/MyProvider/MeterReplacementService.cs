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
using BusinessIntelligence.Configuration;
using Microsoft.Extensions.Options;
using System.Linq;

namespace BusinessIntelligence
{
    public class MeterReplacementService : BaseApplicationService, IMeterReplacementService
    {
        private readonly IMDMSyncServices SyncServicesMDM;
        private readonly IMeterReplacementRepository repository;
        private readonly IFileService fileService;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly IMeterService meterService;
        private readonly SysConfiguration sysConfiguration;
        private readonly IConsumerManagementService consumerManagementService;
        private readonly IOfficeHierarchyRepository officeHierarchyRepository;
        private readonly INetworkMeterRepository networkMeterRepository;

        public MeterReplacementService(IMeterReplacementRepository repository, IMDMSyncServices mDMSyncServices, IMeterService meterService, MeterInstallationWorkFlow masterInstallationWorkFlow, IFileService fileService, IOfficeHierarchyRepository officeHierarchyRepository, IConsumerManagementService consumerManagementService, INetworkMeterRepository networkMeterRepository, IOptions<SysConfiguration> sysConfiguration, ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
            this.SyncServicesMDM = mDMSyncServices;
            this.repository = repository;
            this.fileService = fileService;
            this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            this.meterService = meterService;
            this.sysConfiguration = sysConfiguration.Value;
            this.officeHierarchyRepository = officeHierarchyRepository;
            this.consumerManagementService = consumerManagementService;
            this.networkMeterRepository = networkMeterRepository;
        }

        #region GetListMethod
        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataSet GetDetails(string meterNumber, string consumerNumber, DateTime? replacementDate)
        {
            return repository.Get(meterNumber, consumerNumber, replacementDate, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable Search(RangeRequest request)
        {
            return repository.Search(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        #endregion

        #region Add
        protected override bool ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            MeterInstallation installationDetails = parameters["Entity"] as MeterInstallation;

            if (string.IsNullOrWhiteSpace(installationDetails.ConsumerNumber))
            {
                errors.Add("'Consumer Number' is required");
            }

            if (string.IsNullOrWhiteSpace(installationDetails.MeterNumber))
            {
                errors.Add("'Meter Number' is required");
            }
            else
            {
                var applicableStatuses = masterInstallationWorkFlow.GetApplicableStatuses("Installation");

                if (applicableStatuses.Count > 0)
                {
                    string meterStatus = meterService.GetMeterStatus(installationDetails.MeterNumber);

                    if (!string.IsNullOrWhiteSpace(meterStatus))
                    {
                        if (!applicableStatuses.Contains(meterStatus))
                        {
                            errors.Add($"Meter Number '{installationDetails.MeterNumber}' status is not applicable for installation, ApplicableStatuses - {string.Join(',', applicableStatuses)}");
                        }
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(installationDetails.OldMeterNumber))
            {
                errors.Add("'OldMeterNumber' is required");
            }
            else
            {
                var applicableStatuses = masterInstallationWorkFlow.GetApplicableStatuses("Replacement");

                if (applicableStatuses.Count > 0)
                {
                    string meterStatus = meterService.GetMeterStatus(installationDetails.OldMeterNumber);

                    if (!string.IsNullOrWhiteSpace(meterStatus))
                    {
                        if (!applicableStatuses.Contains(meterStatus))
                        {
                            errors.Add($"Meter Number '{installationDetails.OldMeterNumber}' status is not applicable for Replacement, ApplicableStatuses - {string.Join(',', applicableStatuses)}");
                        }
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
            MeterInstallation installationDetails = parameters["Entity"] as MeterInstallation;

            if (installationDetails.MeterImages != null && installationDetails.MeterImages.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = null;

                foreach (var image in installationDetails.MeterImages)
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
                            meterimage.UpdatedFileName = $"{Path.GetFileNameWithoutExtension(meterimage.FileName)}_{image.Key}_{installationDetails.MeterNumber}_{installationDetails.InstallationDate?.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)}{Path.GetExtension(meterimage.FileName)}";
                            image.Value.FileName = meterimage.UpdatedFileName;
                            uploadedFiles.Add(meterimage);
                        }
                        else
                        {
                            if(meterimage.FilePath!=null)
                            {
                                if (meterimage.FilePath.ToLower().StartsWith("http://") || meterimage.FilePath.ToLower().StartsWith("https://"))
                                {
                                    uploadedFiles.Add(meterimage);
                                }
                            }
                            
                        }
                    }
                }

                fileService.SaveFiles(uploadedFiles);
            }

            if (installationDetails.MeterVideo != null)
            {
                UploadedFileWithUpdatedFileName video = new UploadedFileWithUpdatedFileName { FileName = installationDetails.MeterVideo.FileName, FilePath = installationDetails.MeterVideo.FilePath, FileType = installationDetails.MeterVideo.FileType, IsTemporary = installationDetails.MeterVideo.IsTemporary };

                if (installationDetails.MeterVideo.IsTemporary == true)
                {
                    video.UpdatedFileName = $"{Path.GetFileNameWithoutExtension(video.FileName)}_Video_{installationDetails.MeterNumber}_{installationDetails.InstallationDate?.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)}{Path.GetExtension(video.FileName)}";
                    installationDetails.MeterVideo = fileService.SaveFile(video);
                    installationDetails.MeterVideo.FileName = video.UpdatedFileName;
                }
                else
                {
                    if (video.FilePath != null)
                    {
                        if (video.FilePath.ToLower().StartsWith("http://") || video.FilePath.ToLower().StartsWith("https://"))
                        {
                            installationDetails.MeterVideo = fileService.SaveFile(video);
                        }
                    }
                    
                }
            }

            if (installationDetails.OldMeterImages != null && installationDetails.OldMeterImages.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = null;
                foreach (var image in installationDetails.OldMeterImages)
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
                            meterimage.UpdatedFileName = $"{Path.GetFileNameWithoutExtension(meterimage.FileName)}_{image.Key}_{installationDetails.OldMeterNumber}_{installationDetails.InstallationDate?.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)}{Path.GetExtension(meterimage.FileName)}";
                            image.Value.FileName = meterimage.UpdatedFileName;
                            uploadedFiles.Add(meterimage);
                        }
                        else
                        {
                            if (meterimage.FilePath != null)
                            {
                                if (meterimage.FilePath.ToLower().StartsWith("http://") || meterimage.FilePath.ToLower().StartsWith("https://"))
                                {
                                    uploadedFiles.Add(meterimage);
                                }
                            }
                           
                        }
                    }
                }

                fileService.SaveFiles(uploadedFiles);
            }

            if (installationDetails.OldMeterVideo != null)
            {
                UploadedFileWithUpdatedFileName video = new UploadedFileWithUpdatedFileName { FileName = installationDetails.OldMeterVideo.FileName, FilePath = installationDetails.OldMeterVideo.FilePath, FileType = installationDetails.OldMeterVideo.FileType, IsTemporary = installationDetails.OldMeterVideo.IsTemporary };

                if (installationDetails.OldMeterVideo.IsTemporary == true)
                {
                    video.UpdatedFileName = $"{Path.GetFileNameWithoutExtension(video.FileName)}_Video_{installationDetails.OldMeterNumber}_{installationDetails.InstallationDate?.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)}{Path.GetExtension(video.FileName)}";
                    installationDetails.OldMeterVideo = fileService.SaveFile(video);
                    installationDetails.OldMeterVideo.FileName = video.UpdatedFileName;
                }
                else
                {
                    if(video.FilePath != null)
                    {
                        if (video.FilePath.ToLower().StartsWith("http://") || video.FilePath.ToLower().StartsWith("https://"))
                        {
                            installationDetails.OldMeterVideo = fileService.SaveFile(video);
                        }
                    }
                   
                }


            }

            if (installationDetails.InstallationDate == DateTime.MinValue)
            {
                installationDetails.InstallationDate = DateTime.Now;
            }

            //Office Hierarchy - Check/Put/Get office hierarchy in hierarchy table
            int? officeHierarchyId = officeHierarchyRepository.GetOfficeHierarchy(installationDetails.OfficeHierarchy, sysConfiguration.OfficeHierarchySeparator);

            //Consumer - Check/Put/Get Consumer details in consumer table
            installationDetails.ConsumerNumber = consumerManagementService.GetAddConsumer(installationDetails.ConsumerNumber);

            string ReplacedIdStr = repository.Add(installationDetails, masterInstallationWorkFlow.GetFinalStatus("Installation"), masterInstallationWorkFlow.GetFinalStatus("Replacement", installationDetails.ReasonForChange), officeHierarchyId, Context.TenantID, Context.UserID);
            int ReplacedId = int.TryParse(ReplacedIdStr, out int id) ? id : -1;
            if (ReplacedId > 0)
            {
                try
                {
                    SyncServicesMDM.ProcessMeterRepalceDataAsync(installationDetails.MeterNumber);
                }
                catch (Exception ex)
                {
                    // log the exception (do not block insertion)
                }
            }
            //Sandeep Network Meters - If NM installing then put details in network meter table
            if (!string.IsNullOrEmpty(sysConfiguration.CommaSeparateInstallationTypesForNWDevice) && sysConfiguration.CommaSeparateInstallationTypesForNWDevice.Trim().Split(',').ToList().Contains(installationDetails.InstallationType))
            {
                networkMeterRepository.PostInstallationConditionalOpration(installationDetails, Context.TenantID, Context.UserID);
            }

            string InstallationType = repository.GetReplaceMeterDetails(installationDetails.OldMeterNumber, installationDetails.InstallationDate, Context.TenantID, Context.UserID);

            if (installationDetails.IsOldMeterDetails && !string.IsNullOrEmpty(installationDetails.OldMeterNumber) && !string.IsNullOrEmpty(sysConfiguration.CommaSeparateInstallationTypesForNWDevice) && sysConfiguration.CommaSeparateInstallationTypesForNWDevice.Trim().Split(',').ToList().Contains(InstallationType))
            {
                networkMeterRepository.PostReplaceMeterConditionalOpration(installationDetails, Context.TenantID, Context.UserID);
            }

            return installationDetails.ConsumerNumber;
        }

        #endregion Add

        public DataTable GetMeterReplacementHistory(string consumerNumber,DateTime? fromDate,DateTime? toDate,string feeder,string dtr)
        {
            return repository.GetMeterReplacementHistory(consumerNumber, fromDate, toDate, feeder, dtr,Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
    }
}
