
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.Mapper;
using BusinessIntelligence.MSEDCL;
using BusinessIntelligence.MSEDCL.Data.Response;
using BusinessIntelligence.MyProvider;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.MyProvider.Data.Assets;
using BusinessIntelligence.MyProvider.Data.Assets.Model;
using BusinessIntelligence.SPM;
using BusinessIntelligence.SPM.Data;
using BusinessIntelligence.SPM.Data.Request;
using BusinessIntelligence.SPM.Data.Response;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Integration;
using Genus.IoT.Essentials.Prepayment;
using Genus.IoT.Essentials.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using OfficeOpenXml.FormulaParsing.LexicalAnalysis;
using Providers.Repository;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using Providers.Utility;
using Quartz.Logging;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.CompilerServices;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Transactions;
using static BusinessIntelligence.MyProvider.Data.Assets.Model.ResourceResponse;

namespace BusinessIntelligence
{
    public class InitialMasterService : BaseApplicationService, IInitialMasterService
    {
        private readonly IMDMSyncServices syncServicesMDM;
        private readonly IInitialMasterRepository repository;
        private readonly IFileService fileService;
        private readonly SysConfiguration sysConfiguration;
        private readonly IConsumerManagementService consumerManagementService;
        private readonly ISPMService sPMService;
        private readonly IMSEDCLService iMSEDCLService;
        private readonly IBulkImportService bulkImportService;
        private readonly RestClientHelper restClientHelper;
        private readonly IConfiguration _configuration;
        private readonly IMeterInstallationMapper _mapper;
        private readonly IHttpClientFactory _httpClientFactory;
        //private object configuration;

