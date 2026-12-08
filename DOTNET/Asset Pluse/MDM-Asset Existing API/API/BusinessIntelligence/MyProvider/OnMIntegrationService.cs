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
using System.Threading;

namespace BusinessIntelligence
{
    public class OnMIntegrationService : BaseApplicationService, IOnMIntegrationService
    {
        private readonly IOnMRepository _onMRepository;
        private readonly IFileService fileService;

        public OnMIntegrationService(IOnMRepository onMRepository, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            this._onMRepository = onMRepository;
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

        public async Task<ApiResponses> ProcessPartialOnMAsync(JsonElement request, CancellationToken cancellationToken)
        {
            //var validation = ValidateRequest(request);

            //if (!validation.Success)
            //    return validation;

            var jsonResult = await _onMRepository.ProcessPartialOnMAsync(request, cancellationToken);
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
    }
}
