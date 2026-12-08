
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Providers.Common.Data;
using Providers.Common.DTO;
using Providers.Repository;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using static Providers.Repository.Data.DTOs.Enum.AssetEnum;
using static Providers.Repository.Data.DTOs.Request.WhatsAppIntegration;

namespace BusinessIntelligence
{
    public class MeterInstallationService : BaseApplicationService, IMeterInstallationService
    {
        private readonly IMDMSyncServices syncServicesMDM;
        private readonly IMeterInstallationRepository repository;
        private readonly IFileService fileService;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly IMeterService meterService;
        private readonly SysConfiguration sysConfiguration;
        private readonly IConsumerManagementService consumerManagementService;
        private readonly IOfficeHierarchyRepository officeHierarchyRepository;
        private readonly INetworkMeterRepository networkMeterRepository;
        //Change Type Defined
        private readonly List<string> allowedChangeTypes = new() { "NSC", "Onboarding", "AttributeChange" };
        private readonly IConfiguration _config;
        public MeterInstallationService(IMeterInstallationRepository installationRepository, IMDMSyncServices mDMSyncServices, IMeterService meterService, MeterInstallationWorkFlow masterInstallationWorkFlow, IFileService fileService, IOfficeHierarchyRepository officeHierarchyRepository, IConsumerManagementService consumerManagementService, INetworkMeterRepository networkMeterRepository, IOptions<SysConfiguration> sysConfiguration, ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
            this.syncServicesMDM = mDMSyncServices;
            this.repository = installationRepository;
            this.fileService = fileService;
            this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            this.meterService = meterService;
            this.sysConfiguration = sysConfiguration.Value;
            this.officeHierarchyRepository = officeHierarchyRepository;
            this.consumerManagementService = consumerManagementService;
            this.networkMeterRepository = networkMeterRepository;
            this._config = configuration;
        }
        public bool IsAllowedAMISPCSPDCLCode(string amispCode)
        {
            var allowedCodes = new List<string> { "CSPDCL" };
            return allowedCodes.Contains(amispCode);
        }
        public bool IsAllowedRajasthanAMISPCode(string amispCode)
        {
            var allowedCodes = new List<string> { "JdVVNL" };
            return allowedCodes.Contains(amispCode);
        }
        #region GetListMethod
        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        protected override DataTable GetNSCDesiredRecords(RangeRequest request, string type, string p_offhierarchy , string p_offhierarchy_name)
        {
            return repository.GetNSCDashboardDetailsAsync(request, type, p_offhierarchy, p_offhierarchy_name);
        }
        public DataSet GetDetails(string meterNumber)
        {
            return repository.Get(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        public DataSet MSEDCL_GetDetails(string meterNumber)
        {
            return repository.MSEDCL_Get(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        public DataSet GetInstallatedMeterDetails(string meterNumber)
        {
            return repository.GetInstallatedMeterDetails(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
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
        public DataTable GetInstallatedMetersByConsumerNumber(string consumerNumber)
        {
            return repository.GetInstallatedMetersByConsumerNumber(consumerNumber);
        }
        public DataTable GetInstallatedMeters(List<string> meterNumbers)
        {
            return repository.GetInstallatedMeters(meterNumbers);
        }
        public async Task<List<WFMInstallationReportResponse>> GetWFMInstallationReport(
     string region,
     string zone,
     string circle)
        {
            return await repository.GetWFMInstallationReport(region, zone, circle);
        }
        #endregion
        #region Add
        protected override bool ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            MeterInstallation installationDetails = parameters["Entity"] as MeterInstallation;
            string[] ndwcode = installationDetails.NetworkDeviceCode.Split(new[] { '/' });
            int? officeHierarchyId = officeHierarchyRepository.GetOfficeHierarchy(installationDetails.OfficeHierarchy, sysConfiguration.OfficeHierarchySeparator);

            if (sysConfiguration.NwtCheck)
            {
                string errorMessage;
                bool? CheckNdwCode = officeHierarchyRepository.GetndwcodeHierarchy(ndwcode, out errorMessage);

                if (CheckNdwCode == false)
                {
                    errors.Add(errorMessage);
                }

                if (string.IsNullOrWhiteSpace(installationDetails.ConsumerNumber))
                {
                    errors.Add("'Consumer Number' is required");
                }
            }
            //TODO: Checking SM to SM Cases, Rejecting the Payload if RFC Code is note found
            try
            {
                var extensionObj = JObject.Parse(installationDetails.Extension);

                var sourceProperty = extensionObj.Properties()
                    .FirstOrDefault(p => string.Equals(p.Name, "IsSMtoSM", StringComparison.OrdinalIgnoreCase));

                var sourceValue = sourceProperty?.Value?.ToString();

                if (!string.IsNullOrEmpty(sourceValue) && sourceValue.Equals("true", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(installationDetails.ReasonForChange))
                    {
                        errors.Add("'Reason For Change' is required");
                    }
                    else
                    {
                        var info = RfcCodeLookup.GetByCode(installationDetails.ReasonForChange);

                        if (info != null)
                        {
                            installationDetails.OldMeterStatus = info.MeterStatus;
                            //string eventName = info.OldMeterStatusEvent;
                        }
                        else
                        {
                            errors.Add($"Invalid 'Reason For Change' Code: {installationDetails.ReasonForChange}");
                        }
                    }
                }
            }
            catch
            {
            }
            //Adding Logic for MF
            #region ValidationMF

            if (installationDetails.MF is null || string.IsNullOrWhiteSpace(installationDetails.InstallationType))
            {
                errors.Add("'MF' and 'Meter Type' are required for MF validation.");
            }
            else
            {
                decimal mfValue = installationDetails.MF.Value;
                string installationType = installationDetails.InstallationType.ToUpper();

                if (mfValue == 0)
                {
                    errors.Add("MF value cannot be zero.");
                }
                else if (installationType == "WC METER")
                {
                    if (mfValue != 1)
                    {
                        errors.Add("MF value for 'WC Meter' must be exactly 1.");
                    }
                }
                //else if (installationType == "LTCT METER")
                //{
                //    if (mfValue < 1)
                //    {
                //        errors.Add("MF value for 'LTCT Meter' must be 1 or greater.");
                //    }
                //}
                //else if (installationType == "HTCT METER")
                //{
                //    if (mfValue <= 1)
                //    {
                //        errors.Add("MF value for 'HTCT Meter' must be greater than 1.");
                //    }
                //}
            }

            #endregion

            //End MF
            if (string.IsNullOrWhiteSpace(installationDetails.MeterNumber))
            {
                errors.Add("'Meter Number' is required");
            }
            else
            {
                if (officeHierarchyId != null)
                {
                    var applicableStatuses = masterInstallationWorkFlow.GetApplicableStatuses("Installation");

                    if (applicableStatuses.Count > 0)
                    {
                        var responseStatus = meterService.GetMeterStatusCondition(installationDetails.MeterNumber) ?? new MeterStatusResult();
                        bool isInstallable = true;
                        if (responseStatus?.MeterConditionId > 0 && !(MeterCondition.New.Equals(responseStatus.MeterConditionId) || MeterCondition.Reusable.Equals(responseStatus.MeterConditionId)))
                        { isInstallable = false; }

                        if (IsAllowedRajasthanAMISPCode(sysConfiguration.AMISPCode))
                        {
                            if ((responseStatus?.CreatedBy ?? "0") != "-1")//only skip this condition for meter which have already be createdby -1
                            {
                                if (!string.IsNullOrWhiteSpace(responseStatus?.MeterStatus))
                                {//not in inventory && not installable 
                                    if (!applicableStatuses.Contains(responseStatus?.MeterStatus) && !isInstallable)
                                    {
                                        errors.Add($"Meter Number '{installationDetails.MeterNumber}' status is not applicable for installation, ApplicableStatuses - {string.Join(',', applicableStatuses)}");
                                    }
                                }
                                else
                                {
                                    errors.Add($"Meter Number '{installationDetails.MeterNumber}' is not exist in our system ");
                                }
                            }
                        }
                        else
                        {
                            if (!string.IsNullOrWhiteSpace(responseStatus?.MeterStatus))
                            {//not in inventory && not installable 
                                if (!applicableStatuses.Contains(responseStatus?.MeterStatus) && !isInstallable)
                                {
                                    errors.Add($"Meter Number '{installationDetails.MeterNumber}' status is not applicable for installation, ApplicableStatuses - {string.Join(',', applicableStatuses)}");
                                }
                            }
                            else
                            {
                                errors.Add($"Meter Number '{installationDetails.MeterNumber}' is not exist in our system ");
                            }

                        }
                    }
                }
                else
                {
                    errors.Add("Office hierarchy is required.");
                }

            }




            // Proceed only if MeterSealNumbers is present and check for duplicate
            if (installationDetails.MeterSealNumbers != null)
            {
                //Implement String Trimming for Seal Values
                foreach (var seal in installationDetails.MeterSealNumbers)
                {
                    if (!string.IsNullOrWhiteSpace(seal.SealValue))
                    {
                        seal.SealValue = seal.SealValue.Trim();
                    }
                }

                // Filter Box seals with valid SealValue
                var boxSeals = installationDetails.MeterSealNumbers
                    .Where(s => !string.IsNullOrWhiteSpace(s.SealName)
                                && s.SealName.Contains("Box", StringComparison.OrdinalIgnoreCase)
                                && !string.IsNullOrWhiteSpace(s.SealValue))
                    .ToList();

                // Find duplicate SealValue
                var duplicates = boxSeals
                    .GroupBy(s => s.SealValue)
                    .Where(g => g.Count() > 1)
                    .ToList();

                if (duplicates.Any())
                {
                    var duplicateMessages = duplicates
                        .Select(g => $"{g.Key} used in {string.Join(", ", g.Select(s => s.SealName))}");

                    errors.Add($"Duplicate box seal values found: {string.Join("; ", duplicateMessages)}");
                }
            }



            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }
            return isValidRequest;
        }
        protected override bool MSEDCL_ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            MeterInstallation_MSEDCL installationDetails = parameters["Entity"] as MeterInstallation_MSEDCL;
            string[] ndwcode = installationDetails.NetworkDeviceCode.Split(new[] { '/' });
            int? officeHierarchyId = officeHierarchyRepository.GetOfficeHierarchy(installationDetails.OfficeHierarchy, sysConfiguration.OfficeHierarchySeparator);


            var errordict = new Dictionary<string, string>
            {
               { nameof(installationDetails.BU), "'BU' is required" },
               { nameof(installationDetails.ConsumerNumber),"'Consumer Number' is required" },
               { nameof(installationDetails.MeterNumber),"'Meter Number' is required" },
               { nameof(installationDetails.InstallationType),"'Installation Type' is required" },
               { nameof(installationDetails.NetworkDeviceCode),"'Network device code' is required" },
               { nameof(installationDetails.OfficeHierarchy),"'Office Hierarchy' is required" },
               { nameof(installationDetails.Lab_no),"'Lab number' is required" },
               { nameof(installationDetails.Install_by),"'Install by' is required" },
               { nameof(installationDetails.Unit_of_measurement),"'Unit of measurement' is required" },
            };
            if (installationDetails.IsOldMeterDetails)
            {
                errordict.Add(nameof(installationDetails.OldMeterNumber), "'Old Meter Number' is required");
                errordict.Add(nameof(installationDetails.Oldmetermake), "'Old Meter Make' is required");
                errordict.Add(nameof(installationDetails.ReasonForChange), "'Reason for Change' is required");
            }

            foreach (var property in errordict)
            {
                var propertyValue = installationDetails.GetType().GetProperty(property.Key).GetValue(installationDetails, null) as string;
                if (string.IsNullOrWhiteSpace(propertyValue))
                {
                    errors.Add(property.Value);
                }
            }
            if (ndwcode.Length > 0)
            {
                if (ndwcode[0].Length > 6)
                {
                    errors.Add("Substation Code cannot exceed 6 digits.");
                }
            }
            if (ndwcode.Length > 1)
            {
                if (ndwcode[1].Length > 3)
                {
                    errors.Add("Feeder Code cannot exceed 3 digits.");
                }
            }
            if (ndwcode.Length > 2)
            {
                if (ndwcode[2].Length > 7)
                {
                    errors.Add("DTC Code cannot exceed 7 digits.");
                }
            }

            if (errors.Count == 0)
            {
                if (installationDetails.NetworkDeviceCode != null)
                {

                    if (installationDetails.InstallationType == "DT Meter")
                    {
                        if (string.IsNullOrWhiteSpace(ndwcode[2]) || string.IsNullOrWhiteSpace(ndwcode[1]) || string.IsNullOrWhiteSpace(ndwcode[0]))
                        {
                            if (string.IsNullOrWhiteSpace(ndwcode[2]) && string.IsNullOrWhiteSpace(ndwcode[1]) && string.IsNullOrWhiteSpace(ndwcode[0]))
                            {
                                errors.Add("Network hierarchy is required and It can not be null. Expected format - substation_code/Feeder_code/DT_code");
                            }
                            else
                            {
                                if (string.IsNullOrWhiteSpace(ndwcode[2]))
                                {
                                    errors.Add("For DT Meter installation, DT Code is required in Network Hierarchy. Expected format - SubstationCode/FeederCode/DTCode");
                                }
                                if (string.IsNullOrWhiteSpace(ndwcode[1]))
                                {
                                    errors.Add("For DT Meter installation, Feeder Code is also required in Network Hierarchy. Expected format - SubstationCode/FeederCode/DTCode");
                                }
                                if (string.IsNullOrWhiteSpace(ndwcode[0]))
                                {
                                    errors.Add("For DT Meter installation, Substation Code is also required in Network Hierarchy. Expected format - SubstationCode/FeederCode/DTCode");
                                }
                            }
                        }

                    }
                    else if (installationDetails.InstallationType == "Feeder Meter")
                    {
                        if (string.IsNullOrWhiteSpace(ndwcode[1]) || string.IsNullOrWhiteSpace(ndwcode[0]))
                        {
                            if (string.IsNullOrWhiteSpace(ndwcode[1]) && string.IsNullOrWhiteSpace(ndwcode[0]))
                            {
                                errors.Add("Network Hierarchy is required. Expected Format - SubstationCode/FeederCode");
                            }
                            else
                            {
                                if (string.IsNullOrWhiteSpace(ndwcode[1]))
                                {
                                    errors.Add("For Feeder Meter installation, Feeder Code is also required in Network Hierarchy. Expected format - SubstationCode/FeederCode");
                                }
                                if (string.IsNullOrWhiteSpace(ndwcode[0]))
                                {
                                    errors.Add("For Feeder Meter installation, Substation Code is also required in Network Hierarchy. Expected format - SubstationCode/FeederCode");
                                }
                            }
                        }

                    }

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
                        else
                        {
                            errors.Add($"Meter Number '{installationDetails.MeterNumber}' is not exist in our system ");
                        }
                    }
                    if (officeHierarchyId == null)
                    {
                        errors.Add("Office hierarchy is required.");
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
                    //Filename is not null check add && image.Value.FileName!=null
                    if (image.Value != null && image.Value.FileName != null)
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
                            if (meterimage.FilePath.ToLower().StartsWith("http://") || meterimage.FilePath.ToLower().StartsWith("https://"))
                            {
                                uploadedFiles.Add(meterimage);
                            }
                        }
                    }
                }

                fileService.SaveFiles(uploadedFiles);
            }

            if (installationDetails.MeterVideo != null && installationDetails.MeterVideo.FileName != null)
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
                    if (video.FilePath.ToLower().StartsWith("http://") || video.FilePath.ToLower().StartsWith("https://"))
                    {
                        installationDetails.MeterVideo = fileService.SaveFile(video);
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

            //Sandeep by 23/23/23/23 - this below line match with hash values
            int? officeHierarchyId = officeHierarchyRepository.GetOfficeHierarchy(installationDetails.OfficeHierarchy, sysConfiguration.OfficeHierarchySeparator);
            //Sandeep by Consumer add -- table consumer portable 

            if (!string.IsNullOrEmpty(installationDetails.Extension))
            {
                var extensionObj = JObject.Parse(installationDetails?.Extension);
                var mobileNumberKyc = extensionObj.Properties()
                    .FirstOrDefault(p => string.Equals(p.Name, "mobileNumberKyc", StringComparison.OrdinalIgnoreCase))
                    ?.Value?.ToString();

                if (!string.IsNullOrEmpty(mobileNumberKyc))
                {
                    installationDetails.ConsumerNumber = consumerManagementService.GetAddConsumer(installationDetails);
                }
                else
                    installationDetails.ConsumerNumber = consumerManagementService.GetAddConsumer(installationDetails.ConsumerNumber);
            }
            else
                installationDetails.ConsumerNumber = consumerManagementService.GetAddConsumer(installationDetails.ConsumerNumber);

            //get network_hierarchy id for given network and office hierarchy
            int? netHierarchyId = officeHierarchyRepository.GetNetworkHierarchy(installationDetails.NetworkDeviceCode, sysConfiguration.OfficeHierarchySeparator, officeHierarchyId);
            //check point for IsInserted
            string insertedIdStr = repository.Add(installationDetails, masterInstallationWorkFlow.GetFinalStatus("Installation"), officeHierarchyId, netHierarchyId, Context.TenantID, Context.UserID);
            int insertedId = int.TryParse(insertedIdStr, out int id) ? id : -1;
            if (insertedId > 0)
            {
                try
                {
                    syncServicesMDM.ProcessMeterAddDataAsync(installationDetails.MeterNumber);
                }
                catch (Exception ex)
                {

                    // log the exception (do not block insertion)
                }
            }
            //Sandeep Network Meters - get Network Device Code and
            //Installation Type : Feeder-In / OUT and DT then we insert the entry in Network Meters
            if (!string.IsNullOrEmpty(sysConfiguration.CommaSeparateInstallationTypesForNWDevice) && sysConfiguration.CommaSeparateInstallationTypesForNWDevice.Trim().Split(',').ToList().Contains(installationDetails.InstallationType))
            {
                networkMeterRepository.PostInstallationConditionalOpration(installationDetails, Context.TenantID, Context.UserID);
            }

            //update DT Master with DTC_CAPACITY
            if (installationDetails.InstallationType == "DT Meter")
            {
                repository.UpdateDTMaster(installationDetails, officeHierarchyId);
            }

            return installationDetails.ConsumerNumber;

        }
        protected override string MSEDCL_AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            MeterInstallation_MSEDCL installationDetails = parameters["Entity"] as MeterInstallation_MSEDCL;

            if (installationDetails.MeterImages != null && installationDetails.MeterImages.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = null;

                foreach (var image in installationDetails.MeterImages)
                {
                    //Sandeep for filename is not null check add && image.Value.FileName!=null
                    if (image.Value != null && image.Value.FileName != null)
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
                            if (meterimage.FilePath.ToLower().StartsWith("http://") || meterimage.FilePath.ToLower().StartsWith("https://"))
                            {
                                uploadedFiles.Add(meterimage);
                            }
                        }
                    }
                }

                fileService.SaveFiles(uploadedFiles);
            }
            if (installationDetails.MeterVideo != null && installationDetails.MeterVideo.FileName != null)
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
                    if (video.FilePath.ToLower().StartsWith("http://") || video.FilePath.ToLower().StartsWith("https://"))
                    {
                        installationDetails.MeterVideo = fileService.SaveFile(video);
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
            //Sandeep by 23/23/23/23 - this below line match with hash values
            int? officeHierarchyId = officeHierarchyRepository.GetOfficeHierarchy(installationDetails.OfficeHierarchy, sysConfiguration.OfficeHierarchySeparator);
            //get network_hierarchy id for given network and office hierarchy
            int? netHierarchyId = officeHierarchyRepository.GetNetworkHierarchy(installationDetails.NetworkDeviceCode, sysConfiguration.OfficeHierarchySeparator, officeHierarchyId);

            //Sandeep by Consumer add -- table consumer portable 
            installationDetails.ConsumerNumber = consumerManagementService.GetAddConsumer(installationDetails.ConsumerNumber);
            repository.MSEDCL_Add(installationDetails, masterInstallationWorkFlow.GetFinalStatus("Installation"), officeHierarchyId, netHierarchyId, Context.TenantID, Context.UserID);
            //Sandeep Network Meters - get Network Device Code and
            //Installation Type : Feeder-In / OUT and DT then we insert the entry in Network Meters
            if (!string.IsNullOrEmpty(sysConfiguration.CommaSeparateInstallationTypesForNWDevice) && sysConfiguration.CommaSeparateInstallationTypesForNWDevice.Trim().Split(',').ToList().Contains(installationDetails.InstallationType))
            {
                //networkMeterRepository.PostInstallationConditionalOpration(installationDetails, Context.TenantID, Context.UserID);
            }
            return installationDetails.ConsumerNumber;

        }
        protected override bool MIValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();
            MI installationDetails = parameters["Entity"] as MI;
            string[] ndwcode = installationDetails.NetworkHierarchy.Split(new[] { '/' });
            int? officeHierarchyId = officeHierarchyRepository.GetOfficeHierarchy(installationDetails.OfficeHierarchy, sysConfiguration.OfficeHierarchySeparator);
            if (officeHierarchyId != null)
            {
                var applicableStatuses = masterInstallationWorkFlow.GetApplicableStatuses("Installation");

                if (applicableStatuses.Count > 0)
                {
                    string meterStatus = meterService.GetMeterStatus(installationDetails.NewMeterSerialNumber);

                    if (!string.IsNullOrWhiteSpace(meterStatus))
                    {
                        if (!applicableStatuses.Contains(meterStatus))
                        {
                            errors.Add($"Meter Number '{installationDetails.NewMeterSerialNumber}' status is not applicable for installation, ApplicableStatuses - {string.Join(',', applicableStatuses)}");
                        }
                    }
                    else
                    {
                        errors.Add($"Meter Number '{installationDetails.NewMeterSerialNumber}' does not exist in our system ");
                    }
                }
            }
            else
            {
                errors.Add("Office hierarchy is required.");
            }
            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }
            return isValidRequest;
        }
        protected override string MI_AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            MI installationDetails = parameters["Entity"] as MI;

            if (installationDetails.NewMeterPhotos != null && installationDetails.NewMeterPhotos.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = new List<UploadedFileWithUpdatedFileName>();

                foreach (var image in installationDetails.NewMeterPhotos)
                {
                    if (image != null && !string.IsNullOrEmpty(image.FileName))
                    {
                        //UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName { FileName = newmeterImage.FileName, FilePath = newmeterImage.FilePath, FileType = newmeterImage.FileType, IsTemporary = newmeterImage.IsTemporary };
                        UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName
                        {
                            FileName = image.FileName,
                            FilePath = image.FilePath,
                            FileType = image.FileType,
                            IsTemporary = image.IsTemporary ?? false
                        };

                        if (image.IsTemporary == true)
                        {
                            meterimage.UpdatedFileName = $"{Path.GetFileNameWithoutExtension(meterimage.FileName)}_{image}_{installationDetails.NewMeterSerialNumber}_{installationDetails.InstallationDate.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)}{Path.GetExtension(meterimage.FileName)}";
                            image.FileName = meterimage.UpdatedFileName;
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

            if (installationDetails.OldMeterPhotos != null && installationDetails.OldMeterPhotos.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = new List<UploadedFileWithUpdatedFileName>();

                foreach (var image in installationDetails.OldMeterPhotos)
                {
                    if (image != null && !string.IsNullOrEmpty(image.FileName))
                    {
                        UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName
                        {
                            FileName = image.FileName,
                            FilePath = image.FilePath,
                            FileType = image.FileType,
                            IsTemporary = image.IsTemporary ?? false
                        };

                        if (image.IsTemporary == true)
                        {
                            meterimage.UpdatedFileName = $"{Path.GetFileNameWithoutExtension(meterimage.FileName)}_{image}_{installationDetails.NewMeterSerialNumber}_{installationDetails.InstallationDate.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)}{Path.GetExtension(meterimage.FileName)}";
                            image.FileName = meterimage.UpdatedFileName;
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

            if (installationDetails.InstallationDate == DateTime.MinValue)
            {
                installationDetails.InstallationDate = DateTime.Now;
            }

            int? officeHierarchyId = officeHierarchyRepository.GetOfficeHierarchy(installationDetails.OfficeHierarchy, sysConfiguration.OfficeHierarchySeparator);
            int? netHierarchyId = officeHierarchyRepository.GetNetworkHierarchy(installationDetails.NetworkHierarchy, sysConfiguration.OfficeHierarchySeparator, officeHierarchyId);

            installationDetails.ConsumerNumber = consumerManagementService.GetAddConsumer(installationDetails.ConsumerNumber);

            repository.MI(installationDetails, masterInstallationWorkFlow.GetFinalStatus("Installation"), officeHierarchyId, netHierarchyId, Context.TenantID, Context.UserID);

            if (!string.IsNullOrEmpty(sysConfiguration.CommaSeparateInstallationTypesForNWDevice) && sysConfiguration.CommaSeparateInstallationTypesForNWDevice.Trim().Split(',').ToList().Contains(installationDetails.InstallationType))
            {
                networkMeterRepository.PostInstallationConditionalOprationMI(installationDetails, Context.TenantID, Context.UserID);
            }
            return installationDetails.ConsumerNumber;
        }
        protected override (bool, List<ResponseArray1>) MSEDCL_DTC_ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            List<ResponseArray1> responseList = new List<ResponseArray1>();

            DTCmaster_msedcl[] masterDetailsArray = parameters["Entity"] as DTCmaster_msedcl[];

            foreach (var masterDetails in masterDetailsArray)
            {
                bool isValid = true;
                List<string> currentErrors = new List<string>();

                bool isFlagString = masterDetails.STATUS_FLAG != null && masterDetails.STATUS_FLAG.All(char.IsDigit);

                var propertyErrorMap = new Dictionary<string, string>
                {
                    { nameof(masterDetails.BU), "'BU' is required" },
                    { nameof(masterDetails.SUBSTATION_CODE), "'Substation code' is required" },
                    { nameof(masterDetails.FEEDER_CODE), "'Feeder code' is required" },
                    { nameof(masterDetails.DTC_CODE), "'DTC code' is required" },
                    { nameof(masterDetails.DTC_CAPACITY), "'DTC capacity' is required" },
                    { nameof(masterDetails.DTC_PHASE), "'DTC phase' is required" },
                    { nameof(masterDetails.DTC_TYPE), "'DTC type' is required" },
                    { nameof(masterDetails.STATUS_FLAG), "'Status flag' is required" },
                };

                foreach (var property in propertyErrorMap)
                {
                    var propertyValue = masterDetails.GetType().GetProperty(property.Key).GetValue(masterDetails, null) as string;
                    if (string.IsNullOrWhiteSpace(propertyValue) || propertyValue == null)
                    {
                        currentErrors.Add(property.Value);
                    }
                }
                if (currentErrors.Count == 0)
                {
                    if (masterDetails.BU.Length > 4)
                    {
                        currentErrors.Add("BU cannot exceed 4 digits, Please enter up to 4 digits only.");
                    }
                    if (masterDetails.SUBSTATION_CODE.Length > 6)
                    {
                        currentErrors.Add("Substation code cannot exceed 6 digits, Please enter up to 6 digits only.");
                    }
                    if (masterDetails.FEEDER_CODE.Length > 3)
                    {
                        currentErrors.Add("Feeder code cannot exceed 3 digits, Please enter up to 3 digits only.");
                    }
                    if (masterDetails.DTC_CODE.Length > 7)
                    {
                        currentErrors.Add("DTC code cannot exceed 7 digits, Please enter up to 7 digits only.");
                    }
                    if (!isFlagString)
                    {
                        if (masterDetails.STATUS_FLAG.Length > 1)
                        {
                            currentErrors.Add("Status flag cannot be greater than 1 character");
                        }
                        if (!masterDetails.STATUS_FLAG.All(c => c == 'N' || c == 'U' || c == 'D'))
                        {
                            currentErrors.Add("'Feeder Status Flag' must be 'N' = New, U = Update, D = Delete");
                        }

                    }
                    else
                    {
                        currentErrors.Add("Status flag cannot contain digits");
                    }
                }

                string requestId = masterDetails.REQUEST_ID; // Replace with actual request ID if available

                if (currentErrors.Count > 0)
                {
                    responseList.Add(new ResponseArray1
                    {
                        REQUEST_ID = requestId,
                        STATUS = "FAILED",
                        DESCRIPTION = string.Join("; ", currentErrors)
                    });
                    isValid = false;
                }
                else
                {
                    //Already checked in the database
                    //responseList.Add(new ResponseArray1
                    //{
                    //    REQUEST_ID = requestId,
                    //    STATUS = "SUCCESS",
                    //    DESCRIPTION = $"Request Id: {masterDetails.Request_Id}, DTC Code: {masterDetails.DTC_CODE}"
                    //});
                }
            }
            // No exception thrown, return the status and response list
            bool allSuccess = responseList.All(r => r.STATUS == "SUCCESS");
            return (allSuccess, responseList);
        }
        protected override (bool, List<ResponseArray1>) MSEDCL_Feeder_ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            List<ResponseArray1> responseList = new List<ResponseArray1>();
            FeederMaster_msedcl[] masterDetailsArray = parameters["Entity"] as FeederMaster_msedcl[];

            foreach (var masterDetails in masterDetailsArray)
            {
                bool isValid = true;
                List<string> currentErrors = new List<string>();

                bool isStatusFlagString = masterDetails.FEEDER_STATUS_FLAG != null && masterDetails.FEEDER_STATUS_FLAG.All(char.IsDigit);
                bool isMercFlag = masterDetails.FEEDER_MERC_FLAG != null && masterDetails.FEEDER_MERC_FLAG.All(char.IsDigit);

                var propertyErrorMap = new Dictionary<string, string>
                {
                    { nameof(masterDetails.BU), "'BU' is required" },
                    { nameof(masterDetails.SUBSTATION_CODE), "'Substation code' is required" },
                    { nameof(masterDetails.FEEDER_CODE), "'Feeder code' is required" },
                    { nameof(masterDetails.FEEDER_NAME), "'Feeder name' is required" },
                    { nameof(masterDetails.FEEDER_MERC_FLAG), "'Feeder MERC flag' is required" },
                    { nameof(masterDetails.FEEDER_STATUS_FLAG), "'Feeder Status Flag' is required" },
                };

                foreach (var property in propertyErrorMap)
                {
                    var propertyValue = masterDetails.GetType().GetProperty(property.Key).GetValue(masterDetails, null) as string;
                    if (string.IsNullOrWhiteSpace(propertyValue) || propertyValue == null)
                    {
                        currentErrors.Add(property.Value);
                    }
                }

                if (currentErrors.Count == 0)
                {
                    if (masterDetails.BU.Length > 4)
                    {
                        currentErrors.Add("BU cannot exceed 4 digits, Please enter up to 4 digits only.");
                    }
                    if (masterDetails.SUBSTATION_CODE.Length > 6)
                    {
                        currentErrors.Add("Substation code cannot exceed 6 digits, Please enter up to 6 digits only.");
                    }
                    if (masterDetails.FEEDER_CODE.Length > 3)
                    {
                        currentErrors.Add("Feeder code cannot exceed 3 digits, Please enter up to 3 digits only.");
                    }
                    if (!isStatusFlagString)
                    {
                        if (masterDetails.FEEDER_MERC_FLAG.Length > 1)
                        {
                            currentErrors.Add("'Feeder MERC flag' cannot be greater than 1 character");
                        }
                        if (!masterDetails.FEEDER_STATUS_FLAG.All(c => c == 'N' || c == 'U' || c == 'D'))
                        {
                            currentErrors.Add("'Feeder Status Flag' must be 'N' = New, U = Update, D = Delete");
                        }
                    }
                    else
                    {
                        currentErrors.Add("'Feeder MERC flag' cannot contain digits");
                    }
                    if (!isMercFlag)
                    {
                        if (masterDetails.FEEDER_MERC_FLAG.Length > 1)
                        {
                            currentErrors.Add("'Feeder MERC flag' cannot be greater than 1 character");
                        }
                        if (!masterDetails.FEEDER_STATUS_FLAG.All(c => c == 'N' || c == 'U' || c == 'D'))
                        {
                            currentErrors.Add("'Feeder Status Flag' must be 'N' = New, U = Update, D = Delete");
                        }
                    }
                    else
                    {
                        currentErrors.Add("'Feeder MERC flag' cannot contain digits");
                    }
                }

                string requestId = masterDetails.REQUEST_ID; // Replace with actual request ID if available

                if (currentErrors.Count > 0)
                {
                    responseList.Add(new ResponseArray1
                    {
                        REQUEST_ID = requestId,
                        STATUS = "FAILED",
                        DESCRIPTION = string.Join("; ", currentErrors)
                    });
                    isValid = false;
                }
                //else
                //{
                //    //responseList.Add(new ResponseArray1
                //    //{
                //    //    REQUEST_ID = requestId,
                //    //    STATUS = "SUCCESS",
                //    //    DESCRIPTION = $"Request Id: {masterDetails.Request_Id}, Feeder Code: {masterDetails.FEEDER_CODE}"
                //    //});
                //}
            }

            bool allSuccess = responseList.All(r => r.STATUS == "SUCCESS");
            return (allSuccess, responseList);
        }
        protected override List<ResponseArray1> AddNewRequest_DTCmaster(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            DTCmaster_msedcl[] masterDetailsArray = parameters["Entity"] as DTCmaster_msedcl[];
            List<ResponseArray1> responses = new List<ResponseArray1>();
            foreach (var masterDetails in masterDetailsArray)
            {
                try
                {
                    //string response = repository.DTCmaster(masterDetails, Context.TenantID, Context.UserID);
                    //responses.Add(new ResponseArray1
                    //{
                    //    REQUEST_ID = masterDetails.REQUEST_ID.ToString(),  // Generate a new request ID for each request
                    //    STATUS = "SUCCESS",
                    //    DESCRIPTION = response
                    //});
                    string response = repository.DTCmaster(masterDetails, Context.TenantID, Context.UserID);
                    int responseId = ExtractIdFromResponse(response);
                    if (responseId != 0)
                    {
                        responses.Add(new ResponseArray1
                        {
                            REQUEST_ID = masterDetails.REQUEST_ID.ToString(),
                            STATUS = "SUCCESS",
                            DESCRIPTION = response
                        });
                    }
                    else
                    {
                        responses.Add(new ResponseArray1
                        {
                            REQUEST_ID = masterDetails.REQUEST_ID.ToString(),
                            STATUS = "FAILED",
                            DESCRIPTION = response + " No Record Found"
                        });
                    }
                }
                catch (Exception ex)
                {
                    string truncatedMessage = ex.Message.Length > 54 ? ex.Message.Substring(0, 54) : ex.Message;

                    responses.Add(new ResponseArray1
                    {
                        REQUEST_ID = masterDetails.REQUEST_ID.ToString(),
                        STATUS = "FAILED",
                        DESCRIPTION = truncatedMessage
                    });
                }
            }
            return responses;
        }
        public int ExtractIdFromResponse(string response)
        {
            string[] parts = response.Split(',');
            foreach (var part in parts)
            {
                if (part.Trim().StartsWith("ID:"))
                {
                    string idString = part.Trim().Substring(3).Trim();
                    if (int.TryParse(idString, out int id))
                    {
                        return id;
                    }
                }
            }
            return 0;
        }
        protected override List<ResponseArray1> AddNewRequest_Feedermaster(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            FeederMaster_msedcl[] masterDetailsArray = parameters["Entity"] as FeederMaster_msedcl[];
            List<ResponseArray1> responses = new List<ResponseArray1>();
            foreach (var masterDetails in masterDetailsArray)
            {
                try
                {
                    string response = repository.Feedermaster(masterDetails, Context.TenantID, Context.UserID);
                    int responseId = ExtractIdFromResponse(response);
                    if (responseId != 0)
                    {
                        responses.Add(new ResponseArray1
                        {
                            REQUEST_ID = masterDetails.REQUEST_ID.ToString(),  // Generate a new request ID for each request
                            STATUS = "SUCCESS",
                            DESCRIPTION = response
                        });
                    }
                    else
                    {
                        responses.Add(new ResponseArray1
                        {
                            REQUEST_ID = masterDetails.REQUEST_ID.ToString(),
                            STATUS = "FAILED",
                            DESCRIPTION = response + " No Record Found"
                        });
                    }
                }
                catch (Exception ex)
                {
                    string truncatedMessage = ex.Message.Length > 54 ? ex.Message.Substring(0, 54) : ex.Message;

                    responses.Add(new ResponseArray1
                    {
                        REQUEST_ID = masterDetails.REQUEST_ID.ToString(),
                        STATUS = "FAILED",
                        DESCRIPTION = truncatedMessage
                    });
                }
            }
            return responses;
        }
        //AddNewRequest_Substationmaster
        protected override List<ResponseArray1> AddNewRequest_Substationmaster(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            SubstationMaster_msedcl[] masterDetailsArray = parameters["Entity"] as SubstationMaster_msedcl[];
            List<ResponseArray1> responses = new List<ResponseArray1>();
            foreach (var masterDetails in masterDetailsArray)
            {
                try
                {
                    string response = repository.Substationmaster(masterDetails, Context.TenantID, Context.UserID);
                    //responses.Add(new ResponseArray1
                    //{
                    //    REQUEST_ID = masterDetails.REQUEST_ID.ToString(),  // Generate a new request ID for each request
                    //    STATUS = "SUCCESS",
                    //    DESCRIPTION = response
                    //});
                    int responseId = ExtractIdFromResponse(response);
                    if (responseId != 0)
                    {
                        responses.Add(new ResponseArray1
                        {
                            REQUEST_ID = masterDetails.REQUEST_ID.ToString(),
                            STATUS = "SUCCESS",
                            DESCRIPTION = response
                        });
                    }
                    else
                    {
                        responses.Add(new ResponseArray1
                        {
                            REQUEST_ID = masterDetails.REQUEST_ID.ToString(),
                            STATUS = "FAILED",
                            DESCRIPTION = response + " No Record Found"
                        });
                    }
                }

                catch (Exception ex)
                {
                    string truncatedMessage = ex.Message.Length > 54 ? ex.Message.Substring(0, 54) : ex.Message;

                    responses.Add(new ResponseArray1
                    {
                        REQUEST_ID = masterDetails.REQUEST_ID.ToString(),
                        STATUS = "FAILED",
                        DESCRIPTION = truncatedMessage
                    });
                }
            }
            return responses;
        }
        protected override (bool, List<ResponseArray1>) MSEDCL_Substation_ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            List<ResponseArray1> responseList = new List<ResponseArray1>();
            SubstationMaster_msedcl[] masterDetailsArray = parameters["Entity"] as SubstationMaster_msedcl[];

            foreach (var masterDetails in masterDetailsArray)
            {
                bool isValid = true;
                List<string> currentErrors = new List<string>();

                bool isStatusFlagString = masterDetails.STATUS_FLAG != null && masterDetails.STATUS_FLAG.All(char.IsDigit);

                var propertyErrorMap = new Dictionary<string, string>
                {
                    { nameof(masterDetails.BU), "'BU' is required" },
                    { nameof(masterDetails.SUBSTATION_CODE), "'Substation code' is required" },
                    { nameof(masterDetails.SUBSTATION_NAME), "'Substation name' is required" },
                    { nameof(masterDetails.STATUS_FLAG), "'Status flag' is required" },
                };

                foreach (var property in propertyErrorMap)
                {
                    var propertyValue = masterDetails.GetType().GetProperty(property.Key).GetValue(masterDetails, null) as string;
                    if (string.IsNullOrWhiteSpace(propertyValue) || propertyValue == null)
                    {
                        currentErrors.Add(property.Value);
                    }
                }

                if (currentErrors.Count == 0)
                {
                    if (masterDetails.BU.Length > 4)
                    {
                        currentErrors.Add("BU cannot exceed 4 digits, Please enter up to 4 digits only.");
                    }
                    if (masterDetails.SUBSTATION_CODE.Length > 6)
                    {
                        currentErrors.Add("Substation code cannot exceed 6 digits, Please enter up to 6 digits only.");
                    }
                    if (!isStatusFlagString)
                    {
                        if (masterDetails.STATUS_FLAG.Length > 1)
                        {
                            currentErrors.Add("Status flag cannot be greater than 1 character");
                        }
                        if (!masterDetails.STATUS_FLAG.All(c => c == 'N' || c == 'U' || c == 'D'))
                        {
                            currentErrors.Add("'Feeder Status Flag' must be 'N' = New, U = Update, D = Delete");
                        }
                    }
                    else
                    {
                        currentErrors.Add("Status flag cannot contain digits");
                    }
                }

                string requestId = masterDetails.REQUEST_ID; // Replace with actual request ID if available

                if (currentErrors.Count > 0)
                {
                    responseList.Add(new ResponseArray1
                    {
                        REQUEST_ID = requestId,
                        STATUS = "FAILED",
                        DESCRIPTION = string.Join("; ", currentErrors)
                    });
                    isValid = false;
                }
                else
                {
                    // You can add a success response if needed.
                    // responseList.Add(new ResponseArray1
                    // {
                    //     REQUEST_ID = requestId,
                    //     STATUS = "SUCCESS",
                    //     DESCRIPTION = $"Request Id: {masterDetails.Request_Id}, Substation Code: {masterDetails.SUBSTATION_CODE}"
                    // });
                }
            }

            bool allSuccess = responseList.All(r => r.STATUS == "SUCCESS");
            // Convert keys to uppercase
            //var responseListUpperCase = responseList.Select(r => ConvertKeysToUpperCase(r)).ToList();

            return (allSuccess, responseList);
        }
        #endregion Add

        #region Delete
        protected override (bool, string) DeleteAssociation(Dictionary<string, object> parameters, string operationName)
        {
            MeterInstallation meterDetails = parameters["Entity"] as MeterInstallation;
            try
            {
                var result = repository.DeleteMeterInstallationAsync(meterDetails, operationName);
                if (result != null)
                {
                    dynamic response = JsonConvert.DeserializeObject(result.ToString());
                    if (response != null && response.message == "success")
                        return (true, "success");
                    else
                        return (false, response.message);
                }

                //SyncServices.ProcessMeterRemoveDataAsync(meterDetails.MeterNumber);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Meter Remove API call failed: {ex.Message}");
            }
            return (false, "");
        }
        #endregion Delete

        #region Utility
        public void ProcessRetryWithValidation(string changeType, string targetUrl, string authType, string authValue, Func<string, HttpRequestMessage> requestBuilder = null, int? syncCount = 5)
        {
            // Validate mandatory input
            if (string.IsNullOrWhiteSpace(changeType))
                throw new ArgumentException("ChangeType is required.", nameof(changeType));

            // Validate allowed change types
            if (!allowedChangeTypes.Contains(changeType, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException($"Invalid ChangeType '{changeType}'. Allowed types are: {string.Join(", ", allowedChangeTypes)}.");


            // Call retry with flexible authentication
            repository.RetryFailedRecords(changeType, targetUrl, authType, authValue, requestBuilder, syncCount);

            // Retry failed NSC communication log generation for top 5 error records,
            // execute fn_generate_nsc_communicationlog() meter-wise, and update
            // nsc_cases_failed_logs.Status and MessageError based on returned AppId.
            try
            {
                ProcessNSCFailedCases();
            }
            catch (Exception ex)
            {
                Console.WriteLine("NSC Failed Case Processing Error : " + ex.Message);
            }
        }
        public void ProcessNSCFailedCases()
        {
            try
            {
                DataTable dtMeters = repository.GetNSCFailedMeters();

                if (dtMeters == null || dtMeters.Rows.Count == 0)
                    return;

                foreach (DataRow row in dtMeters.Rows)
                {
                    string meterNumber = Convert.ToString(row["meterno"]);

                    try
                    {
                        NSCCommunicationResponse response =
                            repository.GenerateNSCCommunicationLog(meterNumber);

                        repository.UpdateNSCFailedLog(
                            response.AppId,
                            response.Status,
                            response.Message);
                    }
                    catch (Exception ex)
                    {
                        repository.UpdateNSCFailedLogByMeter(
                            meterNumber,
                            "FAILED",
                            ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("ProcessNSCFailedCases Error : " + ex.Message);
            }
        }
        #endregion

        #region watsuppIntegration

        public async Task<(bool IsSuccess, string Message, string ErrorDetails)> whatsupService(WhatsAppPayload payload)
        {
            string jsonPayload = System.Text.Json.JsonSerializer.Serialize(payload);
            try
            {
                string username = _config["WhatsAppIntegration:Username"];
                string password = _config["WhatsAppIntegration:Password"];
                string receiverUrl = _config["WhatsAppIntegration:ReceiverUrl"];
                using var httpClient = new HttpClient();

                httpClient.DefaultRequestHeaders.Add("user", username);
                httpClient.DefaultRequestHeaders.Add("pass", password);

                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync(receiverUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    await repository.WhatSuppRepositoryAsync(jsonPayload, "Payload forwarded successfully.");
                    return (true, "Payload forwarded successfully.", null);
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    await repository.WhatSuppRepositoryAsync(jsonPayload, error);
                    return (false, "Error forwarding payload", error);
                }
            }
            catch (Exception ex)
            {
                await repository.WhatSuppRepositoryAsync(jsonPayload, $"Exception: {ex.Message} | StackTrace: {ex.StackTrace}");
                return (false, "Exception occurred while forwarding payload", ex.ToString());
            }
        }

        //public async Task<(bool IsSuccess, string Message, string ErrorDetails)> whatsupService(WhatsAppPayload payload)
        //{
        //    string jsonPayload = System.Text.Json.JsonSerializer.Serialize(payload);
        //    try
        //    {
        //        string username = _config["WhatsAppIntegration:Username"];
        //        string password = _config["WhatsAppIntegration:Password"];
        //        string receiverUrl = _config["WhatsAppIntegration:ReceiverUrl"];
        //        var byteArray = Encoding.UTF8.GetBytes($"{username}:{password}");
        //        var authToken = Convert.ToBase64String(byteArray);
        //        using var httpClient = new HttpClient();
        //        httpClient.DefaultRequestHeaders.Authorization =
        //            new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", authToken);
        //        var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
        //        var response = await httpClient.PostAsync(receiverUrl, content);
        //        if (response.IsSuccessStatusCode)
        //        {
        //            await repository.WhatSuppRepositoryAsync(jsonPayload, "Payload forwarded successfully.");
        //            return (true, "Payload forwarded successfully.", null);
        //        }
        //        else
        //        {
        //            var error = await response.Content.ReadAsStringAsync();
        //            await repository.WhatSuppRepositoryAsync(jsonPayload, error);
        //            return (false, "Error forwarding payload", error);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        await repository.WhatSuppRepositoryAsync(jsonPayload, $"Exception: {ex.Message} | StackTrace: {ex.StackTrace}");
        //        return (false, "Exception occurred while forwarding payload", ex.ToString());
        //    }
        //}
        #endregion
        #region Sync/ReSync
        public bool MeterSync(Dictionary<string, object> parameters, string operationName = null)
        {
            bool result = false;
            MeterSync metersyncDetails = parameters["Entity"] as MeterSync;
            result = repository.MeterSync(metersyncDetails.ConsumerNumber, metersyncDetails.MeterNumber, metersyncDetails.SyncDate, metersyncDetails.Remarks);
            return result;
        }
        public bool MeterResync(Dictionary<string, object> parameters, string operationName = null)
        {
            bool result = false;
            MeterResync meterresyncDetails = parameters["Entity"] as MeterResync;
            result = repository.MeterResync(meterresyncDetails.ConsumerNumber, meterresyncDetails.MeterNumber);
            return result;
        }
        #endregion
        protected override bool ValidateUpdateResourceRequest(Dictionary<string, Object> parameters, string operationName)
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
            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }
            return isValidRequest;
        }
        protected override object UpdateResourceObject(Dictionary<String, Object> parameters, string operationName)
        {
            MeterInstallation installationDetails = parameters["Entity"] as MeterInstallation;

            if (installationDetails.MeterImages != null && installationDetails.MeterImages.Count > 0)
            {
                List<UploadedFileWithUpdatedFileName> uploadedFiles = null;

                foreach (var image in installationDetails.MeterImages)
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
                            meterimage.UpdatedFileName = $"{Path.GetFileNameWithoutExtension(meterimage.FileName)}_{image.Key}_{installationDetails.MeterNumber}_{installationDetails.InstallationDate?.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)}{Path.GetExtension(meterimage.FileName)}";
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

                fileService.SaveFilesNew(uploadedFiles);
            }

            if (installationDetails.MeterVideo != null && installationDetails.MeterVideo.FileName != null)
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
                    if (video.FilePath.ToLower().StartsWith("http://") || video.FilePath.ToLower().StartsWith("https://"))
                    {
                        installationDetails.MeterVideo = fileService.SaveFile(video);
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

                fileService.SaveFilesNew(uploadedFiles);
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
            ResponseJObject updateResponse = null;
            bool updated = false;
            var updateResult = repository.UpdateObject(installationDetails, Context.TenantID, Context.UserID);
            if (updateResult != null)
            {
                updateResponse =
   System.Text.Json.JsonSerializer.Deserialize<ResponseJObject>(
       updateResult.ToString(),
       new JsonSerializerOptions
       {
           PropertyNameCaseInsensitive = true
       });

                if (updateResponse != null &&
             updateResponse?.Status?.Equals("UPDATED", StringComparison.OrdinalIgnoreCase) == true)
                {
                    updated = true;
                }
            }
            if (updated)
            {
                try
                {
                    syncServicesMDM.ProcessMeterUpdateDataAsync(installationDetails.MeterNumber);
                }
                catch (Exception ex)
                {

                }
            }
            return updateResponse;
        }

        public async Task<object> UpdateMeterMode(List<UpdateMeterModeData> meters, string clientIp)
        {
            var result = await repository.InsertUpdateMeterMode(meters, clientIp);
            return result;
        }

        public async Task<List<CommunicationLog>> GetNSCFailedAsync(string Status, DateTime? fromDate, DateTime? toDate, string appid)
        {
            return await repository.GetNSCDetailsAsync(Status, fromDate, toDate, appid);
        }
        public async Task<List<CommunicationLog>> GetNSCFailedByAppIdAsync(List<string> statuses, string appId)
        {
            return await repository.GetNSCFailedByAppIdAsync(statuses, appId);
        }
        public async Task<List<NscIsEdit>> GetNscEditAsync()
        {
            return await repository.GetNSCIsEditAsync();
        }
        public async Task<string> GetMeterNumberByMtrNo(string consumNo)
        {
            return await repository.GetMeterNumberByMtrNo(consumNo);
        }

        public async Task<MeterInstallationStatusResult> GetInstallationStatusAsync(string lookupKey, string lookupValue)
        {
            return await repository.GetInstallationStatusAsync(lookupKey, lookupValue);
        }

        public async Task<List<NSCDashboardResponse>> GetNSCDashboardAsync(string fromdate, string todate, string hierarchy)
        {
            return await repository.GetNSCDashboardAsync(fromdate, todate, hierarchy);
        }
        public DataTable GetNSCDashboardDetailsAsync(RangeRequest request, string type, string p_offhierarchy, string p_offhierarchy_name)
        {
            return repository.GetNSCDashboardDetailsAsync(request, type, p_offhierarchy, p_offhierarchy_name);
        }
        public DataSet GetNSCDashboardDetailsByConsumerNOAsync(string type, string ConsumerNO)
        {
            return repository.GetNSCDashboardDetailsByConsumerNOAsync(type, ConsumerNO);
        }

        public List<NSCReportResponse> GetNSCDashboardDetailsAsync(
        DateTime fromDate,
        DateTime toDate,
        string zone,
        string circle,
        string division,
        string subdivision,
        int pageStart,
        int pageEnd)
        {
            return repository.GetNSCDashboardDetailsAsyncUp(
                fromDate,
                toDate,
                zone,
                circle,
                division,
                subdivision,
                pageStart,
                pageEnd);
        }

        public async Task<ExternalApiResponse> GetNSCDashboardAsyncL1l2(string gaaHierarchyType, string hierarchyCode, string dateFrom, string dateTo, string getData)
        {
            var payload = new NSCSummaryRequest
            {
                GaaHierarchyType = gaaHierarchyType,
                HierarchyCode = hierarchyCode,
                DateFrom = dateFrom,
                DateTo = dateTo,
                GetData = getData
            };

            return await GetL1L2CountAsync(payload); ;
        }


        public async Task<ExternalApiResponse> GetL1L2CountAsync(NSCSummaryRequest payload)
        {
            try
            {

                var url = $"{sysConfiguration.WFMBaseUrl}/api/v1/mdm-nsc-summary-dashboard";

                using var httpClient = new HttpClient();

                string jsonPayload =
                    JsonConvert.SerializeObject(payload);

                var content = new StringContent(
                    jsonPayload,
                    Encoding.UTF8,
                    "application/json");

                var response =
                    await httpClient.PostAsync(url, content);

                var responseContent =
                    await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return new ExternalApiResponse
                    {
                        Success = false,
                        Data = new ExternalApiData
                        {
                            Count = 0,
                            Data = new List<ExternalApiDetails>()
                        }
                    };
                }

                var apiResponse =
                    JsonConvert.DeserializeObject<ExternalApiResponse>(
                        responseContent);

                return apiResponse;
            }
            catch
            {
                return new ExternalApiResponse
                {
                    Success = false,
                    Data = new ExternalApiData
                    {
                        Count = 0,
                        Data = new List<ExternalApiDetails>()
                    }
                };
            }
        }

        
    }
}
