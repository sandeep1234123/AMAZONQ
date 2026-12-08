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
    public class ModemReplacementService : BaseApplicationService, IModemReplacementService
    {
        private readonly IModemReplacementRepository repository;
        private readonly IFileService fileService;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly IModemService modemService;
        private readonly SysConfiguration sysConfiguration;
        private readonly IConsumerManagementService consumerManagementService;
        private readonly IOfficeHierarchyRepository officeHierarchyRepository;
        private readonly INetworkModemRepository networkModemRepository;

        public ModemReplacementService(IModemReplacementRepository repository, IModemService modemService, MeterInstallationWorkFlow masterInstallationWorkFlow, IFileService fileService, IOfficeHierarchyRepository officeHierarchyRepository, IConsumerManagementService consumerManagementService, INetworkModemRepository networkModemRepository, IOptions<SysConfiguration> sysConfiguration, ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
            this.repository = repository;
            this.fileService = fileService;
            this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            this.modemService = modemService;
            this.sysConfiguration = sysConfiguration.Value;
            this.officeHierarchyRepository = officeHierarchyRepository;
            this.consumerManagementService = consumerManagementService;
            this.networkModemRepository = networkModemRepository;
        }

        #region GetListMethod
        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataSet GetDetails(string modemNumber, string consumerNumber, DateTime? replacementDate)
        {
            return repository.Get(modemNumber, consumerNumber, replacementDate, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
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

            ModemInstallation installationDetails = parameters["Entity"] as ModemInstallation;

            if (string.IsNullOrWhiteSpace(installationDetails.ConsumerNumber))
            {
                errors.Add("'Consumer Number' is required");
            }

            if (string.IsNullOrWhiteSpace(installationDetails.ModemNumber))
            {
                errors.Add("'Modem Number' is required");
            }
            else
            {
                var applicableStatuses = masterInstallationWorkFlow.GetApplicableStatuses("Installation");

                if (applicableStatuses.Count > 0)
                {
                    string modemStatus = modemService.GetModemStatus(installationDetails.ModemNumber);

                    if (!string.IsNullOrWhiteSpace(modemStatus))
                    {
                        if (!applicableStatuses.Contains(modemStatus))
                        {
                            errors.Add($"Modem Number '{installationDetails.ModemNumber}' status is not applicable for installation, ApplicableStatuses - {string.Join(',', applicableStatuses)}");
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
                    string modemStatus = modemService.GetModemStatus(installationDetails.OldMeterNumber);

                    if (!string.IsNullOrWhiteSpace(modemStatus))
                    {
                        if (!applicableStatuses.Contains(modemStatus))
                        {
                            errors.Add($"Modem Number '{installationDetails.OldMeterNumber}' status is not applicable for Replacement, ApplicableStatuses - {string.Join(',', applicableStatuses)}");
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
            ModemReplacement installationDetails = parameters["Entity"] as ModemReplacement;

            if (installationDetails.ModemImages != null && installationDetails.ModemImages.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = null;

                foreach (var image in installationDetails.ModemImages)
                {
                    if (image.Value != null)
                    {
                        if (uploadedFiles == null)
                        {
                            uploadedFiles = new List<UploadedFileWithUpdatedFileName>();
                        }

                        UploadedFileWithUpdatedFileName modemimage = new UploadedFileWithUpdatedFileName { FileName = image.Value.FileName, FilePath = image.Value.FilePath, FileType = image.Value.FileType, IsTemporary = image.Value.IsTemporary };

                        if (image.Value.IsTemporary == true)
                        {
                            modemimage.UpdatedFileName = $"{Path.GetFileNameWithoutExtension(modemimage.FileName)}_{image.Key}_{installationDetails.ModemNumber}_{installationDetails.InstallationDate?.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)}{Path.GetExtension(modemimage.FileName)}";
                            image.Value.FileName = modemimage.UpdatedFileName;
                            uploadedFiles.Add(modemimage);
                        }
                        else
                        {
                            if (modemimage.FilePath.ToLower().StartsWith("http://") || modemimage.FilePath.ToLower().StartsWith("https://"))
                            {
                                uploadedFiles.Add(modemimage);
                            }
                        }
                    }
                }

                fileService.SaveFiles(uploadedFiles);
            }

            if (installationDetails.ModemVideo != null)
            {
                UploadedFileWithUpdatedFileName video = new UploadedFileWithUpdatedFileName { FileName = installationDetails.ModemVideo.FileName, FilePath = installationDetails.ModemVideo.FilePath, FileType = installationDetails.ModemVideo.FileType, IsTemporary = installationDetails.ModemVideo.IsTemporary };

                if (installationDetails.ModemVideo.IsTemporary == true)
                {
                    video.UpdatedFileName = $"{Path.GetFileNameWithoutExtension(video.FileName)}_Video_{installationDetails.ModemNumber}_{installationDetails.InstallationDate?.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)}{Path.GetExtension(video.FileName)}";
                    installationDetails.ModemVideo = fileService.SaveFile(video);
                    installationDetails.ModemVideo.FileName = video.UpdatedFileName;
                }
                else
                {
                    if (video.FilePath.ToLower().StartsWith("http://") || video.FilePath.ToLower().StartsWith("https://"))
                    {
                        installationDetails.ModemVideo = fileService.SaveFile(video);
                    }
                }
            }

            if (installationDetails.OldModemImages != null && installationDetails.OldModemImages.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = null;
                foreach (var image in installationDetails.OldModemImages)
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
                            if (meterimage.FilePath.ToLower().StartsWith("http://") || meterimage.FilePath.ToLower().StartsWith("https://"))
                            {
                                uploadedFiles.Add(meterimage);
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
                    if (video.FilePath.ToLower().StartsWith("http://") || video.FilePath.ToLower().StartsWith("https://"))
                    {
                        installationDetails.OldMeterVideo = fileService.SaveFile(video);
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

            repository.Add(installationDetails, masterInstallationWorkFlow.GetFinalStatus("Installation"), masterInstallationWorkFlow.GetFinalStatus("Replacement", installationDetails.ReasonForChange), officeHierarchyId, Context.TenantID, Context.UserID);

            //Sandeep Network Meters - If NM installing then put details in network meter table
            if (!string.IsNullOrEmpty(sysConfiguration.CommaSeparateInstallationTypesForNWDevice) && sysConfiguration.CommaSeparateInstallationTypesForNWDevice.Trim().Split(',').ToList().Contains(installationDetails.InstallationType))
            {
                networkModemRepository.PostInstallationConditionalOpration(installationDetails, Context.TenantID, Context.UserID);
            }

            string InstallationType = repository.GetReplaceMeterDetails(installationDetails.OldMeterNumber, installationDetails.InstallationDate, Context.TenantID, Context.UserID);

            if (installationDetails.IsOldModemDetails && !string.IsNullOrEmpty(installationDetails.OldMeterNumber) && !string.IsNullOrEmpty(sysConfiguration.CommaSeparateInstallationTypesForNWDevice) && sysConfiguration.CommaSeparateInstallationTypesForNWDevice.Trim().Split(',').ToList().Contains(InstallationType))
            {
                networkModemRepository.PostReplaceModemConditionalOpration(installationDetails, Context.TenantID, Context.UserID);
            }

            return installationDetails.ConsumerNumber;
        }

        #endregion Add
    }
}
