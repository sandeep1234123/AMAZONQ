using System;
using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Genus.IoT.Essentials.Services;
using System.Collections.Generic;
using Providers.Repository.Interfaces;
using Providers.Repository.Data.DTOs.Request;
using System.IO;
using Microsoft.Extensions.Options;
using System.Linq;
using BusinessIntelligence.Interface;
using BusinessIntelligence.WorkFlowMapping;
using BusinessIntelligence.Configuration;
using Providers.Repository;

namespace BusinessIntelligence
{
    public class ModemInstallationService : BaseApplicationService, IModemInstallationService
    {
        private readonly IModemInstallationRepository repository;
        private readonly IFileService fileService;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly IModemService modemService;
        private readonly SysConfiguration sysConfiguration;
        private readonly IConsumerManagementService consumerManagementService;
        private readonly IOfficeHierarchyRepository officeHierarchyRepository;
        private readonly INetworkModemRepository networkModemRepository;

        public ModemInstallationService(IModemInstallationRepository installationRepository, IModemService modemService, MeterInstallationWorkFlow masterInstallationWorkFlow, IFileService fileService, IOfficeHierarchyRepository officeHierarchyRepository, IConsumerManagementService consumerManagementService, INetworkModemRepository networkModemRepository, IOptions<SysConfiguration> sysConfiguration, ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
            this.repository = installationRepository;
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

        public DataSet GetDetails(string ModemNumber)
        {
            return repository.Get(ModemNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataSet GetInstallatedModemDetails(string ModemNumber)
        {
            return repository.GetInstallatedModemDetails(ModemNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable Search(RangeRequest request)
        {
            return repository.Search(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable SelectConsumer(string consumerNumber)
        {
            Dictionary<string, string> search = new Dictionary<string, string>() { { "consumerNumber", consumerNumber } };
            RangeRequest request = new RangeRequest { Start = 1, End = 20, Search = search };
            return consumerManagementService.Search(request);
        }

       
        public DataTable GetInstallatedModemsByConsumerNumber(string consumerNumber)
        {
            return repository.GetInstallatedModemByConsumerNumber(consumerNumber);
        }

        public DataTable GetInstallatedModems(List<string> ModemNumber)
        {
            return repository.GetInstallatedModem(ModemNumber);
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
                    string ModemStatus = modemService.GetModemStatus(installationDetails.ModemNumber);

                    if (!string.IsNullOrWhiteSpace(ModemStatus))
                    {
                        if (!applicableStatuses.Contains(ModemStatus))
                        {
                            errors.Add($"Modem Number '{installationDetails.ModemNumber}' status is not applicable for installation, ApplicableStatuses - {string.Join(',', applicableStatuses)}");
                        }
                    }
                    else
                    {
                        errors.Add($"Modem Number '{installationDetails.ModemNumber}' is not exist in our system ");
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
            ModemInstallation installationDetails = parameters["Entity"] as ModemInstallation;

            if (installationDetails.ModemImages != null && installationDetails.ModemImages.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = null;

                foreach (var image in installationDetails.ModemImages)
                {

                    if (image.Value != null && image.Value.FileName != null)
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

            if (installationDetails.ModemVideo != null && installationDetails.ModemVideo.FileName != null)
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

            if (installationDetails.OldMeterImages != null && installationDetails.OldMeterImages.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = null;
                foreach (var image in installationDetails.OldMeterImages)
                {
                    //Sandeep for filename is not null check add  && image.Value.FileName != null
                    if (image.Value != null && image.Value.FileName != null)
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

            if (installationDetails.OldMeterVideo != null && installationDetails.OldMeterVideo.FileName != null)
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


            int? officeHierarchyId = officeHierarchyRepository.GetOfficeHierarchy(installationDetails.OfficeHierarchy, sysConfiguration.OfficeHierarchySeparator);

            installationDetails.ConsumerNumber = consumerManagementService.GetAddConsumer(installationDetails.ConsumerNumber);

            repository.Add(installationDetails, masterInstallationWorkFlow.GetFinalStatus("Installation"), officeHierarchyId, Context.TenantID, Context.UserID);


            if (!string.IsNullOrEmpty(sysConfiguration.CommaSeparateInstallationTypesForNWDevice) && sysConfiguration.CommaSeparateInstallationTypesForNWDevice.Trim().Split(',').ToList().Contains(installationDetails.InstallationType))
            {
                networkModemRepository.PostInstallationConditionalOpration(installationDetails, Context.TenantID, Context.UserID);
            }

            return installationDetails.ConsumerNumber;

        }

        

        #endregion Add

        #region Update
        protected override bool ValidateUpdateResourceRequest(Dictionary<string, Object> parameters, string operationName)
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

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }

        protected override bool UpdateResource(Dictionary<String, Object> parameters, string operationName)
        {
            ModemInstallation installationDetails = parameters["Entity"] as ModemInstallation;

            if (installationDetails.ModemImages != null && installationDetails.ModemImages.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = null;

                foreach (var image in installationDetails.ModemImages)
                {
                    if (image.Value != null && image.Value.FileName != null)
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

            if (installationDetails.ModemVideo != null && installationDetails.ModemVideo.FileName != null)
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

            if (installationDetails.OldMeterImages != null && installationDetails.OldMeterImages.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = null;
                foreach (var image in installationDetails.OldMeterImages)
                {
                    if (image.Value != null && image.Value.FileName != null)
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

            if (installationDetails.OldMeterVideo != null && installationDetails.OldMeterVideo.FileName != null)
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

            return repository.Update(installationDetails, Context.TenantID, Context.UserID);
        }

        #endregion
    }
}