        public InitialMasterService(IHttpClientFactory httpClientFactory,  IInitialMasterRepository initialMasterRepository, IMDMSyncServices mDMSyncServices, IFileService fileService, IConsumerManagementService consumerManagementService, IOptions<SysConfiguration> sysConfiguration, ApplicationUser user, IConfiguration configuration, ISPMService sPMService, IBulkImportService bulkImportService, IMSEDCLService iMSEDCLService, RestClientHelper restClientHelper, IMeterInstallationMapper mapper) : base(user, configuration)
        {
            this.syncServicesMDM = mDMSyncServices;
            this.repository = initialMasterRepository;
            this.fileService = fileService;
            this.sPMService = sPMService;
            this.sysConfiguration = sysConfiguration.Value;
            this.consumerManagementService = consumerManagementService;
            this.bulkImportService = bulkImportService;
            this.iMSEDCLService = iMSEDCLService;
            this.restClientHelper = restClientHelper;
            this._configuration = configuration;
            this._mapper = mapper;
            this._httpClientFactory = httpClientFactory;

        }
        public bool IsAllowedAMISPCode(string amispCode)
        {
            var allowedCodes = new List<string> { "DV02", "KE01", "PU03" };
            return allowedCodes.Contains(amispCode);
        }
        public bool IsAllowedAMISPCodeVersion_1_4(string amispCode)
        {
            var allowedCodes = new List<string> { "JBVNL" };
            return allowedCodes.Contains(amispCode);
        }
        #region Add
        public bool ValidateInitialMaster(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();
            //bool? isMeterSrnoValidation = _configuration.GetValue<bool?>("JPDCL:IsMeterSrnoValidation") == null ? true : _configuration.GetValue<bool?>("JPDCL:IsMeterSrnoValidation");
            InitialMasterSync installationDetails = parameters["Entity"] as InitialMasterSync;

            if (string.IsNullOrWhiteSpace(installationDetails.AccountId))
            {
                errors.Add("'Account ID' is required");
            }

            if (string.IsNullOrWhiteSpace(installationDetails.ConsumerName))
            {
                errors.Add("'Customer Name' is required");
            }
            // Make Address1 is optional for UPPCL
            //if (string.IsNullOrWhiteSpace(installationDetails.Address1))
            //{
            //    errors.Add("'Address1' is required");
            //}
            if (string.IsNullOrWhiteSpace(installationDetails.BadgeNumber))
            {
                errors.Add("'Badge Number' is required");
            }
            //if (string.IsNullOrWhiteSpace(installationDetails.MobileNumber.ToString()))
            //{
            //    errors.Add("'Mobile Number' is required");
            //}
            if (string.IsNullOrWhiteSpace(installationDetails.SupplyTypecode))
            {
                errors.Add("'Supply Type Code' is required");
            }

            //only when isMeterSrnoValidation is true
            //if (isMeterSrnoValidation == true)
            //{
            if (string.IsNullOrWhiteSpace(installationDetails.MeterSrno))
            {
                errors.Add("'Meter Srno' is required");
            }
            //}

            if (string.IsNullOrWhiteSpace(installationDetails.SanctionedLoad.ToString()) && installationDetails.SanctionedLoad <= 0)
            {
                errors.Add("'Sanctioned Load' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.ConnectionStatus))
            {
                errors.Add("'Connection Status' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.PrepaidPostpaidflag))
            {
                errors.Add("'Prepaid Postpaid flag' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.ShuntCapacitorflag))
            {
                errors.Add("'Shunt Capacitor flag' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.MultiplyingFactor.ToString()))
            {
                errors.Add("'Multiplying Factor' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.MeterMake))
            {
                errors.Add("'Meter Make' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.MeterType))
            {
                errors.Add("'Meter Type' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.NetMeterflag))
            {
                errors.Add("'Net Meter flag' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.Meterstatus))
            {
                errors.Add("'Meter Status' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.EdApplicable))
            {
                errors.Add("'EdApplicable' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.DivisionCode))
            {
                errors.Add("'Division Code' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.SubDivCode))
            {
                errors.Add("'SubDiv Code' is required");
            }
            //if (errors.Count > 0)
            //{
            //    throw ServiceValidationException.GetInstance(null, new[]
            //    {
            //    $"RequestId: {installationDetails.RequestId}",
            //    $"MeterNo: {installationDetails.MeterSrno}",
            //    "ResponseCode: MDMERR-003",
            //    $"ResponseMsg: Validation error: {string.Join(", ", errors)}"
            //    }, operationName);
            //}
            if (errors.Count > 0)
            {
                parameters["ValidationError"] = $"Validation error: {string.Join(", ", errors)}";
                return false;
            }
            return isValidRequest;
        }

        public bool ValidateConversionDetails(string operationName, Dictionary<string, object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            ConversionDetails conversionDetails = parameters["Entity"] as ConversionDetails;

            if (string.IsNullOrWhiteSpace(conversionDetails.AccountNo))
            {
                errors.Add("'Account No' is required");
            }
            if (string.IsNullOrWhiteSpace(conversionDetails.MeterNumber))
            {
                errors.Add("'Meter Number' is required");
            }
            if (conversionDetails.ConversionDate == default)
            {
                errors.Add("'Conversion Date' is required and must be in yyyy-MM-ddTHH:mm:ss format");
            }
            if (string.IsNullOrWhiteSpace(conversionDetails.PostpaidPrepaidFlag))
            {
                errors.Add("'Postpaid Prepaid Flag' is required");
            }
            if (string.IsNullOrWhiteSpace(conversionDetails.TransactionId))
            {
                errors.Add("'Transaction ID' is required");
            }
            if (conversionDetails.AccountNo.Length > 10)
            {
                errors.Add("'Account No' must not exceed 10 characters");
            }
            if (conversionDetails.MeterNumber.Length > 16)
            {
                errors.Add("'Meter Number' must not exceed 16 characters");
            }
            if (conversionDetails.TransactionId.Length > 20)
            {
                errors.Add("'Transaction ID' must not exceed 20 characters");
            }
            if (!string.IsNullOrWhiteSpace(conversionDetails.Param1) && conversionDetails.Param1.Length > 30)
            {
                errors.Add("'Param1' must not exceed 30 characters");
            }
            if (!string.IsNullOrWhiteSpace(conversionDetails.Param2) && conversionDetails.Param2.Length > 30)
            {
                errors.Add("'Param2' must not exceed 30 characters");
            }
            if (!string.IsNullOrWhiteSpace(conversionDetails.PostpaidPrepaidFlag) &&
                !(conversionDetails.PostpaidPrepaidFlag == "1" || conversionDetails.PostpaidPrepaidFlag == "2"))
            {
                errors.Add("'Postpaid Prepaid Flag' must be either '1' (Prepaid) or '2' (Postpaid)");
            }

            if (errors.Count > 0)
            {
                parameters["ValidationError"] = $"Validation error: {string.Join(", ", errors)}";
                return false;
            }
            return isValidRequest;
        }

        public bool ValidateInitialMasterSMToSM(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            InitialMasterSyncSM installationDetails = parameters["Entity"] as InitialMasterSyncSM;

            if (string.IsNullOrWhiteSpace(installationDetails.AccountId))
            {
                errors.Add("'Account ID' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.ChangeDate.ToString()))
            {
                errors.Add("'Change Date' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.ChangeReason))
            {
                errors.Add("'Change Reason' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.MeteringMode))
            {
                errors.Add("'Metering Mode' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.RatingOfNewMeter))
            {
                errors.Add("'Rating Of New Meter' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.NewMeterManufacturer))
            {
                errors.Add("'New Meter Manufacturer' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.NewMeterType))
            {
                errors.Add("'New Meter Type' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.NewMeterBadgeNumber))
            {
                errors.Add("'New Meter BadgeNumber' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.NewMtrMF.ToString()))
            {
                errors.Add("'New Meter MF' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.NewMtrNumber.ToString()))
            {
                errors.Add("'New Meter Number' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.NewMtrReadingDate.ToString()))
            {
                errors.Add("'New Meter Reading Date' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.OldMtrNumber.ToString()))
            {
                errors.Add("'Old Meter Number' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.OldMtrRdgDate.ToString()))
            {
                errors.Add("'Old Meter Replacement Date' is required");
            }
            if (string.IsNullOrWhiteSpace(installationDetails.Param1))
            {
                errors.Add("'RequestId' is required");
            }
            //if (errors.Count > 0)
            //{
            //    throw ServiceValidationException.GetInstance(null, new[]
            //    {
            //    $"RequestId: {installationDetails.RequestId}",
            //    $"MeterNo: {installationDetails.MeterSrno}",
            //    "ResponseCode: MDMERR-003",
            //    $"ResponseMsg: Validation error: {string.Join(", ", errors)}"
            //    }, operationName);
            //}
            if (errors.Count > 0)
            {
                parameters["ValidationError"] = $"Validation error: {string.Join(", ", errors)}";
                return false;
            }
            return isValidRequest;
        }

        public bool ValidateInitialMasterRJ(string operationName, Dictionary<string, object> parameters)
        {
            if (!parameters.ContainsKey("Entity") || !(parameters["Entity"] is InitialMasterSync_RJ installationDetails))
            {
                parameters["ValidationError"] = "Validation error: Missing or incorrect Entity parameter.";
                return false;
            }

            var errors = new List<string>();

            // KNO
            if (string.IsNullOrWhiteSpace(installationDetails.KNO) || installationDetails.KNO.Length > 20)
                errors.Add("'KNO' is required and must be greater than 0.");

            // SDOCODE must be > 0
            if (string.IsNullOrWhiteSpace(installationDetails.SDOCODE) || installationDetails.SDOCODE.Length > 200)
                errors.Add("'SDOCODE' is required and must be greater than 0.");

            // Name
            if (string.IsNullOrWhiteSpace(installationDetails.Name) || installationDetails.Name.Length > 200)
                errors.Add("'Name' is required and must be at most 200 characters.");

            // ACCNO
            if (string.IsNullOrWhiteSpace(installationDetails.ACCNO) || installationDetails.ACCNO.Length > 8)
                errors.Add("'ACCNO' is required and must be at most 8 characters.");

            // Address
            if (string.IsNullOrWhiteSpace(installationDetails.Address) || installationDetails.Address.Length > 400)
                errors.Add("'Address' is required and must be at most 400 characters.");

            // EmailID optional
            if (!string.IsNullOrEmpty(installationDetails.EmailID) && installationDetails.EmailID.Length > 50)
                errors.Add("'EmailID' must be at most 50 characters.");

            // MobileNo optional
            if (string.IsNullOrWhiteSpace(installationDetails.MobileNo) || installationDetails.MobileNo.Length > 10)
                errors.Add("'MobileNo' must not be greater than 10.");

            // TariffCode
            if (string.IsNullOrWhiteSpace(installationDetails.TariffCode) || installationDetails.TariffCode.Length > 6)
                errors.Add("'TariffCode' is required and must be at most 6 characters.");

            // Connection_Category
            if (string.IsNullOrWhiteSpace(installationDetails.Connection_Category) || installationDetails.Connection_Category.Length > 50)
                errors.Add("'Connection_Category' is required and must be at most 50 characters.");

            // ConsumerStatus
            if (string.IsNullOrWhiteSpace(installationDetails.ConsumerStatus) || installationDetails.ConsumerStatus.Length > 4)
                errors.Add("'ConsumerStatus' is required and must be at most 4 characters.");

            // CONLOAD
            if (installationDetails.CONLOAD <= 0)
                errors.Add("'CONLOAD' is required and must be greater than 0.");

            // SANLOAD
            //if (installationDetails.SANLOAD <= 0)
            //    errors.Add("'SANLOAD' is required and must be greater than 0.");

            if (installationDetails.SANLOAD == null)
                errors.Add("'SANLOAD' is required and cannot be null.");

            // DTCCODE
            if (string.IsNullOrWhiteSpace(installationDetails.DTCCODE) || installationDetails.DTCCODE.Length > 20)
                errors.Add("'DTCCODE' is required and must be greater than 0.");

            // XIKVACODE
            if (installationDetails.XIKVACODE <= 0)
                errors.Add("'XIKVACODE' is required and must be greater than 0.");

            // SUBSTATIONCODE
            if (string.IsNullOrWhiteSpace(installationDetails.SUBSTATIONCODE) || installationDetails.SUBSTATIONCODE.Length > 20)
                errors.Add("'SUBSTATIONCODE' is required and must be greater than 0.");

            // KWORHP
            if (string.IsNullOrWhiteSpace(installationDetails.KWORHP) || installationDetails.KWORHP.Length > 2)
                errors.Add("'KWORHP' is required and must be at most 2 characters.");

            // PHASE
            if (string.IsNullOrWhiteSpace(installationDetails.PHASE) || installationDetails.PHASE.Length > 15)
                errors.Add("'PHASE' is required and must be at most 15 characters.");

            // METERNO
            if (string.IsNullOrWhiteSpace(installationDetails.METERNO) || installationDetails.METERNO.Length > 20)
                errors.Add("'METERNO' is required and must be at most 20 characters.");

            // METERMAKE
            if (string.IsNullOrWhiteSpace(installationDetails.METERMAKE) || installationDetails.METERMAKE.Length > 10)
                errors.Add("'METERMAKE' is required and must be at most 10 characters.");

            // MTRSTATUS
            if (string.IsNullOrWhiteSpace(installationDetails.MTRSTATUS) || installationDetails.MTRSTATUS.Length > 2)
                errors.Add("'MTRSTATUS' is required and must be at most 2 characters.");

            // INSTALLATION_DATE format dd-MM-yyyy
            if (!DateTime.TryParseExact(
                    installationDetails.INSTALLATION_DATE,
                    "dd-MM-yyyy",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out _))
            {
                errors.Add("'INSTALLATION_DATE' is required and must be in 'dd-MM-yyyy' format.");
            }

            // METERING_VOLTAGE
            if (installationDetails.METERING_VOLTAGE <= 0)
                errors.Add("'METERING_VOLTAGE' is required and must be greater than 0.");

            // SUPPLY_VOLTAGE
            if (string.IsNullOrWhiteSpace(installationDetails.SUPPLY_VOLTAGE))
                errors.Add("'SUPPLY_VOLTAGE' is required.");

            // CONTRACTDEMAND
            //if (installationDetails.CONTRACTDEMAND <= 0)
            //    errors.Add("'CONTRACTDEMAND' is required and must be greater than 0.");

            // MF
            if (installationDetails.MF <= 0)
                errors.Add("'MF' is required and must be greater than 0.");

            // TransactionID
            if (string.IsNullOrWhiteSpace(installationDetails.TransactionID))
                errors.Add("'TransactionID' is required.");

            // isSmartMeter
            if (string.IsNullOrWhiteSpace(installationDetails.isSmartMeter))
                errors.Add("'isSmartMeter' is required (YES/NO).");

            if (errors.Any())
            {
                parameters["ValidationError"] = $"Validation error: {string.Join("; ", errors)}";
                return false;
            }

            return true;
        }

        public (string requestId, string meterNo, string responseCode, string responseMsg) AddInitialMaster(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            // Validate request synchronously (unchanged)
            if (ValidateInitialMaster(operationName, parameters))
            {
                return AddInitialMasterCustomResponse(parameters["Entity"] as InitialMasterSync);
            }

            // If validation fails, return the error message from parameters
            string errorMsg = parameters.ContainsKey("ValidationError") ? parameters["ValidationError"].ToString() : "Service has encountered an error.";
            return ("", "", "MDMERR-003", errorMsg);
        }

        public async Task<(string requestId, string meterNo, string responseCode, string responseMsg)> AddInitialMasterAsync(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            // Validate request synchronously (unchanged)
            if (ValidateInitialMaster(operationName, parameters))
            {
                return await AddInitialMasterCustomResponseAsync(parameters["Entity"] as InitialMasterSync);
            }

            // If validation fails, return the error message from parameters
            string errorMsg = parameters.ContainsKey("ValidationError") ? parameters["ValidationError"].ToString() : "Service has encountered an error.";
            return ("", "", "MDMERR-003", errorMsg);
        }

        public (string requestId, string meterNo, string responseCode, string responseMsg) AddConversionDetails(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            if (ValidateConversionDetails(operationName, parameters))
            {
                return AddConversionDetailsCustomResponse(parameters["Entity"] as ConversionDetails);
            }

            // If validation fails, return the error message from parameters
            string errorMsg = parameters.ContainsKey("ValidationError") ? parameters["ValidationError"].ToString() : "Service has encountered an error.";
            return ("", "", "MDMERR-003", errorMsg);
        }

        public (string requestId, string meterNo, string responseCode, string responseMsg) AddInitialMasterSMToSM(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            if (ValidateInitialMasterSMToSM(operationName, parameters))
            {
                return AddInitialMasterSMToSM(parameters["Entity"] as InitialMasterSyncSM);
            }

            // If validation fails, return the error message from parameters
            string errorMsg = parameters.ContainsKey("ValidationError") ? parameters["ValidationError"].ToString() : "Service has encountered an error.";
            return ("", "", "MDMERR-003", errorMsg);
        }

        public bool ValidateAttributeChange(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            if (!parameters.ContainsKey("Entity") || !(parameters["Entity"] is AttributeChange attributeChange))
            {
                errors.Add("Invalid request payload");
            }
            else
            {
                string requestId = attributeChange.RequestId;
                string meterNo = attributeChange.MeterNumber;

                if (string.IsNullOrWhiteSpace(attributeChange.RequestId) || attributeChange.RequestId.Length > 20)
                    errors.Add("'Request ID' is required and must be at most 20 characters.");

                if (string.IsNullOrWhiteSpace(attributeChange.Type) || attributeChange.Type.Length > 30)
                    errors.Add("'Type' is required and must be at most 30 characters.");

                if (!attributeChange.EffectiveDate.HasValue)
                    errors.Add("'Effective Date' is required in format yyyy-MM-ddTHH:mm:ss.");

                if (string.IsNullOrWhiteSpace(attributeChange.AccountId) || attributeChange.AccountId.Length != 10)
                    errors.Add("'Account ID' is required and must be exactly 10 characters.");

                if (string.IsNullOrWhiteSpace(attributeChange.ChangeValue) || attributeChange.ChangeValue.Length > 100)
                    errors.Add("'Change Value' is required and must be at most 100 characters.");

                if (string.IsNullOrWhiteSpace(attributeChange.MeterNumber) || attributeChange.MeterNumber.Length > 16)
                    errors.Add("'Meter Number' is required and must be at most 16 characters.");

                if (!string.IsNullOrEmpty(attributeChange.Param1) && attributeChange.Param1.Length > 100)
                    errors.Add("'Param1' must be at most 100 characters.");

                if (!string.IsNullOrEmpty(attributeChange.Param2) && attributeChange.Param2.Length > 100)
                    errors.Add("'Param2' must be at most 100 characters.");

                if (!string.IsNullOrEmpty(attributeChange.Param3) && attributeChange.Param3.Length > 100)
                    errors.Add("'Param3' must be at most 100 characters.");

                if (!string.IsNullOrEmpty(attributeChange.Param4) && attributeChange.Param4.Length > 100)
                    errors.Add("'Param4' must be at most 100 characters.");

                if (!string.IsNullOrEmpty(attributeChange.Param5) && attributeChange.Param5.Length > 100)
                    errors.Add("'Param5' must be at most 100 characters.");

                //if (errors.Count > 0)
                //{
                //    throw ServiceValidationException.GetInstance(null, new[]
                //    {
                //         $"RequestId: {requestId}",
                //         $"MeterNo: {meterNo}",
                //         "ResponseCode: MDMERR-003",
                //         $"ResponseMsg: Validation error: {string.Join(", ", errors)}"
                //     }, operationName);
                //}
                if (errors.Count > 0)
                {
                    parameters["ValidationError"] = $"Validation error: {string.Join(", ", errors)}";
                    return false;
                }
            }

            return isValidRequest;
        }
        public bool ValidateMultiplyingFactorSync(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            if (!parameters.ContainsKey("Entity") || !(parameters["Entity"] is MultiplyingFactorSync attributeChange))
            {
                errors.Add("Invalid request payload");
            }
            else
            {
                string requestId = attributeChange.TransactionId;
                string meterNo = attributeChange.MeterNumber;

                if (string.IsNullOrWhiteSpace(attributeChange.TransactionId) || attributeChange.TransactionId.Length > 20)
                    errors.Add("'Request ID' is required and must be at most 20 characters.");

                if (string.IsNullOrWhiteSpace(attributeChange.AccountNo) || attributeChange.AccountNo.Length > 10)
                    errors.Add("'AccountNo' is required and must be at most 10 characters.");

                if (string.IsNullOrWhiteSpace(attributeChange.MeterNumber) || attributeChange.MeterNumber.Length > 16)
                    errors.Add("'Meter Number' is required and must be exactly 16 characters.");

                //if (string.IsNullOrWhiteSpace(attributeChange.MultiplyingFactor) || attributeChange.MultiplyingFactor.Length > 100)
                //    errors.Add("'Change Value' is required and must be at most 100 characters.");

                //if (!string.IsNullOrEmpty(attributeChange.Param1) && attributeChange.Param1.Length > 100)
                //    errors.Add("'Param1' must be at most 100 characters.");

                //if (!string.IsNullOrEmpty(attributeChange.Param2) && attributeChange.Param2.Length > 100)
                //    errors.Add("'Param2' must be at most 100 characters.");

                //if (!string.IsNullOrEmpty(attributeChange.Param3) && attributeChange.Param3.Length > 100)
                //    errors.Add("'Param3' must be at most 100 characters.");

                //if (!string.IsNullOrEmpty(attributeChange.Param4) && attributeChange.Param4.Length > 100)
                //    errors.Add("'Param4' must be at most 100 characters.");

                //if (!string.IsNullOrEmpty(attributeChange.Param5) && attributeChange.Param5.Length > 100)
                //    errors.Add("'Param5' must be at most 100 characters.");

                if (errors.Count > 0)
                {
                    parameters["ValidationError"] = $"Validation error: {string.Join(", ", errors)}";
                    return false;
                }
            }

            return isValidRequest;
        }
        //public (string requestId, string meterNo, string responseCode, string responseMsg) AddAttributeMaster(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        //{
        //    if (ValidateAttributeChange(operationName, parameters))
        //    {
        //        return AddAttributeMasterCustomResponseAsync(parameters["Entity"] as AttributeChange);
        //    }

        //    // If validation fails, return the error message from parameters
        //    string errorMsg = parameters.ContainsKey("ValidationError") ? parameters["ValidationError"].ToString() : "Service has encountered an error.";
        //    return ("", "", "MDMERR-003", errorMsg);
        //}

        public async Task<(string requestId, string meterNo, string responseCode, string responseMsg)>
AddAttributeMaster(
    RequestContext requestContext,
    string operationName,
    Dictionary<string, object> parameters)
        {
            if (ValidateAttributeChange(operationName, parameters))
            {
                return await AddAttributeMasterCustomResponseAsync(
                    parameters["Entity"] as AttributeChange
                );
            }

            string errorMsg =
                parameters.ContainsKey("ValidationError")
                ? parameters["ValidationError"].ToString()
                : "Service has encountered an error.";

            return ("", "", "MDMERR-003", errorMsg);
        }

        public (string requestId, string meterNo, string responseCode, string responseMsg) MultiplyingFactorSync(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            if (ValidateMultiplyingFactorSync(operationName, parameters))
            {
                return MultiplyingFactorSyncCustomResponse(parameters["Entity"] as MultiplyingFactorSync);
            }
            string errorMsg = parameters.ContainsKey("ValidationError") ? parameters["ValidationError"].ToString() : "Service has encountered an error.";
            return ("", "", "MDMERR-003", errorMsg);
        }


        public AmispResponse AddInitialMasterRJ(RequestContext requestContext, string operationName, Dictionary<string, object> parameters)
        {
            if (ValidateInitialMasterRJ(operationName, parameters))
            {
                return AddInitialMasterRJCustomResponse(parameters["Entity"] as InitialMasterSync_RJ);
            }

            // If validation fails, return the error message from parameters
            var response = new AmispResponse
            {
                Status = "Fail",
                ErrorMessage = parameters.ContainsKey("ValidationError") ? parameters["ValidationError"].ToString() : "Service has encountered an error."
            };

            return response;
        }

        public AmispResponse AddInitialMasterRJCustomResponse(InitialMasterSync_RJ initialMasterDetails)
        {
            var response = new AmispResponse
            {
                TransactionID = initialMasterDetails.TransactionID,
                Status = "Fail",
                ErrorMessage = "Service encountered an error."
            };

            try
            {
                bool IsUpdateRequired = false;
                // Check if RequestId already exists → Return Duplicate Transaction
                if (repository.IsTokanIdExists(initialMasterDetails.TransactionID, initialMasterDetails.METERNO, initialMasterDetails.KNO, out IsUpdateRequired))
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Duplicate transaction.";
                    return response;
                }

                // Check if consumer exists in `meterinstallation` table → If not, return Consumer Not Found
                if (!repository.IsMeterNumberExists(initialMasterDetails.METERNO, initialMasterDetails.KNO.ToString()))
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Consumer detail not found in meter installation.";
                    return response;
                }

                // Insert Data
                string result = repository.AddInitialMasterSyncRJ(initialMasterDetails, Context.TenantID, Context.UserID, IsUpdateRequired);

                if (result == "2")
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Consumer detail not found.";
                }
                else
                {
                    try
                    {
                        //Asset Update
                        repository.UpdateInitialMasterWithAssetRJ(initialMasterDetails, 1, 1);
                        //....Add Consumer and UpdateInitialMasterSyncStatusWithOtherSystem 
                        int identity = consumerManagementService.UpdateConsumerRJ(initialMasterDetails);
                        if (identity > -1)
                        {
                            repository.UpdateInitialMasterSyncStatusWithOtherSystemRJ(initialMasterDetails.KNO.ToString(), Context.UserID, "CONSUMER", "");
                        }
                    }
                    catch { }
                    //....Call SPM Services
                    //SPMCallServices(initialMasterDetails.AccountId);

                    response.Status = "Success";
                    response.ErrorMessage = "";
                }
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("duplicate key value violates unique constraint"))
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Duplicate transaction.";
                }
                else if (ex.Message.Contains("violates foreign key constraint"))
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Consumer detail not found.";
                }
                else
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Service encountered an error: " + ex.Message;
                }
            }

            return response;
        }

        public AmispResponse AddInitialMasterSyncRJNonSmartOldMeter(RequestContext requestContext, string operationName, Dictionary<string, object> parameters, bool isSmartMeter)
        {
            return AddInitialMasterSyncRJNonSmartOldMeterCustomResponse(parameters["Entity"] as InitialMasterSync_RJ, isSmartMeter);
        }

        public AmispResponse AddInitialMasterSyncRJNonSmartOldMeterCustomResponse(InitialMasterSync_RJ initialMasterDetails, bool isSmartMeter)
        {
            var response = new AmispResponse
            {
                TransactionID = initialMasterDetails.TransactionID,
                Status = "Fail",
                ErrorMessage = "Service encountered an error."
            };

            try
            {
                bool IsUpdateRequired = false;
                // Insert Data
                string result = repository.AddInitialMasterSyncRJNonSmartOldMeter(initialMasterDetails, Context.TenantID, Context.UserID, IsUpdateRequired, isSmartMeter);

                response.Status = "Success";
                response.ErrorMessage = "";
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("duplicate key value violates unique constraint"))
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Duplicate transaction.";
                }
                else if (ex.Message.Contains("violates foreign key constraint"))
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Consumer detail not found.";
                }
                else
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Service encountered an error: " + ex.Message;
                }
            }

            return response;
        }

        protected override string AddNewRequest_Msedcl(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            InitialMaster_MSEDCL initialMasterDetails = parameters["Entity"] as InitialMaster_MSEDCL;
            repository.AddInitialMaster_MSEDCL(initialMasterDetails, Context.TenantID, Context.UserID);
            return initialMasterDetails.REQUEST_ID.ToString();
        }
        protected override string AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            InitialMasterSync initialMasterDetails = parameters["Entity"] as InitialMasterSync;
            string response = repository.Add(initialMasterDetails, Context.TenantID, Context.UserID);
            if (response == "6")
            {
                try
                {
                    try
                    {
                        //TODO: Consumer: update application id from kno
                        string source = repository.SourceNSCMeterNumberExists(initialMasterDetails.MeterSrno);
                        if (source == "NSC")
                        {
                            string applicationId = repository.SourceNSCMeterNumberExists(initialMasterDetails.MeterSrno);
                            consumerManagementService.ModifyKnoConsumer(initialMasterDetails, applicationId);
                        }
                    }
                    catch
                    {
                    }
                    int identity = consumerManagementService.UpdateConsumer(initialMasterDetails);
                    if (identity > -1)
                    {
                        repository.UpdateInitialMasterSyncStatusWithOtherSystem(initialMasterDetails.AccountId, Context.UserID, "CONSUMER", "");
                    }
                }
                catch (Exception)
                {

                }
                //Call the Object SPM Service Call
                SPMCallServices(initialMasterDetails.AccountId);
                // Create a log entry to save the result JSON
                return initialMasterDetails.AccountId.ToString();
            }
            else if (response == "2")
            {
                return response;
            }
            else
            {
                return response;
            }

        }
        public void UpdateConsumerMasterApplicationId(InitialMasterSync initialMasterSync)
        {
            try
            {
                //TODO: Consumer: update application id from kno
                string source = repository.SourceNSCMeterNumberExists(initialMasterSync.MeterSrno);
                if (source == "NSC")
                {
                    string applicationId = repository.SourceNSCMeterNumberExists(initialMasterSync.MeterSrno);
                    consumerManagementService.ModifyKnoConsumer(initialMasterSync, applicationId);
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// TOD: This call from Controller
        /// </summary>
        /// <param name="accountid"></param>
        /// <param name="optionalParam"></param>
        /// <returns></returns>
        /// 
        public object MDMCallServices(string[] transactions, string clientId = null)
        {
            var result = new OperationResults<List<OperationResult>>();
            try
            {
                var consumerRegistrationList = new List<ConsumerRegistrationUppclRequest>();

                // Fetch data from the repository
                DataTable dt = repository.GetAccountID("-1", 1, 1, false, clientId, transactions);

                // Iterate through all rows in the DataTable
                foreach (DataRow row in dt.Rows)
                {
                    var consumerRegistration = new ConsumerRegistrationUppclRequest
                    {
                        RequestId = row["requestid"]?.ToString(),
                        ConsumerNumber = row["consumerNumber"]?.ToString(),
                        RequestDateTime = row["requestDateTime"]?.ToString(),
                        MeterNumber = row["meterNumber"]?.ToString(),
                        PrepaymentStartDate = row["prepaymentstartdate"]?.ToString(),
                        SanctionedLoad = row["sanctionedLoad"] != DBNull.Value ? Convert.ToDecimal(row["sanctionedLoad"]) : 0,
                        SanctionedLoadUnit = row["sanctionedLoadUnit"]?.ToString(),
                        TariffCategory = row["tariffCategory"]?.ToString(),
                        InitialReading = row["initialReading"] != DBNull.Value ? Convert.ToDecimal(row["initialReading"]) : 0,
                        InitialBalance = row["initialBalance"] != DBNull.Value ? Convert.ToDecimal(row["initialBalance"]) : 0,
                        IsPrivilegeConsumer = row["isprivilegeconsumer"] != DBNull.Value ? Convert.ToBoolean(row["isprivilegeconsumer"]) : false,
                        Arrear = row["arrear"] != DBNull.Value ? Convert.ToDecimal(row["arrear"]) : 0,
                        Lpsc = row["lpsc"] != DBNull.Value ? Convert.ToDecimal(row["lpsc"]) : 0,
                        GreenEnergyFlag = row["greenEnergyflag"]?.ToString(),
                        ShuntCapacitorFlag = row["shuntCapacitorflag"]?.ToString(),
                        EdApplicable = row["edApplicable"]?.ToString(),
                        NetMeterFlag = row["netmeterflag"]?.ToString(),
                        PowerLoomCount = row["powerloomcount"] != DBNull.Value ? Convert.ToInt32(row["powerloomcount"]) : (int?)null,
                        MobileNumber = row["mobileNumber"] != DBNull.Value ? Convert.ToInt64(row["mobileNumber"]) : (long?)null,
                        WhatsAppNumber = row["whatsAppnumber"] != DBNull.Value ? Convert.ToInt64(row["whatsAppnumber"]) : (long?)null,
                        EmailId = row["emailid"]?.ToString(),
                        MeterPhase = row["meterPhase"]?.ToString(),
                        LocationCode = row["locationCode"]?.ToString(),
                        Param1 = row["param1"]?.ToString(),
                        Param2 = row["param2"]?.ToString(),
                        Param3 = row["param3"]?.ToString(),
                        CustomerEntryDate = row["customerEntrydate"]?.ToString(),
                        PrepaidPostpaidflag = row["prepaidpostpaidflag"]?.ToString(),
                        ConsumerType = row["consumertype"]?.ToString(),
                        FromDate = row["temp_fromDate"]?.ToString(),
                        ToDate = row["temp_toDate"]?.ToString(),
                        OffSeasonstartDate = row["offSeasonstartDate"]?.ToString(),
                        OffSeasonendDate = row["offSeasonendDate"]?.ToString(),
                        OffSeasonbenifitFlag = row["offseasonbenifitflag"]?.ToString(),
                        OffSeasonviolationCount = row["offseasonviolationcount"]?.ToString(),
                        OffSeasonload = row["offseasonload"] != DBNull.Value ? Convert.ToDecimal(row["offseasonload"]) : 0
                    };

                    consumerRegistrationList.Add(consumerRegistration);
                }

                if (consumerRegistrationList.Any())
                {
                    var spmDetailResult = sPMService.GetSPMDetail(JsonConvert.SerializeObject(consumerRegistrationList, Formatting.None), Context.UserID);
                    if (spmDetailResult.Success)
                    {
                        result.Data = spmDetailResult.Data;
                        result.Success = true;
                        result.StatusCode = 200; // OK
                    }
                    else
                    {
                        result.Data = new List<OperationResult>();
                        result.Success = false;
                        result.ErrorMessage = spmDetailResult.ErrorMessage;
                        result.StatusCode = spmDetailResult.StatusCode;
                    }
                }
                else
                {
                    result.Data = new List<OperationResult>();
                    result.Success = false;
                    result.ErrorMessage = "No records found.";
                    result.StatusCode = 404; // Not Found
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                result.Data = new List<OperationResult>();
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.StatusCode = 500; // Internal Server Error
            }
            return result;
        }


        public object SPMCallServices(string accountid, string optionalParam = null)
        {
            var result = new OperationResults<List<OperationResult>>();
            try
            {
                // Initialize the ConsumerRegistrationUppclRequest object
                var consumerRegistration = new ConsumerRegistrationUppclRequest();
                // Fetch the data from the repository
                DataTable dt = repository.GetAccountID(accountid, Context.TenantID, Context.UserID, false, optionalParam);
                // Check if the DataTable has any rows
                if (dt.Rows.Count > 0)
                {
                    // Assuming the first row contains the data you need
                    DataRow row = dt.Rows[0];

                    // Assign values from the DataRow to the consumerRegistration object
                    consumerRegistration.RequestId = row["requestid"]?.ToString();
                    consumerRegistration.ConsumerNumber = row["consumerNumber"]?.ToString();
                    consumerRegistration.RequestDateTime = row["requestDateTime"]?.ToString();
                    consumerRegistration.MeterNumber = row["meterNumber"]?.ToString();
                    //consumerRegistration.PrepaymentStartDate = row["prepaymentstartdate"] != DBNull.Value
                    //                                            ? Convert.ToDateTime(row["prepaymentstartdate"])
                    //                                            : DateTime.Now;
                    consumerRegistration.PrepaymentStartDate = row["prepaymentstartdate"]?.ToString();
                    consumerRegistration.SanctionedLoad = row["sanctionedLoad"] != DBNull.Value
                                                          ? Convert.ToDecimal(row["sanctionedLoad"])
                                                          : 0;
                    consumerRegistration.SanctionedLoadUnit = row["sanctionedLoadUnit"]?.ToString();
                    consumerRegistration.TariffCategory = row["tariffCategory"]?.ToString();
                    consumerRegistration.InitialReading = row["initialReading"] != DBNull.Value
                                                          ? Convert.ToDecimal(row["initialReading"])
                                                          : 0;
                    consumerRegistration.InitialBalance = row["initialBalance"] != DBNull.Value
                                                          ? Convert.ToDecimal(row["initialBalance"])
                                                          : 0;
                    consumerRegistration.IsPrivilegeConsumer = row["isprivilegeconsumer"] != DBNull.Value
                                                               ? Convert.ToBoolean(row["isprivilegeconsumer"])
                                                               : false;
                    consumerRegistration.Arrear = row["arrear"] != DBNull.Value
                                                  ? Convert.ToDecimal(row["arrear"])
                                                  : 0;
                    consumerRegistration.Lpsc = row["lpsc"] != DBNull.Value
                                                ? Convert.ToDecimal(row["lpsc"])
                                                : 0;
                    consumerRegistration.GreenEnergyFlag = row["greenEnergyflag"]?.ToString();
                    consumerRegistration.ShuntCapacitorFlag = row["shuntCapacitorflag"]?.ToString();
                    consumerRegistration.EdApplicable = row["edApplicable"]?.ToString();
                    consumerRegistration.NetMeterFlag = row["netmeterflag"]?.ToString();
                    consumerRegistration.PowerLoomCount = row["powerloomcount"] != DBNull.Value
                                                          ? Convert.ToInt32(row["powerloomcount"])
                                                          : (int?)null;
                    consumerRegistration.MobileNumber = row["mobileNumber"] != DBNull.Value
                                                        ? Convert.ToInt64(row["mobileNumber"])
                                                        : (long?)null;
                    consumerRegistration.WhatsAppNumber = row["whatsAppnumber"] != DBNull.Value
                                                          ? Convert.ToInt64(row["whatsAppnumber"])
                                                          : (long?)null;
                    consumerRegistration.EmailId = row["emailid"]?.ToString();
                    consumerRegistration.MeterPhase = row["meterPhase"]?.ToString();
                    consumerRegistration.LocationCode = row["locationCode"]?.ToString();
                    consumerRegistration.Param1 = row["param1"]?.ToString();


                    consumerRegistration.Param3 = row["param3"]?.ToString();


                    //new parameter as per v1.17
                    consumerRegistration.Param2 = row["Param2"]?.ToString();
                    //consumerRegistration.CustomerEntryDate = row["customerEntrydate"] != DBNull.Value
                    //                              ? Convert.ToDateTime(row["customerEntrydate"])
                    //                              : DateTime.Now;

                    consumerRegistration.CustomerEntryDate = row["customerEntrydate"]?.ToString();

                    consumerRegistration.PrepaidPostpaidflag = row["prepaidpostpaidflag"]?.ToString();
                    consumerRegistration.ConsumerType = row["consumertype"]?.ToString();

                    //consumerRegistration.FromDate = row["temp_fromDate"] != DBNull.Value
                    //                              ? Convert.ToDateTime(row["temp_fromDate"])
                    //                              : DateTime.Now;
                    consumerRegistration.FromDate = row["temp_fromDate"]?.ToString();

                    //consumerRegistration.ToDate = row["temp_toDate"] != DBNull.Value
                    //                              ? Convert.ToDateTime(row["temp_toDate"])
                    //                              : DateTime.Now;

                    //consumerRegistration.OffSeasonstartDate = row["offSeasonstartDate"] != DBNull.Value
                    //                              ? Convert.ToDateTime(row["offSeasonstartDate"])
                    //                              : DateTime.Now;

                    //consumerRegistration.OffSeasonendDate = row["offSeasonstartDate"] != DBNull.Value
                    //                              ? Convert.ToDateTime(row["offSeasonstartDate"])
                    //                              : DateTime.Now;

                    consumerRegistration.ToDate = row["temp_toDate"]?.ToString();
                    consumerRegistration.OffSeasonstartDate = row["offSeasonstartDate"]?.ToString();
                    consumerRegistration.OffSeasonendDate = row["offSeasonstartDate"]?.ToString();

                    consumerRegistration.OffSeasonbenifitFlag = row["offseasonbenifitflag"]?.ToString();

                    consumerRegistration.OffSeasonviolationCount = row["offseasonviolationcount"]?.ToString();

                    consumerRegistration.OffSeasonload = row["offseasonload"] != DBNull.Value
                                                ? Convert.ToDecimal(row["offseasonload"])
                                                : 0;


                }
                // Wrap the consumerRegistration object into a list to serialize it as an array
                var consumerRegistrationList = new List<ConsumerRegistrationUppclRequest> { consumerRegistration };
                var spmDetailResult = sPMService.GetSPMDetail(JsonConvert.SerializeObject(consumerRegistrationList, Formatting.None), Context.UserID);
                if (spmDetailResult.Success)
                {
                    result.Data = spmDetailResult.Data;
                    result.Success = true;
                    result.StatusCode = 200; // OK
                }
                else
                {
                    result.Data = new List<OperationResult>();
                    result.Success = false;
                    result.ErrorMessage = spmDetailResult.ErrorMessage;
                    result.StatusCode = spmDetailResult.StatusCode;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                result.Data = new List<OperationResult>();
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.StatusCode = 500; // Internal Server Error
            }
            return result;
        }

        public async Task<object> SPMCallServicesAsync(string accountid, string optionalParam = null)
        {
            var result = new OperationResults<List<OperationResult>>();
            try
            {
                // Initialize the ConsumerRegistrationUppclRequest object
                var consumerRegistration = new ConsumerRegistrationUppclRequest();
                // Fetch the data from the repository
                DataTable dt = repository.GetAccountID(accountid, Context.TenantID, Context.UserID, false, optionalParam);
                // Check if the DataTable has any rows
                if (dt.Rows.Count > 0)
                {
                    // Assuming the first row contains the data you need
                    DataRow row = dt.Rows[0];

                    // Assign values from the DataRow to the consumerRegistration object
                    consumerRegistration.RequestId = row["requestid"]?.ToString();
                    consumerRegistration.ConsumerNumber = row["consumerNumber"]?.ToString();
                    consumerRegistration.RequestDateTime = row["requestDateTime"]?.ToString();
                    consumerRegistration.MeterNumber = row["meterNumber"]?.ToString();
                    //consumerRegistration.PrepaymentStartDate = row["prepaymentstartdate"] != DBNull.Value
                    //                                            ? Convert.ToDateTime(row["prepaymentstartdate"])
                    //                                            : DateTime.Now;
                    consumerRegistration.PrepaymentStartDate = row["prepaymentstartdate"]?.ToString();
                    consumerRegistration.SanctionedLoad = row["sanctionedLoad"] != DBNull.Value
                                                          ? Convert.ToDecimal(row["sanctionedLoad"])
                                                          : 0;
                    consumerRegistration.SanctionedLoadUnit = row["sanctionedLoadUnit"]?.ToString();
                    consumerRegistration.TariffCategory = row["tariffCategory"]?.ToString();
                    consumerRegistration.InitialReading = row["initialReading"] != DBNull.Value
                                                          ? Convert.ToDecimal(row["initialReading"])
                                                          : 0;
                    consumerRegistration.InitialBalance = row["initialBalance"] != DBNull.Value
                                                          ? Convert.ToDecimal(row["initialBalance"])
                                                          : 0;
                    consumerRegistration.IsPrivilegeConsumer = row["isprivilegeconsumer"] != DBNull.Value
                                                               ? Convert.ToBoolean(row["isprivilegeconsumer"])
                                                               : false;
                    consumerRegistration.Arrear = row["arrear"] != DBNull.Value
                                                  ? Convert.ToDecimal(row["arrear"])
                                                  : 0;
                    consumerRegistration.Lpsc = row["lpsc"] != DBNull.Value
                                                ? Convert.ToDecimal(row["lpsc"])
                                                : 0;
                    consumerRegistration.GreenEnergyFlag = row["greenEnergyflag"]?.ToString();
                    consumerRegistration.ShuntCapacitorFlag = row["shuntCapacitorflag"]?.ToString();
                    consumerRegistration.EdApplicable = row["edApplicable"]?.ToString();
                    consumerRegistration.NetMeterFlag = row["netmeterflag"]?.ToString();
                    consumerRegistration.PowerLoomCount = row["powerloomcount"] != DBNull.Value
                                                          ? Convert.ToInt32(row["powerloomcount"])
                                                          : (int?)null;
                    consumerRegistration.MobileNumber = row["mobileNumber"] != DBNull.Value
                                                        ? Convert.ToInt64(row["mobileNumber"])
                                                        : (long?)null;
                    consumerRegistration.WhatsAppNumber = row["whatsAppnumber"] != DBNull.Value
                                                          ? Convert.ToInt64(row["whatsAppnumber"])
                                                          : (long?)null;
                    consumerRegistration.EmailId = row["emailid"]?.ToString();
                    consumerRegistration.MeterPhase = row["meterPhase"]?.ToString();
                    consumerRegistration.LocationCode = row["locationCode"]?.ToString();
                    consumerRegistration.Param1 = row["param1"]?.ToString();


                    consumerRegistration.Param3 = row["param3"]?.ToString();


                    //new parameter as per v1.17
                    consumerRegistration.Param2 = row["Param2"]?.ToString();
                    //consumerRegistration.CustomerEntryDate = row["customerEntrydate"] != DBNull.Value
                    //                              ? Convert.ToDateTime(row["customerEntrydate"])
                    //                              : DateTime.Now;

                    consumerRegistration.CustomerEntryDate = row["customerEntrydate"]?.ToString();

                    consumerRegistration.PrepaidPostpaidflag = row["prepaidpostpaidflag"]?.ToString();
                    consumerRegistration.ConsumerType = row["consumertype"]?.ToString();

                    //consumerRegistration.FromDate = row["temp_fromDate"] != DBNull.Value
                    //                              ? Convert.ToDateTime(row["temp_fromDate"])
                    //                              : DateTime.Now;
                    consumerRegistration.FromDate = row["temp_fromDate"]?.ToString();

                    //consumerRegistration.ToDate = row["temp_toDate"] != DBNull.Value
                    //                              ? Convert.ToDateTime(row["temp_toDate"])
                    //                              : DateTime.Now;

                    //consumerRegistration.OffSeasonstartDate = row["offSeasonstartDate"] != DBNull.Value
                    //                              ? Convert.ToDateTime(row["offSeasonstartDate"])
                    //                              : DateTime.Now;

                    //consumerRegistration.OffSeasonendDate = row["offSeasonstartDate"] != DBNull.Value
                    //                              ? Convert.ToDateTime(row["offSeasonstartDate"])
                    //                              : DateTime.Now;

                    consumerRegistration.ToDate = row["temp_toDate"]?.ToString();
                    consumerRegistration.OffSeasonstartDate = row["offSeasonstartDate"]?.ToString();
                    consumerRegistration.OffSeasonendDate = row["offSeasonstartDate"]?.ToString();

                    consumerRegistration.OffSeasonbenifitFlag = row["offseasonbenifitflag"]?.ToString();

                    consumerRegistration.OffSeasonviolationCount = row["offseasonviolationcount"]?.ToString();

                    consumerRegistration.OffSeasonload = row["offseasonload"] != DBNull.Value
                                                ? Convert.ToDecimal(row["offseasonload"])
                                                : 0;


                }
                // Wrap the consumerRegistration object into a list to serialize it as an array
                var consumerRegistrationList = new List<ConsumerRegistrationUppclRequest> { consumerRegistration };
                var spmDetailResult = await sPMService.GetSPMDetailAsync(JsonConvert.SerializeObject(consumerRegistrationList, Formatting.None), Context.UserID);
                if (spmDetailResult.Success)
                {
                    result.Data = spmDetailResult.Data;
                    result.Success = true;
                    result.StatusCode = 200; // OK
                }
                else
                {
                    result.Data = new List<OperationResult>();
                    result.Success = false;
                    result.ErrorMessage = spmDetailResult.ErrorMessage;
                    result.StatusCode = spmDetailResult.StatusCode;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                result.Data = new List<OperationResult>();
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.StatusCode = 500; // Internal Server Error
            }
            return result;
        }


        public object SPMCallServicesAC(string accountid)
        {
            var result = new OperationResults<List<OperationResult>>();
            try
            {
                // Initialize the AttributeChange object
                var attributeChange = new AttributeChange();

                // Fetch the data from the repository
                DataTable dt = repository.GetAccountIDAC(accountid, Context.TenantID, Context.UserID);
                // Check if the DataTable has any rows
                if (dt.Rows.Count > 0)
                {
                    // Assuming the first row contains the data you need
                    DataRow row = dt.Rows[0];

                    // Assign values from the DataRow to the attributeChange object
                    attributeChange.RequestId = row["requestid"]?.ToString();
                    attributeChange.Type = row["type"]?.ToString();
                    attributeChange.EffectiveDate = row["effectiveDate"] != DBNull.Value
                                                    ? Convert.ToDateTime(row["effectiveDate"])
                                                    : (DateTime?)null;
                    attributeChange.AccountId = row["accountId"]?.ToString();
                    attributeChange.ChangeValue = row["changeValue"]?.ToString();
                    attributeChange.MeterNumber = row["meterNumber"]?.ToString();
                    attributeChange.Param1 = row["param1"]?.ToString();
                    attributeChange.Param2 = row["param2"]?.ToString();
                    attributeChange.Param3 = row["param3"]?.ToString();
                    attributeChange.Param4 = row["param4"]?.ToString();
                    attributeChange.Param5 = row["param5"]?.ToString();
                }

                // Wrap the attributeChange object into a list to serialize it as an array
                var attributeChangeList = new List<AttributeChange> { attributeChange };
                // Call the SPM service
                var spmDetailResult = sPMService.GetSPMDetailofAttributeChange(JsonConvert.SerializeObject(attributeChangeList, Formatting.None), Context.UserID);
                if (spmDetailResult.Success)
                {
                    result.Data = spmDetailResult.Data;
                    result.Success = true;
                    result.StatusCode = 200; // OK
                }
                else
                {
                    result.Data = new List<OperationResult>();
                    result.Success = false;
                    result.ErrorMessage = spmDetailResult.ErrorMessage;
                    result.StatusCode = spmDetailResult.StatusCode;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                result.Data = new List<OperationResult>();
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.StatusCode = 500; // Internal Server Error
            }

            return result;
        }

        protected override (bool, string) AddAttributeResource(Dictionary<String, Object> parameters, bool isSuccess, string message, string operationName)
        {
            AttributeChange attributeChangeDetails = parameters["Entity"] as AttributeChange;
            (isSuccess, message) = repository.AddAttributeChange(attributeChangeDetails, Context.TenantID, Context.UserID);
            if (message == "2")
            {
                return (isSuccess, message);
            }
            else
            {
                //Call the InitialMasterSync sync to other system
                if (isSuccess == true)
                {
                    try
                    {
                        //Call the Object SPM Service Call
                        SPMCallServices(attributeChangeDetails.AccountId);
                    }
                    catch
                    {
                    }
                    try
                    {
                        //Call the Object SPM Service Call AttributeChange
                        SPMCallServicesAC(attributeChangeDetails.AccountId);
                    }
                    catch
                    {
                    }
                    //consumer Master
                    try
                    {
                        consumerManagementService.UpdateConsumer(repository.GetInitialMasterSync(attributeChangeDetails.AccountId, attributeChangeDetails.MeterNumber));
                        repository.UpdateInitialMasterSyncStatusWithOtherSystem(attributeChangeDetails.AccountId, Context.UserID, "CONSUMER", "");
                    }
                    catch
                    {

                    }
                    //Asset Master
                    try
                    {
                        repository.AssetCallServices(attributeChangeDetails.AccountId, attributeChangeDetails.MeterNumber);
                        repository.UpdateInitialMasterSyncStatusWithOtherSystem(attributeChangeDetails.AccountId, Context.UserID, "ASSET", "");
                    }
                    catch
                    {
                    }
                }


            }

            // Create a log entry to save the result JSON

            return (isSuccess, message);
        }


        public (bool isSuccess, string fileName, List<string> meterList) SaveDataAsCSV()
        {
            try
            {
                StringBuilder csvBuilder = new StringBuilder();

                var downloadView = new DownloadView
                {
                    Title = null,
                    SubTitle = null,
                    Data = repository.GetMIShareData()
                };

                DataTable dataTable = downloadView.Data;

                if (dataTable == null || dataTable.Rows.Count == 0)
                    return (false, null, null);

                // Write header row
                for (int i = 0; i < dataTable.Columns.Count; i++)
                {
                    csvBuilder.Append(dataTable.Columns[i].ColumnName);
                    if (i < dataTable.Columns.Count - 1)
                    {
                        csvBuilder.Append(",");
                    }
                }
                csvBuilder.AppendLine();

                // Write data rows
                foreach (DataRow row in dataTable.Rows)
                {
                    for (int i = 0; i < dataTable.Columns.Count; i++)
                    {
                        if (dataTable.Columns[i].ColumnName == "NumericColumn" && row[i] is int intValue)
                        {
                            // Format the integer value with leading zeros (example: D4 for 4 digits)
                            csvBuilder.Append(intValue.ToString("D4")); // Adjust "D4" based on your desired formatting
                        }
                        else
                        {
                            csvBuilder.Append(row[i].ToString());//.Replace(",", " ")); // Handle other columns normally
                        }

                        if (i < dataTable.Columns.Count - 1)
                        {
                            csvBuilder.Append(",");
                        }
                    }
                    csvBuilder.AppendLine();
                }

                // Get file path and save CSV file
                string filePath = bulkImportService.GetFileStoreBaseLocation("MIDataSharePath");
                string fileName = sysConfiguration.MIDataShareFileName + "_" + DateTime.Now.ToString("dd-MM-yyyy_HH-mm-ss") + ".csv";
                string fullPath = Path.Combine(filePath, fileName);

                // Check if the file exists to confirm it was saved
                //return File.Exists(fullPath);

                File.WriteAllText(fullPath, csvBuilder.ToString());

                //Extract meter list
                var meterList = dataTable.AsEnumerable().Select(r => r["newbadgenumber"]?.ToString())
                                        .Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();

                return (File.Exists(fullPath), fileName, meterList);
            }
            catch (Exception ex)
            {
                // Log the exception or handle it as needed
                Console.WriteLine($"Error saving CSV file: {ex.Message}");
                return (false, null, null);
            }
        }

        public (bool isSuccess, string fileName, List<string> meterList) SMSaveDataAsCSV()
        {
            try
            {
                StringBuilder csvBuilder = new StringBuilder();

                var downloadView = new DownloadView
                {
                    Title = null,
                    SubTitle = null,
                    Data = repository.GetMISMtoSMShareData()
                };

                DataTable dataTable = downloadView.Data;

                if (dataTable == null || dataTable.Rows.Count == 0)
                    return (false, null, null);

                // Write header row
                for (int i = 0; i < dataTable.Columns.Count; i++)
                {
                    csvBuilder.Append(dataTable.Columns[i].ColumnName);
                    if (i < dataTable.Columns.Count - 1)
                    {
                        csvBuilder.Append(",");
                    }
                }
                csvBuilder.AppendLine();

                // Write data rows
                foreach (DataRow row in dataTable.Rows)
                {
                    for (int i = 0; i < dataTable.Columns.Count; i++)
                    {
                        if (dataTable.Columns[i].ColumnName == "NumericColumn" && row[i] is int intValue)
                        {
                            // Format the integer value with leading zeros (example: D4 for 4 digits)
                            csvBuilder.Append(intValue.ToString("D4")); // Adjust "D4" based on your desired formatting
                        }
                        else
                        {
                            csvBuilder.Append(row[i].ToString());//.Replace(",", " ")); // Handle other columns normally
                        }

                        if (i < dataTable.Columns.Count - 1)
                        {
                            csvBuilder.Append(",");
                        }
                    }
                    csvBuilder.AppendLine();
                }

                // Get file path and save CSV file
                string filePath = bulkImportService.GetFileStoreBaseLocation("MIDataSharePathSM");
                string fileName = sysConfiguration.MIDataShareFileNameSM + "_" + DateTime.Now.ToString("dd-MM-yyyy_HH-mm-ss") + ".csv";
                string fullPath = Path.Combine(filePath, fileName);

                // Check if the file exists to confirm it was saved
                //return File.Exists(fullPath);

                File.WriteAllText(fullPath, csvBuilder.ToString());

                //Extract meter list
                var meterList = dataTable.AsEnumerable().Select(r => r["newbadgenumber"]?.ToString())
                                        .Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();

                return (File.Exists(fullPath), fileName, meterList);
            }
            catch (Exception ex)
            {
                // Log the exception or handle it as needed
                Console.WriteLine($"Error saving CSV file: {ex.Message}");
                return (false, null, null);
            }
        }
        public void BulkExportInitialMasterStatus(string fileName, List<string> meterList)
        {
            if (meterList == null || meterList.Count == 0)
                return;
            repository.BulkExportInitialMasterStatus(fileName, meterList);
        }

        public void BulkExportInitialMasterSMStatus(string fileName, List<string> meterList)
        {
            if (meterList == null || meterList.Count == 0)
                return;
            repository.BulkExportInitialMasterSMStatus(fileName, meterList);
        }
        public OperationResults<List<OperationResult>> MSEDCLSync(string requestId)
        {
            var result = new OperationResults<List<OperationResult>>();
            try
            {
                var consumerRegistrations = repository.GetRequestID_MSEDCL(requestId);
                var msedclDetailResult = iMSEDCLService.GetMSEDCLDetail(JsonConvert.SerializeObject(consumerRegistrations, Formatting.None), Context.UserID);

                if (msedclDetailResult.Success)
                {
                    result.Data = msedclDetailResult.Data;
                    result.Success = true;
                    result.StatusCode = 200; // OK
                }
                else
                {
                    result.Data = msedclDetailResult.Data;
                    result.Success = false;
                    result.ErrorMessage = msedclDetailResult.ErrorMessage;
                    result.StatusCode = msedclDetailResult.StatusCode;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                result.Data = new List<OperationResult>();
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.StatusCode = 500; // Internal Server Error
            }
            return result;
        }

        public OperationResults<List<OperationResult>> SPMSync(string accountid)
        {
            var result = new OperationResults<List<OperationResult>>();

            try
            {
                var consumerRegistrations = repository.GetAccountID(accountid, Context.TenantID, Context.UserID);
                var spmDetailResult = sPMService.GetSPMDetail(JsonConvert.SerializeObject(consumerRegistrations, Formatting.None), Context.UserID);

                if (spmDetailResult.Success)
                {
                    result.Data = spmDetailResult.Data;
                    result.Success = true;
                    result.StatusCode = 200; // OK
                }
                else
                {
                    result.Data = new List<OperationResult>();
                    result.Success = false;
                    result.ErrorMessage = spmDetailResult.ErrorMessage;
                    result.StatusCode = spmDetailResult.StatusCode;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                result.Data = new List<OperationResult>();
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.StatusCode = 500; // Internal Server Error

            }
            repository.UpdateInitialMasterSyncStatusWithOtherSystem(accountid, 1, "SPM", "Status Code: " + result.StatusCode.ToString() + ", Error Message:" + result.ErrorMessage);
            return result;
        }

        public OperationResults<List<OperationResult>> SPMSyncAC(string accountid)
        {
            var result = new OperationResults<List<OperationResult>>();

            try
            {
                // Fetch the attribute change data from the repository
                var attributeChange = repository.GetAccountIDAC(accountid, Context.TenantID, Context.UserID);

                // Serialize the fetched attributeChange object
                var spmDetailResult = sPMService.GetSPMDetailofAttributeChange(JsonConvert.SerializeObject(attributeChange, Formatting.None), Context.UserID);

                if (spmDetailResult.Success)
                {
                    result.Data = spmDetailResult.Data;
                    result.Success = true;
                    result.StatusCode = 200; // OK
                }
                else
                {
                    result.Data = new List<OperationResult>();
                    result.Success = false;
                    result.ErrorMessage = spmDetailResult.ErrorMessage;
                    result.StatusCode = spmDetailResult.StatusCode;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                result.Data = new List<OperationResult>();
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.StatusCode = 500; // Internal Server Error
            }

            // Update the status in the attributechange table after the SPM service call
            repository.UpdateInitialMasterSyncStatusWithOtherSystem(accountid, 1, "SPM-AC", "Status Code: " + result.StatusCode.ToString() + ", Error Message: " + result.ErrorMessage);

            return result;
        }

        public DataTable GetConsumerRegistrations(List<string> AccountIDs)
        {
            // Create a DataTable to hold the result
            DataTable dataTable = new DataTable();
            // Assuming your repository method returns a DataTable directly
            dataTable = repository.GetConsumerRegistrations(AccountIDs);
            // Use foreach loop for RegisterIds to iterate through the list and call SPMSync for each RegisterId
            foreach (DataRow row in dataTable.Rows)
            {
                string accountID = row["AccountId"].ToString();
                // Call the SPMSync method for each RegisterID and get the response
                var accounts = SPMSync(accountID);
            }
            return dataTable;
        }
        public DataTable GetConsumerRegistrations_MSEDCL(List<string> RegisterIDs)
        {
            // Create a DataTable to hold the result
            DataTable dataTable = new DataTable();
            // Assuming your repository method returns a DataTable directly
            dataTable = repository.GetConsumerRegistrations_MSEDCL(RegisterIDs);

            // Use foreach loop for RegisterIds to iterate through the list and call SPMSync for each RegisterId
            foreach (DataRow row in dataTable.Rows)
            {
                string registerID = row["request_id"].ToString();
                // Call the SPMSync method for each RegisterID and get the response
                var registrations = MSEDCLSync(registerID);
            }
            return dataTable;
        }

        public DataTable GetApplicationDetailsAsync(string searchParameter, string searchParameterValue)
        {
            // Call the web service method
            var applicationDetails = iMSEDCLService.getApplicationDetails(searchParameter, searchParameterValue);

            // Convert the response to a DataTable
            DataTable dataTable = ConvertToDataTable(applicationDetails);
            return dataTable;
        }



        private DataTable ConvertToDataTable(ApplicationDetailsSvcDTO[] applicationDetails)
        {
            DataTable dataTable = new DataTable();

            // Define columns
            dataTable.Columns.Add("ApplicationId", typeof(string));
            dataTable.Columns.Add("AssignedConsumerNumber", typeof(string));
            dataTable.Columns.Add("BillingUnit", typeof(string));
            dataTable.Columns.Add("SectionId", typeof(string));
            dataTable.Columns.Add("SectionName", typeof(string));
            dataTable.Columns.Add("ApplicationDate", typeof(string));
            dataTable.Columns.Add("ServiceTypeId", typeof(string));
            dataTable.Columns.Add("ServiceTypeName", typeof(string));
            dataTable.Columns.Add("ConsumerCategoryId", typeof(string));
            dataTable.Columns.Add("ConsumerCategoryName", typeof(string));
            dataTable.Columns.Add("SupplyTypeId", typeof(string));
            dataTable.Columns.Add("SupplyTypeName", typeof(string));
            dataTable.Columns.Add("SubCategoryId", typeof(string));
            dataTable.Columns.Add("SubCategoryName", typeof(string));
            dataTable.Columns.Add("RequestedLoad", typeof(string));
            dataTable.Columns.Add("RequestedLoadUnit", typeof(string));
            dataTable.Columns.Add("ContractDemand", typeof(string));
            dataTable.Columns.Add("ContractDemandUnit", typeof(string));
            dataTable.Columns.Add("FirstName", typeof(string));
            dataTable.Columns.Add("MiddleName", typeof(string));
            dataTable.Columns.Add("LastName", typeof(string));
            dataTable.Columns.Add("FlatSurveyHouseBldg", typeof(string));
            dataTable.Columns.Add("Landmark", typeof(string));
            dataTable.Columns.Add("AddressLine1", typeof(string));
            dataTable.Columns.Add("VillageCity", typeof(string));
            dataTable.Columns.Add("Pincode", typeof(string));
            dataTable.Columns.Add("Mobile", typeof(string));
            dataTable.Columns.Add("Email", typeof(string));
            dataTable.Columns.Add("Phone", typeof(string));
            dataTable.Columns.Add("ExistingNearestConsumerNo", typeof(string));
            dataTable.Columns.Add("CurrentWorkflowStatus", typeof(string));
            dataTable.Columns.Add("CurrentWorkflowStatusId", typeof(string));
            dataTable.Columns.Add("CityVillageCode", typeof(string));
            dataTable.Columns.Add("FirstBillDate", typeof(string));
            dataTable.Columns.Add("Taluka", typeof(string));
            dataTable.Columns.Add("CircleCode", typeof(string));
            dataTable.Columns.Add("BillingDay", typeof(string));
            dataTable.Columns.Add("Pc", typeof(string));

            // Add rows
            foreach (var detail in applicationDetails)
            {
                dataTable.Rows.Add(
                    detail.ApplicationId,
                    detail.AssignedConsumerNumber,
                    detail.BillingUnit,
                    detail.SectionId,
                    detail.SectionName,
                    detail.ApplicationDate,
                    detail.ServiceTypeId,
                    detail.ServiceTypeName,
                    detail.ConsumerCategoryId,
                    detail.ConsumerCategoryName,
                    detail.SupplyTypeId,
                    detail.SupplyTypeName,
                    detail.SubCategoryId,
                    detail.SubCategoryName,
                    detail.RequestedLoad,
                    detail.RequestedLoadUnit,
                    detail.ContractDemand,
                    detail.ContractDemandUnit,
                    detail.FirstName,
                    detail.MiddleName,
                    detail.LastName,
                    detail.FlatSurveyHouseBldg,
                    detail.Landmark,
                    detail.AddressLine1,
                    detail.VillageCity,
                    detail.Pincode,
                    detail.Mobile,
                    detail.Email,
                    detail.Phone,
                    detail.ExistingNearestConsumerNo,
                    detail.CurrentWorkflowStatus,
                    detail.CurrentWorkflowStatusId,
                    detail.CityVillageCode,
                    detail.FirstBillDate,
                    detail.Taluka,
                    detail.CircleCode,
                    detail.BillingDay,
                    detail.Pc
                );
            }

            return dataTable;
        }
        #endregion Add

        #region Common
        public async Task<WfmApprovalResponse> GetL1L2ApprovalStatus()
        {
            try
            {
                var url = $"{sysConfiguration.WFMBaseUrl}/api/v1/wfm/l1-l2-approval-status";

                var headers = new Dictionary<string, string>
                 {
                     { "Authorization", "Basic SmFpcHVyOkphaXB1ckAzMjE=" }
                 };

                var response = await restClientHelper.SendAsync(url, HttpMethod.Get, null, headers);
                var responseBody = await response.Content.ReadAsStringAsync();

                var jsonOptions = new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var apiResult = System.Text.Json.JsonSerializer.Deserialize<WfmApprovalApiResponse>(
                    responseBody, jsonOptions);

                if (apiResult == null || apiResult.data == null)
                    throw new Exception("Invalid API response");

                // Fetch DB data
                var dbData = await repository.GetMcoStatusAsync();

                // GROUP DB DATA FIRST (important)
                var dbLookup = dbData
    .Select(x =>
    {
        var type = x.GetType();

        string phaseType = type.GetProperty("phase_type")?.GetValue(x)?.ToString();
        string installationType = type.GetProperty("installation_type")?.GetValue(x)?.ToString();
        string mcoSent = type.GetProperty("mco_sent")?.GetValue(x)?.ToString();
        string mcoReceived = type.GetProperty("mco_received")?.GetValue(x)?.ToString();

        long sent = 0;
        long received = 0;

        long.TryParse(mcoSent, out sent);
        long.TryParse(mcoReceived, out received);

        return new
        {
            phase_type = phaseType,
            installation_type = installationType,
            mco_sent = sent,
            mco_received = received
        };
    })
        .GroupBy(x => new { x.phase_type, x.installation_type })
        .Select(g => new
        {
            phase_type = g.Key.phase_type,
            installation_type = g.Key.installation_type,
            mco_sent = g.Sum(x => x.mco_sent),
            mco_received = g.Sum(x => x.mco_received)
        })
        .ToDictionary(
            x => $"{x.phase_type}_{x.installation_type}",
            x => x,
            StringComparer.OrdinalIgnoreCase);

                int totalMcoSent = 0;
                int totalMcoReceived = 0;

                List<WfmApprovalItem> apiItems = new List<WfmApprovalItem>();
                Totals totals = null;

                // Extract API rows
                foreach (var element in apiResult.data)
                {
                    if (element.TryGetProperty("totals", out var totalsElement))
                    {
                        totals = System.Text.Json.JsonSerializer.Deserialize<Totals>(
                            totalsElement.GetRawText(), jsonOptions);
                        continue;
                    }

                    var item = System.Text.Json.JsonSerializer.Deserialize<WfmApprovalItem>(
                        element.GetRawText(), jsonOptions);

                    if (item != null)
                        apiItems.Add(item);
                }

                // GROUP API DATA
                var groupedApiData = apiItems
                    .GroupBy(x => new { x.installation_type, x.phase_type })
                    .Select(g => new WfmApprovalItem
                    {
                        installation_type = g.Key.installation_type,
                        phase_type = g.Key.phase_type,

                        meter_installed = g.Sum(x => Convert.ToInt32(x.meter_installed ?? "0")).ToString(),
                        l1_approved = g.Sum(x => Convert.ToInt32(x.l1_approved ?? "0")).ToString(),
                        l1_pending = g.Sum(x => Convert.ToInt32(x.l1_pending ?? "0")).ToString(),
                        l2_approved = g.Sum(x => Convert.ToInt32(x.l2_approved ?? "0")).ToString(),
                        l2_pending = g.Sum(x => Convert.ToInt32(x.l2_pending ?? "0")).ToString()
                    })
                    .ToList();

                List<WfmApprovalItem> finalItems = new List<WfmApprovalItem>();

                // Merge API + DB
                foreach (var item in groupedApiData)
                {
                    var key = $"{item.phase_type}_{item.installation_type}";

                    if (dbLookup.TryGetValue(key, out var match))
                    {
                        item.mco_sent = match.mco_sent;
                        item.mco_received = match.mco_received;
                    }
                    else
                    {
                        item.mco_sent = 0;
                        item.mco_received = 0;
                    }

                    totalMcoSent += (int)(item.mco_sent ?? 0);
                    totalMcoReceived += (int)(item.mco_received ?? 0);

                    finalItems.Add(item);
                }

                if (totals != null)
                {
                    totals.mco = new McoTotals
                    {
                        sent = totalMcoSent,
                        received = totalMcoReceived
                    };
                }

                return new WfmApprovalResponse
                {
                    status = apiResult.status,
                    code = apiResult.code,
                    data = finalItems,
                    totals = totals
                };
            }
            catch (Exception)
            {
                // Log error here if logger available
                return new WfmApprovalResponse
                {
                    status = "ERROR",
                    code = 500,
                    data = new List<WfmApprovalItem>(),
                    totals = new Totals
                    {
                        mco = new McoTotals
                        {
                            sent = 0,
                            received = 0
                        }
                    }
                };
            }
        }


        public async Task<WfmApprovalResponse> GetL1L2ApprovalStatusMonthly(DateOnly fromDate, DateOnly toDate)
        {
            try
            {
                //STEP 1: Prepare API URL
                var url = $"{sysConfiguration.WFMBaseUrl}/api/v1/wfm/l1-l2-approval-status" +
                 $"?fromDate={fromDate:yyyy-MM-dd}&toDate={toDate:yyyy-MM-dd}";

                //STEP 2: Add Authorization Header
                var headers = new Dictionary<string, string>
                {
                    { "Authorization", "Basic SmFpcHVyOkphaXB1ckAzMjE=" }
                };


                //STEP 3: Call API
                var response = await restClientHelper.SendAsync(url, HttpMethod.Get, null, headers);
                var responseBody = await response.Content.ReadAsStringAsync();

                //STEP 4: JSON Options (case insensitive)
                var jsonOptions = new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                //STEP 5: Deserialize API response
                var apiResult = System.Text.Json.JsonSerializer.Deserialize<WfmApprovalApiResponse>(
                    responseBody, jsonOptions);

                if (apiResult?.data == null)
                    throw new Exception("Invalid API response");

                //STEP 6: Fetch DB Data (MCO Data)
                var dbData = await repository.GetMcoStatusAsyncMonthly(fromDate, toDate);

                //STEP 7: Build DB Lookup Dictionary
                // IMPORTANT:
                // - Removed Month from key (DB doesn't have month)
                // - Normalized strings (to avoid mismatch due to case/space)
                var dbLookup = dbData
                    .Select(x =>
                    {
                        var type = x.GetType();

                        string phaseType = Normalize(type.GetProperty("phase_type")?.GetValue(x)?.ToString());
                        string installationType = Normalize(type.GetProperty("installation_type")?.GetValue(x)?.ToString());

                        long.TryParse(type.GetProperty("mco_sent")?.GetValue(x)?.ToString(), out long sent);
                        long.TryParse(type.GetProperty("mco_received")?.GetValue(x)?.ToString(), out long received);

                        return new
                        {
                            installation_type = installationType,
                            phase_type = phaseType,
                            mco_sent = sent,
                            mco_received = received
                        };
                    })
                    //Group in case DB has duplicate rows
                    .GroupBy(x => new { x.installation_type, x.phase_type })
                    .Select(g => new
                    {
                        g.Key.installation_type,
                        g.Key.phase_type,
                        mco_sent = g.Sum(x => x.mco_sent),
                        mco_received = g.Sum(x => x.mco_received)
                    })
                    //Convert to Dictionary for fast lookup
                    .ToDictionary(
                        x => $"{x.installation_type}_{x.phase_type}",
                        x => x,
                        StringComparer.OrdinalIgnoreCase
                    );

                //STEP 8: Extract API Data (Ignore totals block)
                List<WfmApprovalItem> apiItems = new List<WfmApprovalItem>();
                Totals totals = null;

                foreach (var element in apiResult.data)
                {
                    //Handle totals separately
                    if (element.TryGetProperty("totals", out var totalsElement))
                    {
                        totals = System.Text.Json.JsonSerializer.Deserialize<Totals>(
                            totalsElement.GetRawText(), jsonOptions);
                        continue;
                    }

                    var item = System.Text.Json.JsonSerializer.Deserialize<WfmApprovalItem>(
                        element.GetRawText(), jsonOptions);

                    if (item != null)
                        apiItems.Add(item);
                }

                //STEP 9: Group API Data (installation + phase)
                var groupedApiData = apiItems
                    .GroupBy(x => new { x.installation_type, x.phase_type })
                    .Select(g => new WfmApprovalItem
                    {
                        installation_type = g.Key.installation_type,
                        phase_type = g.Key.phase_type,

                        //Aggregate numeric values safely
                        meter_installed = g.Sum(x => SafeToInt(x.meter_installed)).ToString(),
                        l1_approved = g.Sum(x => SafeToInt(x.l1_approved)).ToString(),
                        l1_pending = g.Sum(x => SafeToInt(x.l1_pending)).ToString(),
                        l2_approved = g.Sum(x => SafeToInt(x.l2_approved)).ToString(),
                        l2_pending = g.Sum(x => SafeToInt(x.l2_pending)).ToString()
                    })
                    .ToList();

                //STEP 10: Merge API + DB Data
                int totalMcoSent = 0;
                int totalMcoReceived = 0;

                List<WfmApprovalItem> finalItems = new List<WfmApprovalItem>();

                foreach (var item in groupedApiData)
                {
                    //Normalize keys before matching
                    var key = $"{Normalize(item.installation_type)}_{Normalize(item.phase_type)}";

                    if (dbLookup.TryGetValue(key, out var match))
                    {
                        //Match found → assign values
                        item.mco_sent = match.mco_sent;
                        item.mco_received = match.mco_received;
                    }
                    else
                    {
                        //No match → set 0 (as per requirement)
                        item.mco_sent = 0;
                        item.mco_received = 0;

                        
                    }

                    totalMcoSent += (int)item.mco_sent;
                    totalMcoReceived += (int)item.mco_received;

                    finalItems.Add(item);
                }

                //STEP 11: Attach totals
                if (totals == null)
                    totals = new Totals();

                totals.mco = new McoTotals
                {
                    sent = totalMcoSent,
                    received = totalMcoReceived
                };

                //STEP 12: Return final response
                return new WfmApprovalResponse
                {
                    status = apiResult.status,
                    code = apiResult.code,
                    data = finalItems,
                    totals = totals
                };
            }
            catch (Exception)
            {
                

                return new WfmApprovalResponse
                {
                    status = "ERROR",
                    code = 500,
                    data = new List<WfmApprovalItem>(),
                    totals = new Totals
                    {
                        mco = new McoTotals
                        {
                            sent = 0,
                            received = 0
                        }
                    }
                };
            }
        }
        //Normalize string (fix case + space issues)
        private string Normalize(string value)
        {
            return value?.Trim().ToUpper();
        }

        //Safe string to int conversion
        private int SafeToInt(string value)
        {
            return int.TryParse(value, out int result) ? result : 0;
        }
        #endregion

        #region InitialAttribute
        public InitialMasterSync CallConsumer(InitialMasterSync initialMasterSync)
        {
            consumerManagementService.ModifyKnoConsumer(initialMasterSync, repository.GetConsumerNumberNSCMeterNumberExists(initialMasterSync.MeterSrno));
            return initialMasterSync;
        }

        //Without Async 
        public (string requestId, string meterNo, string responseCode, string responseMsg) AddInitialMasterCustomResponse(InitialMasterSync initialMasterDetails)
        {
            string responseCode = "MDMERR-009"; // Default error code
            string responseMsg = "Service encountered an error.";

            try
            {
                // Check if RequestId already exists → Return Duplicate Transaction
                if (repository.IsRequestIdExists(initialMasterDetails.RequestId))
                {
                    return (initialMasterDetails.RequestId, initialMasterDetails.MeterSrno,
                        "MDM-001", "Duplicate transaction.");
                }
                if (repository.SourceNSCMeterNumberExists(initialMasterDetails.MeterSrno) != "NSC")
                {
                    // Check if consumer exists in `meterinstallation` table → If not, return Consumer Not Found
                    if (!repository.IsMeterNumberExists(initialMasterDetails.MeterSrno, initialMasterDetails.AccountId))
                    {
                        return (initialMasterDetails.RequestId, initialMasterDetails.MeterSrno,
                            "MDMERR-002", "Consumer detail not found.");
                    }
                }

                // Insert Data
                string result = repository.Add(initialMasterDetails, Context.TenantID, Context.UserID);
                //return "6"
                //Akash: Need to remove if condition only check else
                if (repository.SourceNSCMeterNumberExists(initialMasterDetails.MeterSrno) != "NSC")
                {
                    if (result == "2")
                    {
                        responseCode = "MDMERR-002";
                        responseMsg = "Consumer detail not found.";
                    }
                }
                else if (result == "6")
                {
                    try
                    {
                        //TODO: Consumer: update application id from kno
                        string source = repository.SourceNSCMeterNumberExists(initialMasterDetails.MeterSrno);
                        if (source == "NSC")
                        {
                            string applicationId = repository.GetConsumerNumberNSCMeterNumberExists(initialMasterDetails.MeterSrno);

                            consumerManagementService.ModifyKnoConsumer(initialMasterDetails, applicationId);
                            ////TODO: SMS Notification Services will triggered here
                            ////Trigger SMS Notification
                            //if (IsAllowedAMISPCode(sysConfiguration.AMISPCode))
                            //{
                            //    SendSmsNotification(initialMasterDetails.MobileNumber.ToString());
                            //}
                        }
                    }
                    catch
                    {
                    }
                }
                try
                {


                    int identity = consumerManagementService.UpdateConsumer(initialMasterDetails);
                    if (identity > -1)
                    {
                        repository.UpdateInitialMasterSyncStatusWithOtherSystem(initialMasterDetails.AccountId, Context.UserID, "CONSUMER", "");
                    }
                    //Asset Update
                    repository.UpdateInitialMasterWithAsset(initialMasterDetails, 1, 1);
                    //SPM Update
                    SPMCallServices(initialMasterDetails.AccountId);
                    responseCode = "MDM-000";
                    responseMsg = "Transaction posted successfully.";
                    //TODO: SMS Notification Services will triggered here
                    //Trigger SMS Notification
                    if (IsAllowedAMISPCode(sysConfiguration.AMISPCode))
                    {

                        SendSmsNotification(initialMasterDetails.MobileNumber.ToString());
                    }

                }
                catch (Exception)
                {

                }

                try
                {
                    syncServicesMDM.ProcessMeterAddDataAsync(initialMasterDetails.MeterSrno);

                }
                catch
                {

                }
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("duplicate key value violates unique constraint"))
                {
                    responseCode = "MDM-001";
                    responseMsg = "Duplicate transaction.";
                }
                else if (ex.Message.Contains("violates foreign key constraint"))
                {
                    responseCode = "MDMERR-002";
                    responseMsg = "Consumer detail not found.";
                }
                else
                {
                    responseCode = "MDMERR-009";
                    responseMsg = "Service encountered an error: " + ex.Message;
                }
            }

            return (initialMasterDetails.RequestId, initialMasterDetails.MeterSrno, responseCode, responseMsg);
        }

        //With Async
        public async Task<(string requestId, string meterNo, string responseCode, string responseMsg)> AddInitialMasterCustomResponseAsync(InitialMasterSync initialMasterDetails)
        {
            string responseCode = "MDMERR-009";
            string responseMsg = "Service encountered an error.";

            try
            {
                //Duplicate check
                if (await repository.IsRequestIdExistsAsync(initialMasterDetails.RequestId))
                {
                    return (initialMasterDetails.RequestId,
                            initialMasterDetails.MeterSrno,
                            "MDM-001",
                            "Duplicate transaction.");
                }

                //Cache source (avoid multiple DB hits)
                string source = await repository.SourceNSCMeterNumberExistsAsync(initialMasterDetails.MeterSrno);

                //Consumer existence check
                if (source != "NSC")
                {
                    bool meterExists = await repository.IsMeterNumberExistsAsync(
                        initialMasterDetails.MeterSrno,
                        initialMasterDetails.AccountId);

                    if (!meterExists)
                    {
                        return (initialMasterDetails.RequestId,
                                initialMasterDetails.MeterSrno,
                                "MDMERR-002",
                                "Consumer detail not found.");
                    }
                }

                //CRITICAL PATH
                string result = await repository.AddAsync(
                    initialMasterDetails,
                    Context.TenantID,
                    Context.UserID);

                //Handle failure immediately
                if (result == "2")
                {
                    return (initialMasterDetails.RequestId,
                            initialMasterDetails.MeterSrno,
                            "MDMERR-002",
                            "Consumer detail not found.");
                }

                //BACKGROUND TASKS
                _ = Task.Run(async () =>
                {
                    try
                    {
                        //NSC flow
                        if (source == "NSC" && result == "6")
                        {
                            string applicationId =
                                await repository.GetConsumerNumberNSCMeterNumberExistsAsync(
                                    initialMasterDetails.MeterSrno);

                            await consumerManagementService
                                .ModifyKnoConsumerAsync(initialMasterDetails, applicationId);
                        }

                        //Consumer update
                        int identity = await consumerManagementService.UpdateConsumerAsync(initialMasterDetails);

                        if (identity > -1)
                        {
                            await repository.UpdateInitialMasterSyncStatusWithOtherSystemAsync(
                                initialMasterDetails.AccountId,
                                Context.UserID,
                                "CONSUMER",
                                "");
                        }

                        //Asset
                        await repository.UpdateInitialMasterWithAssetAsync(
                            initialMasterDetails, 1, 1);

                        //SPM
                        await SPMCallServicesAsync(initialMasterDetails.AccountId);

                        responseCode = "MDM-000";
                        responseMsg = "Transaction posted successfully.";

                        // SMS
                        if (IsAllowedAMISPCode(sysConfiguration.AMISPCode))
                        {
                            await SendSmsNotificationAsync(
                                initialMasterDetails.MobileNumber.ToString());
                        }

                        // Sync
                        await syncServicesMDM.ProcessMeterAddDataAsync(initialMasterDetails.MeterSrno);
                    }
                    catch (Exception)
                    {

                    }
                });


                //RETURN IMMEDIATELY
                return (initialMasterDetails.RequestId,
                        initialMasterDetails.MeterSrno,
                        "MDM-000",
                        "Transaction accepted for processing.");
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("duplicate key"))
                {
                    responseCode = "MDM-001";
                    responseMsg = "Duplicate transaction.";
                }
                else if (ex.Message.Contains("foreign key"))
                {
                    responseCode = "MDMERR-002";
                    responseMsg = "Consumer detail not found.";
                }
                else
                {
                    responseMsg = ex.Message;
                }
            }

            return (initialMasterDetails.RequestId,
                    initialMasterDetails.MeterSrno,
                    responseCode,
                    responseMsg);
        }

        private void SendSmsNotification(string mobileNumber)
        {
            // Validate mobile number: not null, 10 digits, numeric
            if (string.IsNullOrWhiteSpace(mobileNumber) || mobileNumber.Length != 10 || !mobileNumber.All(char.IsDigit))
            {
                //logger.LogWarning("Invalid mobile number for SMS: {MobileNumber}", mobileNumber);
                return;
            }

            try
            {
                var smsPayload = new
                {
                    to = mobileNumber,
                    body = "स्मार्ट मीटर से सम्बंधित सेवाओं हेतु https://smartapplink.uppcl.org पर UPPCL Smart ऐप डाउनलोड करें।-UPPCL"
                };

                string smsJson = JsonConvert.SerializeObject(smsPayload);

                var smsResponse = restClientHelper.PostAsync<dynamic>(
                    sysConfiguration.RJBaseUrl, // or _options.Value.SmsURL
                    smsJson
                ).GetAwaiter().GetResult();

                //logger.LogInformation("SMS sent successfully to {MobileNumber}: {Response}", mobileNumber, JsonConvert.SerializeObject(smsResponse));
            }
            catch (Exception)
            {
                //logger.LogError(ex, "SMS sending failed for mobile number: {MobileNumber}", mobileNumber);
            }
        }

        private async Task SendSmsNotificationAsync(string mobileNumber)
        {
            // Validate mobile number: not null, 10 digits, numeric
            if (string.IsNullOrWhiteSpace(mobileNumber) || mobileNumber.Length != 10 || !mobileNumber.All(char.IsDigit))
            {
                //logger.LogWarning("Invalid mobile number for SMS: {MobileNumber}", mobileNumber);
                return;
            }

            try
            {
                var smsPayload = new
                {
                    to = mobileNumber,
                    body = "स्मार्ट मीटर से सम्बंधित सेवाओं हेतु https://smartapplink.uppcl.org पर UPPCL Smart ऐप डाउनलोड करें।-UPPCL"
                };

                string smsJson = JsonConvert.SerializeObject(smsPayload);

                var smsResponse = await restClientHelper.PostAsync<dynamic>(
                    sysConfiguration.RJBaseUrl, // or _options.Value.SmsURL
                    smsJson
                ).GetAwaiter().GetResult();

                //logger.LogInformation("SMS sent successfully to {MobileNumber}: {Response}", mobileNumber, JsonConvert.SerializeObject(smsResponse));
            }
            catch (Exception)
            {
                //logger.LogError(ex, "SMS sending failed for mobile number: {MobileNumber}", mobileNumber);
            }
        }

        public (string requestId, string meterNo, string responseCode, string responseMsg) AddConversionDetailsCustomResponse(ConversionDetails conversionDetails)
        {
            string responseCode = "MDMERR-009"; // Default error code
            string responseMsg = "Service encountered an error.";

            try
            {
                // Check if RequestId already exists → Return Duplicate Transaction
                if (repository.IsTranscationIdExists(conversionDetails.TransactionId))
                {
                    return (conversionDetails.TransactionId, conversionDetails.MeterNumber,
                        "MDM-001", "Duplicate transaction.");
                }

                // Check if consumer exists in `initial Master Sync` table → If not, return Consumer Not Found
                if (!repository.CheckMeterExists(conversionDetails.MeterNumber, conversionDetails.AccountNo))
                {
                    return (conversionDetails.TransactionId, conversionDetails.MeterNumber,
                        "MDMERR-002", "Consumer detail not found.");
                }

                // Insert Data
                string result = repository.AddConversionDetails(conversionDetails, Context.TenantID, Context.UserID);

                if (result == "2")
                {
                    responseCode = "MDMERR-002";
                    responseMsg = "Consumer detail not found.";
                }
                else
                {
                    try
                    {
                        //...Need to look up (Consumer)
                        //consumerManagementService.UpdateConsumer(conversionDetails);
                        //repository.UpdateInitialMasterSyncStatusWithOtherSystem(conversionDetails.AccountId, Context.UserID, "CONSUMER", "");
                    }
                    catch { }

                    //...Need to check
                    SPMCallServices(conversionDetails.AccountNo, "PPC");

                    responseCode = "MDM-000";
                    responseMsg = "Transaction posted successfully.";
                }
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("duplicate key value violates unique constraint"))
                {
                    responseCode = "MDM-001";
                    responseMsg = "Duplicate transaction.";
                }
                else if (ex.Message.Contains("violates foreign key constraint"))
                {
                    responseCode = "MDMERR-002";
                    responseMsg = "Consumer detail not found.";
                }
                else
                {
                    responseCode = "MDMERR-009";
                    responseMsg = "Service encountered an error: " + ex.Message;
                }
            }

            return (conversionDetails.TransactionId, conversionDetails.MeterNumber, responseCode, responseMsg);
        }
        public async Task<(string requestId, string meterNo, string responseCode, string responseMsg)> AddAttributeMasterCustomResponseAsync(AttributeChange attributeChangeDetails)
        {
            string responseCode = "MDMERR-009"; // Default error code
            string responseMsg = "Service has encountered an error";

            try
            {
                // Check if RequestId already exists → Return Duplicate Transaction
                if (repository.IsRequestIdExists(attributeChangeDetails.RequestId))
                {
                    return (attributeChangeDetails.RequestId, attributeChangeDetails.MeterNumber,
                        "MDM-001", "Duplicate transaction");
                }

                // Check if consumer exists in `meterinstallation` table → If not, return Consumer Not Found
                if (!repository.CheckMeterExists(attributeChangeDetails.MeterNumber, attributeChangeDetails.AccountId))
                {
                    return (attributeChangeDetails.RequestId, attributeChangeDetails.MeterNumber,
                        "MDMERR-002", "Consumer detail not found");
                }

                (bool isSuccess, string message) = repository.AddAttributeChange(attributeChangeDetails, Context.TenantID, Context.UserID);

                if (message == "2")
                {
                    responseCode = "MDMERR-002";
                    responseMsg = "Consumer detail not found";
                }
                else if (isSuccess)
                {
                    try
                    {

                        syncServicesMDM.ProcessMeterAddDataAsync(attributeChangeDetails.MeterNumber);
                    }
                    catch
                    {

                    }
                    try
                    {
                        //SPMCallServices(attributeChangeDetails.AccountId);
                        //Call the Object SPM Service Call AttributeChange
                        SPMCallServicesAC(attributeChangeDetails.AccountId);
                    }
                    catch
                    {
                    }
                    try
                    {
                        repository.AssetCallServices(attributeChangeDetails.AccountId, attributeChangeDetails.MeterNumber);
                        repository.UpdateInitialMasterSyncStatusWithOtherSystem(attributeChangeDetails.AccountId, Context.UserID, "ASSET", "");
                    }
                    catch
                    {
                    }
                    //----------------SOM---------------

                    if (attributeChangeDetails.Type == "LOADCHANGE")
                    {

                        try
                        {
                            DataTable dt = repository.SOMCallServicesAsync(
                                attributeChangeDetails.MeterNumber,
                                attributeChangeDetails.Type,
                                attributeChangeDetails.ChangeValue);

                            if (dt != null && dt.Rows.Count > 0)
                            {
                                DataRow row = dt.Rows[0];

                                bool replacementRequired =
                                    Convert.ToString(row["replacement_required"])
                                        .Equals("TRUE", StringComparison.OrdinalIgnoreCase);

                                if (replacementRequired)
                                {
                                    await CallLoadExtensionApi(attributeChangeDetails, row);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                        }
                    }

                    //----------------END SOM---------------
                    try
                    {
                        consumerManagementService.UpdateConsumer(
                            repository.GetInitialMasterSync(attributeChangeDetails.AccountId, attributeChangeDetails.MeterNumber)
                        );
                        repository.UpdateInitialMasterSyncStatusWithOtherSystem(attributeChangeDetails.AccountId, Context.UserID, "CONSUMER", "");
                    }
                    catch { }


                    responseCode = "MDM-000";
                    responseMsg = "Transaction posted successfully";
                }
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("duplicate key value violates unique constraint"))
                {
                    responseCode = "MDM-001";
                    responseMsg = "Duplicate transaction";
                }
                else if (ex.Message.Contains("violates foreign key constraint"))
                {
                    responseCode = "MDMERR-002";
                    responseMsg = "Consumer detail not found";
                }
                else
                {
                    responseCode = "MDMERR-009";
                    responseMsg = "Service has encountered an error: " + ex.Message;
                }
            }

            return (attributeChangeDetails.RequestId, attributeChangeDetails.MeterNumber, responseCode, responseMsg);
        }

        #region SOM API       

        private async Task CallLoadExtensionApi(AttributeChange attributeChangeDetails, DataRow row)
        {
            string accessToken = "";

            try
            {
                accessToken = await GetAccessTokenAsync();
            }
            catch
            {
                return;
            }

            string apiUrl = _configuration["LoadExtensionApi:Url"];

            string meterType = Convert.ToString(row["required_meter_code"]);

            if (meterType.StartsWith("1Ph", StringComparison.OrdinalIgnoreCase))
                meterType = meterType.Substring(3);

            if (meterType.StartsWith("3Ph", StringComparison.OrdinalIgnoreCase))
                meterType = meterType.Substring(3);

            var request = new SOMLoadExtensionRequest
            {
                kno = attributeChangeDetails.AccountId,
                amisp = _configuration["LoadExtensionApi:AmispCode"],
                meterno = Convert.ToString(row["meter_no"]),
                requestid = attributeChangeDetails.RequestId,
                netmeterflag = Convert.ToString(row["netmeterflag"]),
                newmetertype = meterType,
                applicationid = attributeChangeDetails.RequestId,
                newmeterphase = Convert.ToString(row["required_phase"]),
                newsanctionload = Convert.ToDecimal(row["new_load"]),
                smrtmtrconsumer = "Yes",
                existingmeterphase = Convert.ToString(row["current_phase"]),
                existingsanctionload = Convert.ToDecimal(row["old_load"]),
                loadextentionreduction = Convert.ToString(row["loadextensionreduction"])
            };

            var client = _httpClientFactory.CreateClient();

            client.DefaultRequestHeaders.Clear();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            var requestJson = JsonConvert.SerializeObject(request);
            var content = new StringContent(requestJson, Encoding.UTF8, "application/json");

            HttpResponseMessage response = await client.PostAsync(apiUrl, content);
            string responseContent = await response.Content.ReadAsStringAsync();

            string status = response.IsSuccessStatusCode ? "SUCCESS" : "FAILED";

            
            bool isSaved = await repository.SaveLoadExtensionTicket(
    attributeChangeDetails.RequestId,
    request.meterno,
    requestJson,
    responseContent,
    status,
    ((int)response.StatusCode).ToString()
);

            if (!isSaved)
            {
                //_logger.LogWarning(
                //    "Failed to save LoadExtension ticket for RequestId: {RequestId}",
                //    attributeChangeDetails.RequestId
                //);
            }
        }

        private async Task<string> GetAccessTokenAsync()
        {
            try
            {
                var url = _configuration["LoadExtensionApi:TokenUrl"];

                var requestBody = new
                {
                    UserName = _configuration["LoadExtensionApi:Username"],
                    Password = _configuration["LoadExtensionApi:Password"]
                };

                var client = _httpClientFactory.CreateClient();

                var json = JsonConvert.SerializeObject(requestBody);

                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(url, content);

                var responseContent = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception(
                        $"Token API failed. StatusCode: {response.StatusCode}, Response: {responseContent}");
                }

                var tokenResponse = JsonConvert.DeserializeObject<SOMResponse>(responseContent);

                if (tokenResponse == null || string.IsNullOrEmpty(tokenResponse.Token))
                {
                    throw new Exception("Access token not found in response.");
                }

                //await _repository.SaveTokenToDatabaseAsync(
                //    tokenResponse.AccessToken,
                //    tokenResponse.ExpiresIn
                //);

                //_logger.LogInformation(
                //    "Token generated successfully. Expires in {0} seconds",
                //    tokenResponse.ExpiresIn);

                return tokenResponse.Token;
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "Error fetching access token.");
                throw;
            }
        }
        #endregion


        public (string requestId, string meterNo, string responseCode, string responseMsg) MultiplyingFactorSyncCustomResponse(MultiplyingFactorSync attributeChangeDetails)
        {
            string responseCode = "MDMERR-009"; 
            string responseMsg = "Service has encountered an error";

            try
            {
                if (repository.TransactionIdExists(attributeChangeDetails.TransactionId))
                {
                    return (attributeChangeDetails.TransactionId, attributeChangeDetails.MeterNumber,
                        "MDM-001", "Duplicate transaction");
                }
                if (!repository.CheckMeterExists(attributeChangeDetails.MeterNumber, attributeChangeDetails.AccountNo))
                {
                    return (attributeChangeDetails.TransactionId, attributeChangeDetails.MeterNumber,
                        "MDMERR-002", "Consumer detail not found");
                }

                (bool isSuccess, string message) = repository.MultiplyingFactorSync(attributeChangeDetails, Context.TenantID, Context.UserID);               
                if (isSuccess)
                { 
                    responseCode = "MDM-000";
                    responseMsg = "Transaction posted successfully";
                }
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("duplicate key value violates unique constraint"))
                {
                    responseCode = "MDM-001";
                    responseMsg = "Duplicate transaction";
                }
                else if (ex.Message.Contains("violates foreign key constraint"))
                {
                    responseCode = "MDMERR-002";
                    responseMsg = "Consumer detail not found";
                }
                else
                {
                    responseCode = "MDMERR-009";
                    responseMsg = "Service has encountered an error: " + ex.Message;
                }
            }

            return (attributeChangeDetails.TransactionId, attributeChangeDetails.MeterNumber, responseCode, responseMsg);
        }


        #endregion InitialAttribute
        public (string requestId, string meterNo, string responseCode, string responseMsg) AddInitialMasterSMToSM(InitialMasterSyncSM initialMasterDetails)
        {
            string responseCode = "MDMERR-009"; // Default error code
            string responseMsg = "Service encountered an error.";

            try
            {
                // Check if RequestId already exists → Return Duplicate Transaction
                if (repository.IsRequestIdExistsInSM(initialMasterDetails.Param1))
                {
                    return (initialMasterDetails.Param1, initialMasterDetails.NewMtrNumber,
                        "MDM-001", "Duplicate transaction.");
                }

                // Check if consumer exists in `meterinstallation` table → If not, return Consumer Not Found
                if (!repository.IsMeterNumberExists(initialMasterDetails.NewMtrNumber, initialMasterDetails.AccountId))
                {
                    return (initialMasterDetails.Param1, initialMasterDetails.NewMtrNumber,
                        "MDMERR-002", "Consumer detail not found.");
                }

                // Insert Data
                string result = repository.AddSMToSM(initialMasterDetails, Context.TenantID, Context.UserID);

                if (result == "2")
                {
                    responseCode = "MDMERR-002";
                    responseMsg = "Consumer detail not found.";
                }
                else
                {
                    try
                    {
                        //consumerManagementService.UpdateConsumer(initialMasterDetails);
                        //repository.UpdateInitialMasterSyncStatusWithOtherSystem(initialMasterDetails.AccountId, Context.UserID, "CONSUMER", "");
                    }
                    catch { }

                    //SPMCallServices(initialMasterDetails.AccountId);

                    responseCode = "MDM-000";
                    responseMsg = "Transaction posted successfully.";
                }
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("duplicate key value violates unique constraint"))
                {
                    responseCode = "MDM-001";
                    responseMsg = "Duplicate transaction.";
                }
                else if (ex.Message.Contains("violates foreign key constraint"))
                {
                    responseCode = "MDMERR-002";
                    responseMsg = "Consumer detail not found.";
                }
                else
                {
                    responseCode = "MDMERR-009";
                    responseMsg = "Service encountered an error: " + ex.Message;
                }
            }

            return (initialMasterDetails.Param1, initialMasterDetails.NewMtrNumber, responseCode, responseMsg);
        }

        #region JBVVNL

        //------------------------Attribute Change Service Layer----------
        public async Task ServiceAttributeData(List<AttributeChangeRequest> attributeChanges, int tenantId, int userId, string appid)
        {
            var errors = new List<string>();
            foreach (var req in attributeChanges)
            {
                if (repository.ISOnbordingRequestIdExists(req.RequestID))
                {
                    errors.Add("Duplicate transaction");
                }
                if (!repository.ISOnboradingCheckMeterExists(req.meterNo, req.accountNo))
                {
                    errors.Add("Consumer detail not found");
                }
                if (req.RequestID <= 0) errors.Add("RequestID is mandatory");
                if (string.IsNullOrWhiteSpace(req.accountNo))
                {
                    errors.Add("'Account ID' is required.");
                }
                if (string.IsNullOrWhiteSpace(req.attributeType) || req.attributeType.Length > 30)
                    errors.Add("'Type' is required and must be at most 30 characters.");

                if (string.IsNullOrWhiteSpace(req.effectiveDate))
                {
                    errors.Add("'Effective Date' is required in format yyyy-MM-dd HH:mm:ss.");
                }
                else if (!DateTime.TryParseExact(
                            req.effectiveDate,
                            "yyyy-MM-dd HH:mm:ss",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out _))
                {
                    errors.Add("'Effective Date' must be in format yyyy-MM-dd HH:mm:ss.");
                }
                ValidateRequiredString(req.newAttributeValue, "newAttributeValue", errors);
                bool skipValidationEmailMobile = appid == "EmailIDChange" || appid == "MobileNoChange";
                if (!skipValidationEmailMobile)
                {
                    ValidateRequiredString(req.oldAttributeValue, "oldAttributeValue", errors);
                }
                // ValidateRequiredString(req.oldAttributeValue, "oldAttributeValue", errors);             

                ValidateRequiredString(req.meterNo, "meterNo", errors);

                if (appid == "CategoryChange" || appid == "PhaseChange" || appid == "LoadChange" || appid == "MFChange")
                {
                    if (req.kva <= 0 || req.kvah <= 0 || req.kwh <= 0 || req.md_kw <= 0)
                    {
                        errors.Add("For CategoryChange/PhaseChange/LoadChange/MFChange: Kva, Kvah, Kwh and Md_kw are mandatory.");
                    }
                }

                if (appid == "OwnershipChange" || appid == "AddressCorrection" || appid == "LoadUnitChange" || appid == "LoadChange")
                {
                    if (string.IsNullOrWhiteSpace(req.newAttributeValue1))
                        errors.Add("'newAttributeValue1' is required.");

                    if (string.IsNullOrWhiteSpace(req.oldAttributeValue1))
                        errors.Add("'oldAttributeValue1' is required.");
                }


                if (appid == "MFChange")
                {
                    if (string.IsNullOrWhiteSpace(req.ExternalCTRatio))
                        errors.Add("'ExternalCTRatio' is required.");

                    if (string.IsNullOrWhiteSpace(req.oldExternalCTRatio))
                        errors.Add("'oldExternalCTRatio' is required.");

                    if (string.IsNullOrWhiteSpace(req.ExternalPTRatio))
                        errors.Add("'ExternalPTRatio' is required.");

                    if (string.IsNullOrWhiteSpace(req.oldExternalPTRatio))
                        errors.Add("'oldExternalPTRatio' is required.");

                    if (string.IsNullOrWhiteSpace(req.MeterCTRatio))
                        errors.Add("'MeterCTRatio' is required.");

                    if (string.IsNullOrWhiteSpace(req.oldMeterCTRatio))
                        errors.Add("'oldMeterCTRatio' is required.");

                    if (string.IsNullOrWhiteSpace(req.MeterPTRatio))
                        errors.Add("'MeterPTRatio' is required.");

                    if (string.IsNullOrWhiteSpace(req.oldMeterPTRatio))
                        errors.Add("'oldMeterPTRatio' is required.");
                }


                // Save each record if no errors for this req
                if (errors.Count == 0)
                {
                    await repository.SaveDataAttributeChangeAsync(req, tenantId, userId);
                }
            }

            if (errors.Count > 0)
            {
                throw new ArgumentException(string.Join(" | ", errors));
            }
        }

        //Onboading Consumer Validation
        public async Task ServiceOnboardingData(OnboardingRequestPayload payload, int tenantId, int userId)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(payload.TransactionId))
                errors.Add("TransactionId is mandatory");

            foreach (var req in payload.OnboardingRequest)
            {
                errors.AddRange(ValidateMandatory(req));
            }

            if (errors.Any())
                throw new ArgumentException(string.Join(" | ", errors));

            // If no errors, save data
            foreach (var req in payload.OnboardingRequest)
            {
                await repository.SaveDataOnboardingAsync(req, tenantId, userId);
            }
        }


        private List<string> ValidateMandatory(OnboardingRequest req)
        {
            var errors = new List<string>();

            // -------------------------------------
            // NUMERIC MANDATORY FIELDS
            // -------------------------------------
            if (req.RequestID <= 0) errors.Add("RequestID is mandatory");
            if (req.DivisionID <= 0) errors.Add("DivisionID is mandatory");
            if (req.SubDivisionID <= 0) errors.Add("SubDivisionID is mandatory");
            if (req.SectionID <= 0) errors.Add("SectionID is mandatory");

            if (req.ContractDemand <= 0) errors.Add("ContractDemand is mandatory");
            if (req.SanctionLoad <= 0) errors.Add("SanctionLoad is mandatory");

            //ValidateRequiredFloat(req.Latitude, "Latitude", errors);
            //ValidateRequiredFloat(req.Longitude, "Longitude", errors);

            ValidateRequiredIsoDate(req.MeterInstallationDate, "MeterInstallationDate", errors);

            ValidateRequiredFloat(req.MultiplyingFactor, "MultiplyingFactor", errors);
            if (req.MeterRecycleUnit <= 0) errors.Add("MeterRecycleUnit is mandatory");

            //ValidateRequiredDouble(req.TotalImportkvah, "TotalImportkvah", errors);
            //ValidateRequiredDouble(req.TotalImportkva, "TotalImportkva", errors);
            //ValidateRequiredDouble(req.TotalImportkw, "TotalImportkw", errors);

            // CONDITIONAL IMPORT VALIDATION (based on MeterType table)
            ValidateImportParameters(req, errors); // NEW BLOCK ADDED

            // STRING MANDATORY FIELDS
            ValidateRequiredString(req.UtilityCode, "UtilityCode", errors);
            ValidateRequiredString(req.AccountNo, "AccountNo", errors);
            ValidateRequiredString(req.ServiceType, "ServiceType", errors);

            ValidateRequiredString(req.FeederCode, "FeederCode", errors);
            ValidateRequiredString(req.DTCode, "DTCode", errors);
            ValidateRequiredString(req.AreaType, "AreaType", errors);

            ValidateRequiredString(req.EffectiveFromDate, "EffectiveFromDate", errors);
            ValidateRequiredString(req.ConsumerName, "ConsumerName", errors);
            ValidateRequiredString(req.Address1, "Address1", errors);
            ValidateRequiredString(req.Address2, "Address2", errors);
            ValidateRequiredString(req.MobileNumber, "MobileNumber", errors);
            ValidateRequiredString(req.Category, "Category", errors);
            ValidateRequiredString(req.CategoryCode, "CategoryCode", errors);

            ValidateRequiredString(req.PhaseType, "PhaseType", errors);
            ValidateRequiredString(req.LoadUnit, "LoadUnit", errors);
            ValidateRequiredString(req.AccountStatus, "AccountStatus", errors);
            ValidateRequiredString(req.ConsumerType, "ConsumerType", errors);
            ValidateRequiredString(req.PrivilegeGroup, "PrivilegeGroup", errors);

            ValidateRequiredString(req.GovtConsumerFlag, "GovtConsumerFlag", errors);
            ValidateRequiredString(req.PostalAddress, "PostalAddress", errors);

            ValidateRequiredString(req.NetMetering, "NetMetering", errors);
            ValidateRequiredString(req.TOD, "TOD", errors);

            ValidateRequiredString(req.MeterNumber, "MeterNumber", errors);
            ValidateRequiredString(req.MeterMake, "MeterMake", errors);
            ValidateRequiredString(req.MeterType, "MeterType", errors);
            ValidateRequiredString(req.MeterPhase, "MeterPhase", errors);

            ValidateRequiredString(req.MeterBodySealNo, "MeterBodySealNo", errors);
            ValidateRequiredString(req.MeterTerminalSealNo, "MeterTerminalSealNo", errors);

            //ValidateRequiredString(req.OldMeterInstalled, "OldMeterInstalled", errors);

            // REMOVED: ALWAYS mandatory CT/PT ratio validation
            // Because CT/PT is NOT required for MeterType 0 or 1.

            // ValidateRequiredString(req.ExternalCTRatio, "ExternalCTRatio", errors);
            // ValidateRequiredString(req.ExternalPTRatio, "ExternalPTRatio", errors);


            if (string.IsNullOrWhiteSpace(req.ED))
                errors.Add("ED is mandatory");

            // CONDITIONAL: SERVICE TYPE = 1
            if (req.ServiceType.Equals("1", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(req.ReplacementReason))
                    errors.Add("ReplacementReason is mandatory for ServiceType=1");

                if (string.IsNullOrWhiteSpace(req.ReplacementInitiatedBy))
                    errors.Add("ReplacementInitiatedBy is mandatory for ServiceType=1");

                if (req.OldMeterInstalled.Equals("1", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(req.OldMeterNumber))
                        errors.Add("OldMeterNumber is mandatory when OldMeterInstalled=1");

                    if (string.IsNullOrWhiteSpace(req.OldMeterMake))
                        errors.Add("OldMeterMake is mandatory when OldMeterInstalled=1");

                    if (string.IsNullOrWhiteSpace(req.OldMeterPhase))
                        errors.Add("OldMeterPhase is mandatory when OldMeterInstalled=1");

                    if (string.IsNullOrWhiteSpace(req.OldMeterReadNote))
                        errors.Add("OldMeterReadNote is mandatory when OldMeterInstalled=1");
                }
            }

            // NEW: CT/PT VALIDATION BASED ON MeterType
            // Added as per your request
            ValidateCtPtRatios(req, errors); //ADDED

            return errors;
        }
        // NEW FUNCTION: Validate import KW, KVA, KVAH based on MeterType mapping table
        private void ValidateImportParameters(OnboardingRequest req, List<string> errors)
        {
            int mType = int.TryParse(req.MeterType, out var mt) ? mt : -1;

            // Always mandatory
            ValidateRequiredDouble(req.TotalImportkwh, "TotalImportkwh", errors);

            // MeterType 2 & 3 require all parameters
            if (mType == 2 || mType == 3)
            {
                ValidateRequiredDouble(req.TotalImportkvah, "TotalImportkvah", errors);
                ValidateRequiredDouble(req.TotalImportkw, "TotalImportkw", errors);
                ValidateRequiredDouble(req.TotalImportkva, "TotalImportkva", errors);
            }
        }
        // ADDED: Clean CT/PT validation logic
        private void ValidateCtPtRatios(OnboardingRequest req, List<string> errors)
        {
            // Parse MeterType safely
            int meterType = -1;
            int.TryParse(req.MeterType, out meterType);

            switch (meterType)
            {
                case 0: // SinglePhaseWC
                case 1: // ThreePhaseWC
                        // No CT/PT required
                    break;

                case 3: // LTCT Meter (CT required, PT not required)
                    if (string.IsNullOrWhiteSpace(req.ExternalCTRatio))
                        errors.Add("ExternalCTRatio is mandatory for LTCT meters");

                    //if (string.IsNullOrWhiteSpace(req.MeterCTRatio))
                    //    errors.Add("MeterCTRatio is mandatory for LTCT meters");
                    break;

                case 2: // HTCTPT Meter (CT & PT required)
                    if (string.IsNullOrWhiteSpace(req.ExternalCTRatio))
                        errors.Add("ExternalCTRatio is mandatory for HTCTPT meters");

                    if (string.IsNullOrWhiteSpace(req.ExternalPTRatio))
                        errors.Add("ExternalPTRatio is mandatory for HTCTPT meters");

                    //if (string.IsNullOrWhiteSpace(req.MeterCTRatio))
                    //    errors.Add("MeterCTRatio is mandatory for HTCTPT meters");

                    //if (string.IsNullOrWhiteSpace(req.MeterPTRatio))
                    //    errors.Add("MeterPTRatio is mandatory for HTCTPT meters");
                    break;

                default:
                    errors.Add("Invalid MeterType. Allowed values: 0,1,2,3");
                    break;
            }
        }

        private void ValidateRequiredIsoDate(string value, string fieldName, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                errors.Add($"{fieldName} is mandatory");
                return;
            }

            // Try to parse using ISO format "yyyy-MM-ddTHH:mm:ss"
            if (!DateTime.TryParseExact(
                    value,
                    "yyyy-MM-ddTHH:mm:ss",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out _))
            {
                errors.Add($"{fieldName} must be in ISO format yyyy-MM-ddTHH:mm:ss");
            }
        }

        private void ValidateRequiredInt(int? value, string fieldName, List<string> errors)
        {
            if (!value.HasValue) // null only invalid
                errors.Add($"{fieldName} is mandatory");
        }

        private void ValidateRequiredFloat(float? value, string fieldName, List<string> errors)
        {
            if (!value.HasValue) // null only invalid
                errors.Add($"{fieldName} is mandatory");
        }

        private void ValidateRequiredDouble(double? value, string fieldName, List<string> errors)
        {
            if (!value.HasValue)
                errors.Add($"{fieldName} is mandatory");
        }

        private void ValidateRequiredDecimal(decimal? value, string fieldName, List<string> errors)
        {
            if (!value.HasValue)
                errors.Add($"{fieldName} is mandatory");
        }

        private void ValidateRequiredString(string value, string fieldName, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(value)) // "" or null is invalid
                errors.Add($"{fieldName} is mandatory");
        }


        public async Task ServiceToDbAsync(string transactionId, string requestPayload, string responsePayload, string ChangeType)
        {
            await repository.SaveToDbAsync(transactionId, requestPayload, responsePayload, ChangeType);
        }
        public async Task<object> ProcessInitialConsumerSyncResponseAsync(string accessToken)
        {
            try
            {
                //var tokenData = await authService.GetAccessTokenAsync();
                //var accessToken = tokenData.AccessToken;

                var result = await SendInitialConsumerSyncResponseAsync(accessToken);
                return result;
            }
            catch (Exception)
            {
                //logger.LogError(ex, "Error sending Initial Consumer Sync Response.");
                throw; // rethrow so controller can return 500
            }
        }

        public async Task<string> SendInitialConsumerSyncResponseAsync(string accessToken)
        {
            // Step 1: Get all consumers from repository
            var accountNumbers = repository.GetAllConsumers();
            if (accountNumbers == null || accountNumbers.Count == 0)
                return "No account numbers found.";

            // Step 2: Build payload
            string transactionId = Guid.NewGuid().ToString();
            var payload = new
            {
                TransactionID = transactionId,
                OnboardingResponse = accountNumbers.Select((acc, idx) => new
                {
                    RequestID = (52113200000001 + idx).ToString(),
                    AccountNo = acc,
                    ServiceType = "0",
                    ResultCode = "0",
                    ResultCodeDescription = "SUCCESS",
                    UtilityCode = "AMISP4"
                }).ToList()
            };

            // Step 3: Prepare HTTP client with Authorization header
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            // Step 4: Serialize payload and send POST request
            var requestBody = System.Text.Json.JsonSerializer.Serialize(payload);
            var httpContent = new StringContent(requestBody, Encoding.UTF8, "application/json");

            var apiResponse = await httpClient.PostAsync(sysConfiguration.RJBaseUrl, httpContent);

            // Step 5: Handle API response
            if (!apiResponse.IsSuccessStatusCode)
                return $"External API call failed: {apiResponse.StatusCode}";

            //  Update DB for each account number after success
            foreach (var acc in accountNumbers)
            {
                repository.UpdateOnboardingStatus(acc);
            }

            return await apiResponse.Content.ReadAsStringAsync();
        }

        //New Added:
        public Task<List<CommunicationLog>> GetPendingRequestsAsync(string changeType, string status)
        {
            return repository.GetPendingRequestsRepositoryAsync(changeType, status);
        }

        public Task UpdateStatusAsync(int id, string status, string responsePayload, bool isRequired = true)
        {
            return repository.UpdateStatusRepositoryAsync(id, status, responsePayload, isRequired);
        }

        public Task<List<OnboardingRequest>> getDataRequestOnBoardingAsync(string status)
        {
            return repository.GetOnbordingRequestsRepositoryAsync(status);
        }

        public async Task<string> ProcessOnboardingRequestAsync(OnboardingRequest request)
        {
            try
            {
                if (request == null)
                    return "Failed: Request is null";

                //  Step 1: Map to Consumer
                var consumer = _mapper.Map<Consumer>(request);
                //Under UpdateConsumerAsync method it will check if consumer exist or not
                await consumerManagementService.UpdateConsumerAsync(consumer);

                //  Step 2: Map to Meter
                var meter = _mapper.Map<Meter>(request);
                //Under UpdateMeterInstallationAsync method it will check if meter exist or not
                await repository.UpdateMeterAsync(meter);

                //  Step 3: Map to MeterInstallation
                //Under UpdateMeterInstallationAsync method it will check if meter installation exist or not
                var meterInstallation = _mapper.Map<MeterInstallation>(request);
                await repository.UpdateMeterInstallationAsync(meterInstallation);

                return $"Processed: Consumer {request.AccountNo}, Meter {request.MeterNumber} mapped & saved.";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ProcessOnboardingRequestAsync] Error: {ex.Message}");
                return $"Failed: {ex.Message}";
            }
        }
        public async Task UpdateConsumerOnboadingOperation(string AccountId)
        {
            await repository.UpdateConsumerOnboadingRepositoryAsync(AccountId);
        }

        //Service Method - WFM KNO Update
        public OperationResults<List<WfmRecord>> UpdateKnoToWfm(string data, int userId)
        {
            var result = new OperationResults<List<WfmRecord>>();
         
            try
            {
                var response = restClientHelper
                    .SPMPostAsync<WfmResponse>(
                        $"{sysConfiguration.WFMBaseUrl}/api/v1/knoupdate-from-mdm/kno-update",
                        data
                    ).Result;
                var records = response?.records;

                if (records != null && records.Any())
                {
                    foreach (var record in records)
                    {
                        if (!string.IsNullOrEmpty(record.applicationid))
                        {
                            repository.SaveToDbWFMKNOAsync(record.applicationid, data, record, "WFMKNO", record.status);

                            //repository.UpdateInitialMasterSyncStatusWithOtherSystem(
                            //    record.consumerno,
                            //    userId,
                            //    "WFM-KNO",
                            //    $"WFM Response: {record.status} - {record.error}"
                            //);
                        }
                    }
                    result.Data = records;
                    result.Success = true;
                    result.StatusCode = 200;
                }
                else
                {
                    result.Data = new List<WfmRecord>();
                    result.Success = false;
                    result.ErrorMessage = "No records returned from WFM";
                    result.StatusCode = 404;
                }
            }
            catch (AggregateException ex)
            {
                var errorMessages = ex.InnerExceptions.Select(e => e.Message).ToList();

                result.Data = new List<WfmRecord>();
                result.Success = false;
                result.ErrorMessage = string.Join("; ", errorMessages);
                result.StatusCode = 500;
            }
            catch (Exception ex)
            {
                result.Data = new List<WfmRecord>();
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.StatusCode = 500;
            }
            return result;
        }
        #endregion JBVVNL

        #region Utility


        //Call the utility url method
        public AmispResponse GetRJDetailAsync(string data, int userId)
        {
            var response = new AmispResponse();

            try
            {
                // Fetch response from API asynchronously
                dynamic consumerRegistration = restClientHelper.RJPostAsync(
                    $"{sysConfiguration.RJBaseUrl}/PushMCOData_Single", data);

                if (consumerRegistration != null)
                {
                    // Check if the dynamic response contains the necessary properties
                    if (consumerRegistration.TokenNo != null)
                    {
                        response.TransactionID = consumerRegistration.TokenNo;
                        response.Status = consumerRegistration.Status;
                        response.ErrorMessage = consumerRegistration.ErrorMessage ?? string.Empty;

                        string statusMessage = consumerRegistration.Status.Equals("Success", StringComparison.OrdinalIgnoreCase)
                            ? "Success"
                            : $"Fail: {consumerRegistration.ErrorMessage}";

                        //.... Update Initial Master Sync Status
                        repository.UpdateInitialMasterSyncStatusWithOtherSystem(
                            consumerRegistration.TokenNo, userId, "Utility", $"Utility Response: {statusMessage}");
                    }
                    else
                    {
                        response.Status = "Fail";
                        response.ErrorMessage = "Invalid TokenNo received in response.";
                    }
                }
                else
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "No data received from SPM API.";
                }
            }
            catch (Exception ex)
            {
                response.Status = "Fail";
                response.ErrorMessage = $"Unexpected error: {ex.Message}";
                Console.WriteLine($"Unexpected error: {ex.Message}");
            }

            return response;
        }
        //get the data from table InitilaMasterRJ
        public AmispResponse RJCallServicesAsync(string mtrno)
        {
            var result = new AmispResponse();
            try
            {
                // Initialize the InitialMasterRJ object
                var initialMasterRJ = new InitialMasterRJ();

                // Fetch the data from the repository
                DataTable dt = repository.GetInitialMasterRJMeterNo(mtrno, Context.TenantID, Context.UserID);

                // Check if the DataTable has any rows
                if (dt.Rows.Count > 0)
                {
                    // Assuming the first row contains the data you need
                    DataRow row = dt.Rows[0];

                    // Assign values from the DataRow to the initialMasterRJ object
                    initialMasterRJ.ConsumerNo = row["consumerno"] != DBNull.Value
                                                  ? Convert.ToInt64(row["consumerno"])
                                                  : (long?)null;
                    initialMasterRJ.KNO = row["kno"] != DBNull.Value
                                          ? Convert.ToInt64(row["kno"])
                                          : 0;
                    initialMasterRJ.ConnectionType = row["connectiontype"]?.ToString();
                    initialMasterRJ.MeterNO = row["meterno"]?.ToString();
                    initialMasterRJ.MeterMake = row["metermake"]?.ToString();
                    initialMasterRJ.MeterInstallationType = row["meterinstallationtype"]?.ToString();
                    initialMasterRJ.OldMeterStatus = row["oldmeterstatus"]?.ToString();
                    initialMasterRJ.InstallationDate = row["installationdate"] != DBNull.Value
                                                      ? Convert.ToDateTime(row["installationdate"])
                                                      : DateTime.Now;
                    initialMasterRJ.OldMeterNo = row["oldmeterno"]?.ToString();
                    initialMasterRJ.OldMtrMake = row["oldmtrmake"]?.ToString();
                    initialMasterRJ.OldMF = row["oldmf"] != DBNull.Value
                                            ? Convert.ToDecimal(row["oldmf"])
                                            : (decimal?)null;
                    initialMasterRJ.NewCTRN = row["newctrn"] != DBNull.Value
                                              ? Convert.ToDecimal(row["newctrn"])
                                              : 0;
                    initialMasterRJ.NewCTRD = row["newctrd"] != DBNull.Value
                                              ? Convert.ToDecimal(row["newctrd"])
                                              : 0;
                    initialMasterRJ.OldMeter_CURRENT_KWH = row["oldmetercurrentkwh"] != DBNull.Value
                                                            ? Convert.ToDecimal(row["oldmetercurrentkwh"])
                                                            : 0;
                    initialMasterRJ.OldMeter_CURRENT_KVAH = row["oldmetercurrentkvah"] != DBNull.Value
                                                             ? Convert.ToDecimal(row["oldmetercurrentkvah"])
                                                             : (decimal?)null;
                    initialMasterRJ.OldMeter_CURRENT_KVA = row["oldmetercurrentkva"] != DBNull.Value
                                                           ? Convert.ToDecimal(row["oldmetercurrentkva"])
                                                           : (decimal?)null;
                    initialMasterRJ.NewMeter_CURRENT_KWH = row["newmetercurrentkwh"] != DBNull.Value
                                                            ? Convert.ToDecimal(row["newmetercurrentkwh"])
                                                            : 0;
                    initialMasterRJ.NewMeter_CURRENT_KVAH = row["newmetercurrentkvah"] != DBNull.Value
                                                             ? Convert.ToDecimal(row["newmetercurrentkvah"])
                                                             : (decimal?)null;
                    initialMasterRJ.NewMeter_CURRENT_KVA = row["newmetercurrentkva"] != DBNull.Value
                                                           ? Convert.ToDecimal(row["newmetercurrentkva"])
                                                           : (decimal?)null;
                    initialMasterRJ.TENDER_NO = row["tenderno"]?.ToString();
                    initialMasterRJ.OldMtrExKwh = row["oldmtrexkwh"] != DBNull.Value
                                                  ? Convert.ToDecimal(row["oldmtrexkwh"])
                                                  : 0;
                    initialMasterRJ.OldMtrExKvah = row["oldmtrexkvah"] != DBNull.Value
                                                   ? Convert.ToDecimal(row["oldmtrexkvah"])
                                                   : (decimal?)null;
                    initialMasterRJ.OldMtrExKva = row["oldmtrexkva"] != DBNull.Value
                                                  ? Convert.ToDecimal(row["oldmtrexkva"])
                                                  : (decimal?)null;
                    initialMasterRJ.NewMtrExKwh = row["newmtrexkwh"] != DBNull.Value
                                                  ? Convert.ToDecimal(row["newmtrexkwh"])
                                                  : 0;
                    initialMasterRJ.NewMtrExKvah = row["newmtrexkvah"] != DBNull.Value
                                                   ? Convert.ToDecimal(row["newmtrexkvah"])
                                                   : (decimal?)null;
                    initialMasterRJ.NewMtrExKva = row["newmtrexkva"] != DBNull.Value
                                                  ? Convert.ToDecimal(row["newmtrexkva"])
                                                  : (decimal?)null;
                    initialMasterRJ.AMISPName = row["amispname"]?.ToString();
                    initialMasterRJ.OldMeterTOD1 = row["oldmetertod1"] != DBNull.Value
                                                   ? Convert.ToDecimal(row["oldmetertod1"])
                                                   : (decimal?)null;
                    initialMasterRJ.OldMeterTOD2 = row["oldmetertod2"] != DBNull.Value
                                                   ? Convert.ToDecimal(row["oldmetertod2"])
                                                   : (decimal?)null;
                    initialMasterRJ.OldMeterTOD3 = row["oldmetertod3"] != DBNull.Value
                                                   ? Convert.ToDecimal(row["oldmetertod3"])
                                                   : (decimal?)null;
                    initialMasterRJ.NewMeterTOD1 = row["newmetertod1"] != DBNull.Value
                                                   ? Convert.ToDecimal(row["newmetertod1"])
                                                   : (decimal?)null;
                    initialMasterRJ.NewMeterTOD2 = row["newmetertod2"] != DBNull.Value
                                                   ? Convert.ToDecimal(row["newmetertod2"])
                                                   : (decimal?)null;
                    initialMasterRJ.NewMeterTOD3 = row["newmetertod3"] != DBNull.Value
                                                   ? Convert.ToDecimal(row["newmetertod3"])
                                                   : (decimal?)null;
                    initialMasterRJ.TokanNo = row["tokanno"]?.ToString();
                }


                // Wrap the initialMasterRJ object into a list to serialize it as an array
                //var initialMasterRJList = new List<InitialMasterRJ> { initialMasterRJ };

                // Serialize the list to JSON
                string jsonData = JsonConvert.SerializeObject(initialMasterRJ, Formatting.None);

                // Call the GetSPMDetailAsync method
                var apiResponse = GetRJDetailAsync(jsonData, Context.UserID);

                // Map the API response to AmispResponse
                result.TransactionID = apiResponse.TransactionID;
                result.Status = apiResponse.Status;
                result.ErrorMessage = apiResponse.ErrorMessage;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                result.TransactionID = null; // or some default value
                result.Status = "Fail";
                result.ErrorMessage = ex.Message;
            }

            return result;
        }

        #endregion Utility

        #region NFMS
        public async Task<NFMSRecord> ProcessNFMSDataAsync()
        {
            var records = await repository.GetActiveNFMSRecordsAsync();
            if (records == null || !records.Any())
            {
                // Nothing to process
                return null;
            }
            NFMSRecord lastProcessedRecord = null;
            foreach (var record in records)
            {
                string requestJson = string.Empty;
                string responseJson = string.Empty;
                bool isSuccess = false;
                string httpStatusCode = "N/A";
                try 
                {
                    //=========================================================
                    // CHANGE 1:
                    // Validation moved inside try block.
                    // If RequestType is invalid, only this record will fail.
                    // Remaining records will continue processing.
                    //=========================================================
                    if (string.IsNullOrWhiteSpace(record.RequestType))
                        throw new InvalidOperationException(
                            $"RequestType is missing for TransactionId {record.TransactionId}");
                    //=========================================================
                    // CHANGE 2:
                    // Build payload inside try block.
                    // Invalid RequestType in BuildPayloadObject will no longer
                    // stop the foreach loop.
                    //=========================================================
                    var payloadObject = BuildPayloadObject(record, sysConfiguration.AMISPCode);
                    requestJson = JsonConvert.SerializeObject(payloadObject, new JsonSerializerSettings
                    {
                        Formatting = Formatting.Indented,
                        NullValueHandling = NullValueHandling.Ignore,
                        ContractResolver = new DefaultContractResolver()
                    });
                    //=========================================================
                    // CHANGE 3:
                    // Get endpoint inside try block.
                    // Invalid endpoint mapping will only fail this record.
                    //=========================================================
                    var url = GetEndpointByRequestType(record.RequestType);

                    // Basic Authentication
                    string username = _configuration["BasicAuth:Username"];
                    string password = _configuration["BasicAuth:Password"];

                    string basicAuthHeader = Convert.ToBase64String(
                        Encoding.UTF8.GetBytes($"{username}:{password}"));

                    var headers = new Dictionary<string, string>
                    {
                        { "Authorization", $"Basic {basicAuthHeader}" },
                        { "Content-Type", "application/json" }
                    };
                    //=========================================================
                    // CHANGE 4:
                    // API call remains inside try.
                    //=========================================================
                    using var response = await restClientHelper.SendAsyncWithBaiscAuthentication(
                        url,
                        requestJson,
                        headers);

                    responseJson = await response.Content.ReadAsStringAsync();

                    isSuccess = response.IsSuccessStatusCode;
                    httpStatusCode = ((int)response.StatusCode).ToString();
                }
                catch (Exception ex)
                {
                    //=========================================================
                    // CHANGE 5:
                    // Catch exception PER RECORD.
                    // This prevents one bad record from stopping others.
                    //=========================================================
                    responseJson = ex.ToString();

                    isSuccess = false;
                    httpStatusCode = "EXCEPTION";
                }

                ////if (record.RequestType?.ToLower() == "change")
                ////{
                ////
                ////}
                //// Step 1: Build Payload as camelCase JSON
                //var payloadObject = BuildPayloadObject(record, sysConfiguration.AMISPCode); // Ensure DTO matches NFMS JSON contract
                // Step 1.2: Serialize using PascalCase (default behavior)
                //var requestJson = JsonConvert.SerializeObject(payloadObject, new JsonSerializerSettings
                //{
                //    Formatting = Formatting.Indented,
                //    NullValueHandling = NullValueHandling.Ignore,
                //    ContractResolver = new DefaultContractResolver(),
                //});
                //// Step 2: Prepare target endpoint URL
                //if (string.IsNullOrWhiteSpace(record.RequestType))
                //    throw new InvalidOperationException($"RequestType is missing for TransactionId {record.TransactionId}");
                //var url = GetEndpointByRequestType(record.RequestType);

                //// Step 3: Use Basic Authentication header from appsettings
                //string username = _configuration["BasicAuth:Username"];
                //string password = _configuration["BasicAuth:Password"];
                //string basicAuthHeader = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));

                //var headers = new Dictionary<string, string>
                //{
                //    { "Authorization", $"Basic {basicAuthHeader}" },
                //    { "Content-Type", "application/json" }
                //};

                //string responseJson;
                //bool isSuccess = false;
                //string httpStatusCode = "N/A";

                //try
                //{
                //    // Step 4: Send the request 
                //    // Ensure restClientHelper disposes HttpResponseMessage, or wrap in using
                //    using var response = await restClientHelper.SendAsyncWithBaiscAuthentication(url, requestJson, headers);
                //    responseJson = await response.Content.ReadAsStringAsync();
                //    isSuccess = response.IsSuccessStatusCode;
                //    httpStatusCode = ((int)response.StatusCode).ToString();
                //}
                //catch (Exception ex)
                //{
                //    responseJson = $"Exception: {ex.Message}";
                //}

                //// Step 5: Log the communication attempt
                //await repository.LogCommunicationAsync(new CommunicationLog
                //{
                //    ChangeType = "NFMS: " + record.RequestType,
                //    AppId = record.TransactionId,
                //    RequestPayload = requestJson,
                //    ResponsePayload = responseJson,
                //    SyncRequired = !isSuccess,
                //    // Changed: Increment SyncAttempts if already available
                //    SyncAttempts = (int)(record.SyncAttempts > 0 ? record.SyncAttempts + 1 : 1),
                //    // Changed: Include HTTP status in log
                //    Status = isSuccess ? "SUCCESS" : $"FAILED ({httpStatusCode})",
                //    LastSync_date = DateTime.UtcNow,
                //    CreatedOn = DateTime.UtcNow
                //});

                //lastProcessedRecord = record;
                try
                {
                    //=========================================================
                    // CHANGE 6:
                    // Logging is also wrapped separately.
                    // Even if logging fails, processing continues
                    // for remaining records.
                    //=========================================================
                    await repository.LogCommunicationAsync(new CommunicationLog
                    {
                        ChangeType = "NFMS: " + (record.RequestType ?? "UNKNOWN"),
                        AppId = record.TransactionId,
                        RequestPayload = requestJson,
                        ResponsePayload = responseJson,
                        SyncRequired = !isSuccess,
                        SyncAttempts = (int)(record.SyncAttempts > 0
                                            ? record.SyncAttempts + 1
                                            : 1),
                        Status = isSuccess
                                    ? "SUCCESS"
                                    : $"FAILED ({httpStatusCode})",
                        LastSync_date = DateTime.UtcNow,
                        CreatedOn = DateTime.UtcNow
                    });
                }
                catch (Exception logEx)
                {
                    //=========================================================
                    // CHANGE 7:
                    // Logging failure should never stop processing.
                    // Ideally write this to Serilog/NLog/EventLog.
                    //=========================================================
                    // Example:
                    // _logger.LogError(logEx,
                    //     "Failed to log TransactionId {TransactionId}",
                    //     record.TransactionId);
                }

                //=========================================================
                // CHANGE 8:
                // Continue processing next record regardless of success/failure.
                //=========================================================
                lastProcessedRecord = record;
            }

            return lastProcessedRecord;
        }
        //NFMS: TODO add Change
        private object BuildPayloadObject(NFMSRecord record, string amispCode)
        {
            switch (record.RequestType?.ToLower())
            {
                case "install":
                    return new InstallDto(record);

                case "replace":
                    return new ReplaceDto(record);

                case "remove":
                    return new RemoveDto(record);

                case "change":
                    return new ChangeDto(record);

                case "change1":
                    return new ChangeCityDto(record);

                case "change2":
                    return new ChangeConsumerDto(record);

                case "change3":
                    return new ChangeFmsDto(record);

                case "change4":
                    return new ChangeLatLongDto(record);

                default:
                    throw new InvalidOperationException($"Invalid request type : {record.RequestType}");
            }
        }
        //private object BuildPayloadObject(NFMSRecord record,string amispCode)
        //{
        //    switch (record.RequestType?.ToLower())
        //    {
        //        case "install":
        //            return new InstallDto(record);
        //        case "replace":
        //            return new ReplaceDto(record);
        //        case "remove":
        //            return new RemoveDto(record);
        //        case "change":   //For Change
        //            if (IsAllowedAMISPCode(amispCode))
        //            {
        //                return new ChangeDtoV16(record);
        //            }

        //            return new ChangeDto(record);
        //        default:
        //            throw new InvalidOperationException("Invalid request type");
        //    }
        //}

        //private string GetEndpointByRequestType(string type) => type.ToLower() switch
        //{

        //    "install" => $"{sysConfiguration.NFMSBaseURL}/InstallMasterData",
        //    "replace" => $"{sysConfiguration.NFMSBaseURL}/MasterDataMeterReplaceSevice",
        //    "change" => $"{sysConfiguration.NFMSBaseURL}/MasterDataMeterChangeService",
        //    "remove" => $"{sysConfiguration.NFMSBaseURL}/remove",
        //    _ => throw new InvalidOperationException($"No endpoint configured for RequestType '{type}'.")
        //};

        private string GetEndpointByRequestType(string type) => type?.ToLower() switch
        {
            "install" => $"{sysConfiguration.NFMSBaseURL}/InstallMasterData",

            "replace" => $"{sysConfiguration.NFMSBaseURL}/MasterDataMeterReplaceSevice",

            "change" or
            "change1" or
            "change2" or
            "change3" or
            "change4"
                => $"{sysConfiguration.NFMSBaseURL}/MasterDataMeterChangeService",

            "remove" => $"{sysConfiguration.NFMSBaseURL}/remove",

            null => throw new InvalidOperationException("RequestType is null."),

            _ => throw new InvalidOperationException(
                $"No endpoint configured for RequestType '{type}'.")
        };

        private void ValidateChangeRequest(NFMSRecord record)
        {
            // Required fields
            if (string.IsNullOrWhiteSpace(record.FdrCode))
                throw new Exception($"FdrCode is mandatory for CHANGE. TxnId: {record.TransactionId}");

            if (string.IsNullOrWhiteSpace(record.State) || string.IsNullOrWhiteSpace(record.DiscomCode))
                throw new Exception($"State/DiscomCode required for CHANGE. TxnId: {record.TransactionId}");

            // NOT ALLOWED fields
            if (!string.IsNullOrWhiteSpace(record.NewSerialNmbr))
                throw new Exception($"CHANGE API: Cannot change Meter Serial Number. TxnId: {record.TransactionId}");

            if (record.IntervalLP != null)
                throw new Exception($"CHANGE API: Cannot change IntervalLP. TxnId: {record.TransactionId}");

            if (record.InstallationDateTime != null)
                throw new Exception($"CHANGE API: Cannot change InstallationDateTime. TxnId: {record.TransactionId}");

            // Optional: Ensure at least one change field exists
            if (record.FmsName == null && record.Lat == null && record.Long == null)
                throw new Exception($"No change fields provided. TxnId: {record.TransactionId}");
        }

        #endregion

        public AmispResponse AddInitialMasterMSEDCL(RequestContext requestContext, string operationName, Dictionary<string, object> parameters)
        {
            // Perform validation for MSEDCL
            if (ValidateInitialMasterMSEDCL(operationName, parameters))
            {
                // Call the custom response method for MSEDCL, passing the entity
                return AddPN33ConsumerCustomResponse(parameters["Entity"] as PN33ConsumerSync);
            }
            // If validation fails, return the error message from parameters
            var response = new AmispResponse
            {
                Status = "Fail",
                ErrorMessage = parameters.ContainsKey("ValidationError")
                    ? parameters["ValidationError"].ToString()
                    : "Service has encountered an error."
            };
            return response;
        }


        public bool ValidateInitialMasterMSEDCL(string operationName, Dictionary<string, object> parameters)
        {
            if (!parameters.ContainsKey("Entity") || !(parameters["Entity"] is PN33ConsumerSync consumer))
            {
                parameters["ValidationError"] = "Validation error: Missing or incorrect Entity parameter.";
                return false;
            }

            return true;
        }


        public AmispResponse AddPN33ConsumerCustomResponse(PN33ConsumerSync pn33Consumer)
        {
            var response = new AmispResponse
            {
                ConsumerNo = pn33Consumer.CONSUMER_NO,
                Status = "Fail",
                ErrorMessage = "Service encountered an error."
            };

            try
            {
                // 1) Optional: Check if consumer already exists in PN33_New
                if (repository.IsConsumerExistsInPN33(pn33Consumer.CONSUMER_NO))
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Consumer detail not found.";
                }


                // 2) Check if consumer already exists in PN33_New
                bool consumerExists = repository.IsConsumerExistsInPN33(pn33Consumer.CONSUMER_NO);
                if (consumerExists)
                {
                    // Update existing consumer
                    string updateResult = repository.UpdatePN33ConsumerAssets(pn33Consumer, pn33Consumer.CONSUMER_NO);

                    if (updateResult == "1") // assuming "1" = success
                    {
                        response.Status = "Success";
                        response.ErrorMessage = "";
                    }
                    else
                    {
                        response.Status = "Fail";
                        response.ErrorMessage = "Failed to update consumer.";
                    }
                }
                else
                {
                    // Insert new consumer
                    int insertResult = repository.AddPN33Consumer(pn33Consumer, Context.TenantID, Context.UserID);

                    if (insertResult == 1) // assuming "1" = success
                    {
                        response.Status = "Success";
                        response.ErrorMessage = "";
                    }
                    else
                    {
                        response.Status = "Fail";
                        response.ErrorMessage = "Failed to add consumer.";
                    }
                }
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("duplicate key value violates unique constraint"))
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Duplicate transaction.";
                }
                else if (ex.Message.Contains("violates foreign key constraint"))
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Consumer detail not found.";
                }
                else
                {
                    response.Status = "Fail";
                    response.ErrorMessage = "Service encountered an error: " + ex.Message;
                }
            }

            return response;
        }

        public DataTable GetInitialMasterSyncRJList(string searchText)
        {
            DataTable result = new DataTable();
            result = repository.GetInitialmasterSyncRJList(searchText);
            return result;
        }
        public DataTable GetFailedSyncData(string fromDate, string toDate, int batchSize)
        {
            return repository.GetFailedSyncData(fromDate, toDate, batchSize);
        }

        public async Task<List<JVVNL_NSCDetails>> GetNSCFailedByConsumerNoAsync(string ConsumerNO)
        {
            return await repository.GetNSCFailedByConsumerNoAsync(ConsumerNO);
        }
        public async void SendToExternalApi(MeterInstallationModel request)
        {
            try
            {
                EnrichAndValidate(request);

                //var client = _httpClientFactory.CreateClient();
                //var response = await client.PostAsJsonAsync("YOUR_EXTERNAL_API_URL", request);

                //var responseContent = await response.Content.ReadAsStringAsync();

                //await repository.SaveNSCLog(System.Text.Json.JsonSerializer.Serialize(request), responseContent, response.IsSuccessStatusCode);

                //return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
               // await repository.SaveNSCLog(System.Text.Json.JsonSerializer.Serialize(request), ex.Message, false);
                //return false;
            }
        }

      

        private void EnrichAndValidate(MeterInstallationModel record)
        {
            DataTable meterInstallations = null;
            DataTable meterReadings = null;
            SplitModelToTables(record, meterInstallations, meterReadings);
            if (meterInstallations?.Rows.Count > 0)
            {
                for (int indexer = 0; indexer < meterInstallations.Rows.Count; indexer++)
                {
                    long transactionId = DateTime.Now.Ticks;
                    Dictionary<string, object> recordsToBeSend = new Dictionary<string, object>
                    {
                        { "transactionId", transactionId }
                    };

                    var dataList = new List<Dictionary<string, object?>>();
                    string error = null;
                    string requestId = string.Empty;

                    Dictionary<string, object> payload = new Dictionary<string, object>();
                    DataRow installationRecord = meterInstallations.Rows[indexer];
                    int id = installationRecord.ReadInteger("Id");
                    Dictionary<string, string> extensions = GetExtensions(installationRecord);
                    string source = extensions.ContainsKey("source") ? extensions["source"] : "";
                    string applicationID = extensions.GetValueOrDefault("applicationId", null);
                    string messageId = $"NSC_{applicationID}_{DateTime.Now:yyyyMMddHHmmssfff}";
                    try
                    {
                        string instltype = installationRecord.ReadString("instltype");
                        switch (instltype.ToLower())
                        {
                            case "wc meter":
                                {

                                    if (source is not null && source.Equals("nsc", StringComparison.InvariantCultureIgnoreCase))
                                    {
                                        string meterNumber = installationRecord.ReadString("NewMtrNo");
                                        string installationType = installationRecord.ReadString("instltype");
                                        DateTime installationDate = installationRecord.ReadDateTime("InstallDate");

                                        string fileName = string.Empty;
                                        try
                                        {
                                            payload.Add("officeid", installationRecord.ReadString("officeId"));
                                            payload.Add("applicationid", Convert.ToInt64(applicationID));
                                            payload.Add("connectiontype", GetConnectionType(installationRecord.ReadString("phase"), installationType));
                                            payload.Add("meterno", meterNumber);
                                            payload.Add("metermake", "Genus");
                                            payload.Add("meterinstallationtype", GetMeterInstallationType(installationRecord.ReadString("MeteringMode"), installationRecord.ReadBool("IsPrepaid")));
                                            payload.Add("installationdate", $"{installationDate:yyyy-MM-ddTHH:mm:ss}");
                                            payload.Add("newctrn", 5);
                                            payload.Add("newctrd", 5);

                                            payload.Add("meterdigit", installationRecord.ReadInteger("dgtldigit"));

                                            string accurarcyClass = installationRecord.ReadString("class");
                                            string accurarcyClassValue = "0";
                                            if (!string.IsNullOrEmpty(accurarcyClass))
                                            {
                                                accurarcyClassValue = accurarcyClass.Split(" ")[0];
                                            }
                                            payload.Add("accuracyclass", Convert.ToDecimal(accurarcyClassValue));

                                            string minCurrent = installationRecord.ReadString("currrtgmin");

                                            string maxCurrent = installationRecord.ReadString("currrtgmax");
                                            string maxCurrentValue = maxCurrent;
                                            if (!string.IsNullOrEmpty(maxCurrent))
                                            {
                                                maxCurrentValue = maxCurrent.Split(" ")[0];
                                            }
                                            payload.Add("ampererating", $"{minCurrent}-{maxCurrentValue}");

                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkwh", "newmeter_current_kwh");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkvah", "newmeter_current_kvah");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkva", "newmeter_current_kva");

                                            payload["tender_no"] = _configuration.GetValue<int>("SysConfiguration:tenderNo");

                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkwhe", "newmtrexkwh");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkvahe", "newmtrexkvah");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkvae", "newmtrexkva");

                                            payload["amispname"] = _configuration.GetValue<int>("SysConfiguration:RajamispName");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkwh1", "newmetertod1");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkwh2", "newmetertod2");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkwh3", "newmetertod3");

                                            payload.Add("latitude", installationRecord.ReadDecimal("latitude"));
                                            payload.Add("longitude", installationRecord.ReadDecimal("Longitude"));

                                        }
                                        catch (Exception ex)
                                        {
                                            error = $"MessageID:{messageId} - Error building NSC Request:{ex.Message}";
                                            string syncRemarks = $"Retry{(string.IsNullOrEmpty(error) ? "" : ": " + error)}";
                                        }
                                        dataList.Add(payload);
                                    }
                                    break;
                                }

                            case "htct meter":
                            case "ltct meter":
                                {
                                    if (source is not null && source.Equals("nsc", StringComparison.InvariantCultureIgnoreCase))
                                    {
                                        string meterNumber = installationRecord.ReadString("NewMtrNo");
                                        string installationType = installationRecord.ReadString("instltype");
                                        DateTime installationDate = installationRecord.ReadDateTime("InstallDate");

                                        string fileName = string.Empty;
                                        try
                                        {
                                            payload.Add("officeid", installationRecord.ReadString("officeId"));
                                            payload.Add("applicationid", Convert.ToInt64(applicationID));
                                            payload.Add("connectiontype", GetConnectionType(installationRecord.ReadString("phase"), installationType));
                                            payload.Add("meterno", meterNumber);
                                            payload.Add("metermake", "Genus");
                                            payload.Add("meterinstallationtype", GetMeterInstallationType(installationRecord.ReadString("MeteringMode"), installationRecord.ReadBool("IsPrepaid")));
                                            payload.Add("installationdate", $"{installationDate:yyyy-MM-ddTHH:mm:ss}");
                                            payload.Add("newctrn", installationRecord.ReadString("mf"));
                                            payload.Add("newctrd", 1);

                                            payload.Add("meterdigit", installationRecord.ReadInteger("dgtldigit"));

                                            string accurarcyClass = installationRecord.ReadString("class");
                                            string accurarcyClassValue = "0";
                                            if (!string.IsNullOrEmpty(accurarcyClass))
                                            {
                                                accurarcyClassValue = accurarcyClass.Split(" ")[0];
                                            }
                                            payload.Add("accuracyclass", Convert.ToDecimal(accurarcyClassValue));

                                            string minCurrent = installationRecord.ReadString("currrtgmin");

                                            string maxCurrent = installationRecord.ReadString("currrtgmax");
                                            string maxCurrentValue = maxCurrent;
                                            if (!string.IsNullOrEmpty(maxCurrent))
                                            {
                                                maxCurrentValue = maxCurrent.Split(" ")[0];
                                            }
                                            payload.Add("ampererating", $"{minCurrent}-{maxCurrentValue}");

                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkwh", "newmeter_current_kwh");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkvah", "newmeter_current_kvah");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkva", "newmeter_current_kva");


                                            payload["tender_no"] = _configuration.GetValue<int>("SysConfiguration:tenderNo");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkwhe", "newmtrexkwh");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkvahe", "newmtrexkvah");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkvae", "newmtrexkva");

                                            payload["amispname"] = _configuration.GetValue<int>("SysConfiguration:RajamispName");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkwh1", "newmetertod1");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkwh2", "newmetertod2");
                                            SetNewMeterReading(meterReadings, payload, meterNumber, installationDate, "readingkwh3", "newmetertod3");

                                            payload.Add("latitude", installationRecord.ReadDecimal("latitude"));
                                            payload.Add("longitude", installationRecord.ReadDecimal("Longitude"));

                                        }
                                        catch (Exception ex)
                                        {
                                            error = $"MessageID:{messageId} - Error building NSC Request:{ex.Message}";
                                          
                                            string syncRemarks = $"Retry{(string.IsNullOrEmpty(error) ? "" : ": " + error)}";
                                        }
                                        dataList.Add(payload);
                                    }
                                    break;
                                }
                        }
                    }
                    catch (Exception ex)
                    {
                    }

                    recordsToBeSend.Add("data", dataList);
                    if (dataList?.Count > 0)
                    {
                        string requestJson = System.Text.Json.JsonSerializer.Serialize(recordsToBeSend);
                       // long appId = string.IsNullOrEmpty(applicationID) ? 0 : Convert.ToInt64(applicationID);
                        long appid = Convert.ToInt64(extensions.GetValueOrDefault("applicationId", null));
                        repository.SaveNSCLog(requestJson, null, true, appid);
                        //DataPostConfiguration dataPostConfiguration = GetPostConfiguration("newServiceConnection", "all");
                        //Dictionary<string, string> apiResponse = ExecutePostRequestAsync<Dictionary<string, string>>(dataPostConfiguration, recordsToBeSend, messageId);
                        //if (apiResponse is not null && apiResponse.ContainsKey("errormessage"))
                        //{
                        //    error = apiResponse["errormessage"];
                        //    string status = apiResponse["status"];
                        //    string syncRemarks = $"{status}{(string.IsNullOrEmpty(error) ? "" : ": " + error)}";
                        //}
                    }
                }
            }
        }
        private void SetNewMeterReading(DataTable meterReadings, Dictionary<string, object> payload, string newMeterNumber, DateTime installationDate, string readingType, string payloadKey, decimal? defaultValue = null)
        {
            decimal? readingValue = defaultValue;

            DataRow[] newMeterReadings = meterReadings.Select($"Mtrno='{newMeterNumber}' AND EventDate='{installationDate}' " +
                $"AND readingtype='{readingType}' AND Event = 'Installation'");

            if (newMeterReadings?.Length > 0)
            {
                readingValue = newMeterReadings[0].ReadDecimal("ReadingValue");
            }

            if (readingValue.HasValue)
            {
                payload.Add(payloadKey, readingValue);
            }
            else
            {
                payload.Add(payloadKey, null);
            }
        }
        private Dictionary<string, string> GetExtensions(DataRow installationRecord)
        {
            Dictionary<string, string> extensions = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>( installationRecord.ReadString("extension"));
            Dictionary<string, string> caseInsensitiveDict = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase);
            foreach (var extension in extensions)
            {
                caseInsensitiveDict[extension.Key] = extension.Value;
            }

            return caseInsensitiveDict;
        }
        private string GetConnectionType(string phase, string installationType)
        {
            string connectionType = null;

            switch (installationType.ToLower())
            {
                case "wc meter":
                    {
                        if (phase.ToLower().Replace(" ", "") == "3phase")
                        {
                            connectionType = "Three Phase";
                        }
                        else
                        {
                            connectionType = "Single Phase";
                        }
                        break;
                    }

                case "htct meter":
                    {
                        if (phase.ToLower().Replace(" ", "") == "3phase")
                        {
                            connectionType = "Three Phase";
                        }
                        else
                        {
                            connectionType = "Single Phase";
                        }
                        break;
                    }
                case "ltct meter":
                    {
                        if (phase.ToLower().Replace(" ", "") == "3phase")
                        {
                            connectionType = "Three Phase";
                        }
                        else
                        {
                            connectionType = "Single Phase";
                        }
                        break;
                    }

                    //case "htct meter":
                    //    {
                    //        connectionType = "HTCT";
                    //        break;
                    //    }
                    //case "ltct meter":
                    //    {
                    //        connectionType = "LTCT";
                    //        break;
                    //    }
            }

            return connectionType;
        }
        private int GetMeterInstallationType(string meteringMode, bool isPrepaid)
        {
            int meterInstallationType = 0;

            meteringMode = meteringMode.ToLower();

            if (isPrepaid)
            {
                if (meteringMode == "net")
                {
                    meterInstallationType = 3; //3: Prepaid-NetMeter
                }
                else
                {
                    meterInstallationType = 1; //1: Prepaid-Normal
                }
            }
            else
            {
                if (meteringMode == "net")
                {
                    meterInstallationType = 4; //4: Postpaid-NetMeter
                }
                else
                {
                    meterInstallationType = 2; //2: Postpaid-Normal
                }
            }

            return meterInstallationType;
        }
        public void SplitModelToTables(MeterInstallationModel record, DataTable meterInstallations,DataTable meterReadings)
        {
            if (record == null) return;

            DataRow instRow = meterInstallations.NewRow();
            instRow["id"] = record.Id;
            instRow["consumno"] = record.ConsumNo;
            instRow["newmtrno"] = record.NewMtrNo;
            instRow["oldmeternumber"] = record.OldMeterNumber;

            instRow["replacedate"] = record.ReplaceDate;
            instRow["oldmeterstatus"] = record.OldMeterStatus;
            instRow["newmtrno"] = record.NewMtrNo;
            instRow["installdate"] = record.InstallDate;
            instRow["instltype"] = record.InstlType;
            instRow["syncattemtcount"] = record.SyncAttemptCount;

            instRow["meteringmode"] = record.MeteringMode;
            instRow["pole"] = record.Pole;
            instRow["nwdvccode"] = record.NwdvcCode;
            instRow["mf"] = record.Mf;

            instRow["externalctratio"] = record.ExternalCtRatio;
            instRow["externalptratio"] = record.ExternalPtRatio;
            instRow["instlrmk"] = record.InstlRmk;
            instRow["isprepaid"] = record.IsPrepaid;
            instRow["dgtldigit"] = record.DgtlDigit;

            instRow["yearofmanufacture"] = record.YearOfManufacture;
            instRow["phase"] = record.Phase;
            instRow["manufacturer"] = record.Manufacturer;
            instRow["class"] = record.Class;
            instRow["currrtgmin"] = record.CurrRtgMin;

            instRow["currrtgmax"] = record.CurrRtgMax;
            instRow["officeid"] = record.OfficeId;
            instRow["latitude"] = record.Latitude;
            instRow["longitude"] = record.Longitude;

            meterInstallations.Rows.Add(instRow);
          
            DataRow readRow = meterReadings.NewRow();
            readRow["mtrno"] = record.NewMtrNo;
            readRow["readingtype"] = record.ReadingType;
            readRow["readingvalue"] = record.ReadingValue ?? 0;
            readRow["eventdate"] = record.EventDate ?? DateTime.Now;
            readRow["event"] = record.Event;

            meterReadings.Rows.Add(readRow);
        }
        public BulkUpdateResponse BulkInsertConsumerDetails(IFormFile file)
        {
            return repository.BulkInsertConsumerDetails(file);
        }
         
        public BulkUpdateResponse BulkUpdateConsumerDetails(IFormFile file)
        {
            return repository.BulkUpdateConsumerDetails(file);
        }


        #region WFM-MDM-Integration
        public OperationResults<List<WFMRecord_initialsync>> WFMInternalSync(string AMISPCode, string data, int userId)
        {
            var result = new OperationResults<List<WFMRecord_initialsync>>();

            try
            {
                var response = restClientHelper
                    .SPMPostAsync<WFMResponse_initialsync>(
                        $"{sysConfiguration.WFMBaseUrl}/api/v1/sync-incremental-master",
                        data)
                    .Result;

                var records = response?.data;

                if (records != null && records.Any())
                {
                    foreach (var record in records)
                    {
                        if (!string.IsNullOrWhiteSpace(record.account_id))
                        {
                            string responsePayload =
                                JsonConvert.SerializeObject(
                                    record,
                                    Formatting.Indented);

                            repository.SaveToDbWFMInitialAsync(AMISPCode,
                                record.account_id,
                                data,
                                responsePayload,
                                "WFM_InitialSync",
                                record.status);
                        }
                    }

                    result.Data = records;
                    result.Success = response.success;
                    result.StatusCode = 200;

                    if (!response.success)
                    {
                        result.ErrorMessage = response.message;
                    }
                }
                else
                {
                    result.Data = new List<WFMRecord_initialsync>();
                    result.Success = false;
                    result.ErrorMessage = "No records returned from WFM";
                    result.StatusCode = 404;
                }
            }
            catch (AggregateException ex)
            {
                result.Data = new List<WFMRecord_initialsync>();
                result.Success = false;
                result.ErrorMessage =
                    string.Join("; ", ex.InnerExceptions.Select(e => e.Message));
                result.StatusCode = 500;
            }
            catch (Exception ex)
            {
                result.Data = new List<WFMRecord_initialsync>();
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.StatusCode = 500;
            }

            return result;
        }

        public OperationResults<List<CSPDCLResponse>> WFMInternalSync_CSPDCL(string AMISPCode, string data, int userId)
        {
            var result = new OperationResults<List<CSPDCLResponse>>();

            try
            {
                var response = restClientHelper
                    .SPMPostAsync<List<CSPDCLResponse>>(
                        $"{sysConfiguration.WFMBaseUrl}/api/v1/cspdcl-master-sync-integration",
                        data)
                    .Result;

                if (response != null && response.Any())
                {
                    foreach (var record in response)
                    {
                        string responsePayload = JsonConvert.SerializeObject(
                            record,
                            Formatting.Indented);

                        repository.SaveToDbWFMInitialAsync(
                            AMISPCode,
                            record.AccountId,
                            data,
                            responsePayload,
                            "WFM_InitialSync",
                            record.Status);
                    }

                    result.Data = response;

                    result.Success = response.All(x =>
                        x.Status.Equals("SUCCESS",
                            StringComparison.OrdinalIgnoreCase));

                    result.StatusCode = 200;

                    if (!result.Success)
                    {
                        result.ErrorMessage = string.Join(", ",
                            response
                                .Where(x => !x.Status.Equals("SUCCESS",
                                    StringComparison.OrdinalIgnoreCase))
                                .Select(x => x.Error));
                    }
                }
                else
                {
                    result.Data = new List<CSPDCLResponse>();
                    result.Success = false;
                    result.StatusCode = 404;
                    result.ErrorMessage = "No records returned from CSPDCL.";
                }
            }
            catch (AggregateException ex)
            {
                result.Data = new List<CSPDCLResponse>();
                result.Success = false;
                result.StatusCode = 500;
                result.ErrorMessage = string.Join("; ",
                    ex.InnerExceptions.Select(e => e.Message));
            }
            catch (Exception ex)
            {
                result.Data = new List<CSPDCLResponse>();
                result.Success = false;
                result.StatusCode = 500;
                result.ErrorMessage = ex.Message;
            }

            return result;
        }

        #endregion

        #region UPPCL
        public OperationResults<List<KnoUpdateResponse>> WFMknoUpdateSync(string data,int userId)
        {
            var result = new OperationResults<List<KnoUpdateResponse>>();

            try
            {
                var response = restClientHelper
                    .SPMPostAsync<KnoUpdateResponse>(
                        $"{sysConfiguration.WFMBaseUrl}/api/v1/knoupdate-from-mdm/kno-update",
                        data)
                    .Result;

                var records = response?.Records;

                if (records != null && records.Any())
                {
                    foreach (var record in records)
                    {
                        if (!string.IsNullOrWhiteSpace(record.ApplicationId))
                        {
                            string responsePayload =
                                JsonConvert.SerializeObject(
                                    record,
                                    Formatting.Indented);

                            repository.SaveToDbWFMknoUpdateAsync(
                                record.ApplicationId,
                                record.ConsumerNo,
                                data,
                                responsePayload,
                                "WFM_knoUpdate",
                                record.Status);
                        }
                    }

                    result.Data = new List<KnoUpdateResponse> { response };
                    result.Success = response.Success;
                    result.StatusCode = 200;


                }
                else
                {
                    result.Data = new List<KnoUpdateResponse>();
                    result.Success = false;
                    result.ErrorMessage = "No records returned from WFM";
                    result.StatusCode = 404;
                }
            }
            catch (AggregateException ex)
            {
                result.Data = new List<KnoUpdateResponse>();
                result.Success = false;
                result.ErrorMessage =
                    string.Join("; ", ex.InnerExceptions.Select(e => e.Message));
                result.StatusCode = 500;
            }
            catch (Exception ex)
            {
                result.Data = new List<KnoUpdateResponse>();
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.StatusCode = 500;
            }

            return result;
        }
        #endregion
    }
}
