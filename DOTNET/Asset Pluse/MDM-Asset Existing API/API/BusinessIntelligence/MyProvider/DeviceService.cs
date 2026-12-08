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
using WS_NotificationService.Interfaces;
using WS_NotificationService.Data;
using System.Text.Json;
using System.Threading.Tasks;
using Providers.Common.DTO;
using Providers.Common.Data;

namespace BusinessIntelligence
{
    public class DeviceService : BaseApplicationService, IDeviceService
    {
        private readonly IMDMSyncServices SyncServices;
        private readonly IDeviceRepository _repository;
        private readonly IFileService fileService;

        public DeviceService(IDeviceRepository meterRepository, IMDMSyncServices mDMSyncServices, IFileService fileService, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            this.SyncServices = mDMSyncServices;
            this._repository = meterRepository;
            this.fileService = fileService;
        }

        public async Task<ApiResponses> InstallDeviceAsync(DeviceInstallationRequest request)
        {
            var validation = ValidateRequest(request);

            if (!validation.Success)
                return validation;

            var jsonResult = await _repository.InstallDeviceAsync(request);
            if (jsonResult != null)
            {
                var response = JsonSerializer.Deserialize<DeviceInstallationResponse>(
                                jsonResult.ToString(),
                                new JsonSerializerOptions
                                {
                                    PropertyNameCaseInsensitive = true
                                });
                if (response != null && response.Success)
                    return ApiResponses.SuccessResponse("Device installed successfully", jsonResult);
            }
            return ApiResponses.Failure("Device installation failed");
        }

        private static ApiResponses ValidateRequest(DeviceInstallationRequest request)
        {
            if (request == null)
            {
                return ApiResponses.Failure("Request is empty.");
            }
            if (request.InstallationType == InstallationType.Gateway)
            {
                if (string.IsNullOrWhiteSpace(request.DeviceDetails.GatewaySerialNumber))
                    return ApiResponses.Failure("GatewaySerialNumber is required for Gateway installation.");
            }

            if (request.InstallationType == InstallationType.SmartNIC)
            {
                if (string.IsNullOrWhiteSpace(request.DeviceDetails.ConsumerNumber))
                    return ApiResponses.Failure("ConsumerNumber is required for SmartNIC.");

                if (string.IsNullOrWhiteSpace(request.DeviceDetails.MeterSerialNumber))
                    return ApiResponses.Failure("MeterSerialNumber is required for SmartNIC.");

                if (string.IsNullOrWhiteSpace(request.DeviceDetails.NicCardImei))
                    return ApiResponses.Failure("NicCardImei is required for SmartNIC.");

                if (request.Location == null)
                    return ApiResponses.Failure("Location is required for SmartNIC installation.");
            }

            return ApiResponses.SuccessResponse("Validation passed");
        }

        public DataTable TotalGateway()
        {
            DataTable result = new DataTable();
            result = _repository.TotalGateway();
            return result;
        }
        public DataTable TotalNSC()
        {
            DataTable result = new DataTable();
            result = _repository.TotalNSC();
            return result;
        }
        public DataTable TotalNSCJhatpat()
        {
            DataTable result = new DataTable();
            result = _repository.TotalNSCJhatpat();
            return result;
        }
        public DataTable TotalNSCTOWFM()
        {
            DataTable result = new DataTable();
            result = _repository.TotalNSCTOWFM();
            return result;
        }

        
        public DataTable TotalInitialMaster()
        {
            DataTable result = new DataTable();
            result = _repository.TotalInitialMaster();
            return result;
        }
        public DataTable TotalInitialMasterSMTOSM()
        {
            DataTable result = new DataTable();
            result = _repository.TotalInitialMasterSMTOSM();
            return result;
        }
        

        public DataTable TotalMI()
        {
            DataTable result = new DataTable();
            result = _repository.TotalMI();
            return result;
        }
        public DataTable TotalInitialMasterSync()
        {
            DataTable result = new DataTable();
            result = _repository.TotalInitialMasterSync();
            return result;
        }
        
        public DataTable GetGatewayList(string deviceType, string fromDate)
        {
            DataTable result = new DataTable();
            result = _repository.GetGatewayList(deviceType,fromDate);
            return result;
        }

        public DataTable GetNSCList(string deviceType)
        {
            DataTable result = new DataTable();
            result = _repository.GetNSCList(deviceType);
            return result;
        }
        public DataTable GetMIList(string deviceType)
        {
            DataTable result = new DataTable();
            result = _repository.GetMIList(deviceType);
            return result;
        }
        public DataTable GetInitialMasterSyncList(string deviceType)
        {
            DataTable result = new DataTable();
            result = _repository.GetInitialMasterSyncList(deviceType);
            return result;
        }
        
        public DataTable GetMCOList(string deviceType)
        {
            DataTable result = new DataTable();
            result = _repository.GetMCOList(deviceType);
            return result;
        }    
        public DataTable DownloadGatewayList()
        {
            DataTable result = new DataTable();
            result = _repository.DownloadGatewayList();
            return result;
        }
        public DeviceInstallationRequest MapDeviceInstallationRequest(DeviceInstallationRequestDto req)
        {
            var officeParts = (req.OfficeHierarchy ?? "").Split('/');
            var networkParts = (req.NetworkHierarchy ?? "").Split('/');

            var location = new LocationHierarchy
            {
                OfficeHierarchy = req.OfficeHierarchy,
                NetworkHierarchy = req.NetworkHierarchy,
                ZoneCode = GetPart(officeParts, 0),
                CircleCode = GetPart(officeParts, 1),
                DivisionCode = GetPart(officeParts, 2),
                SubDivisionCode = GetPart(officeParts, 3),

                SubstationCode = GetPart(networkParts, 0),
                FeederCode = GetPart(networkParts, 1),
                DtCode = GetPart(networkParts, 2)
            };

            var result = new DeviceInstallationRequest
            {
                Timestamp = DateTime.UtcNow,
                Id = Guid.NewGuid(),

                //InstallationType = Enum.Parse<InstallationType>(req.InstallationType, true),
                InstallationType = req.InstallationType,

                InstallationDateTime = req.InstallationDateTime,
                Latitude = req.Latitude,
                Longitude = req.Longitude,

                Location = location,

                DeviceDetails = new DeviceDetails
                {
                    GatewaySerialNumber = req.GatewaySerialNumber,
                    MeterSerialNumber = req.NewMeterSerialNumber,
                    ConsumerNumber = req.ConsumerNumber,
                    NicCardImei = req.NewNICCardIMEINo
                }
            };

            return result;
        }

        private string GetPart(string[] parts, int index)
        {
            return parts.Length > index ? parts[index] : null;
        }
    }
}
