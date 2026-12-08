using API.CustomeFilter;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.Mapper;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.WorkFlowMapping;
using DocumentFormat.OpenXml.Math;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using Providers;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;
using static Providers.Repository.Data.DTOs.Request.WhatsAppIntegration;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace API.Controllers
{
    //[Authorize]
    public partial class MeterInstallationController : BaseAssetMgmtController
    {
        private readonly IMeterInstallationService service;
        private readonly ILogger<MeterInstallationController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;
        private readonly IMeterInstallationMapper _mapper;
        private readonly IMICommunicationLogService _communicationLogService;

        public MeterInstallationController(IMeterInstallationService installationService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, IMeterInstallationMapper meterInstallationMapper, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<MeterInstallationController> logger, IMICommunicationLogService communicationLogService)
       : base(installationService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = installationService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
            this._mapper = meterInstallationMapper;
            this._communicationLogService = communicationLogService;
        }

        //[Authorize("M-View")]
        [HttpGet]
        [Route("api/AssetMgmt/MeterInstallations")]
        [Route("api/AssetMgmt/MeterInstallations/{meterNumber}")]
        public IActionResult List([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataSet ds = service.GetDetails(meterNumber);
                View view = BuildDetailView(ds);

                if (view != null)
                {
                    response = base.PackageAsOkResponse(meterNumber, view);
                }
                else
                {
                    response = base.PackageAsBadResponse(meterNumber, OperationStatus.ValidationFailure, new string[] { $"No Record Found - {meterNumber}" });
                }
            }
            else
            {
                RangeRequest request = this.BuildRangeRequest(filter);
                response = base.GetListDownload(request, download, format);
            }

            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/MeterInstallations/InstalledMeterDetail/{meterNumber}")]
        public IActionResult GetInstallatedMeterDetails([FromRoute] string meterNumber)
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataSet ds = service.GetInstallatedMeterDetails(meterNumber);
                View view = BuildInstallationDetailView(ds);

                if (view != null)
                {
                    response = base.PackageAsOkResponse(meterNumber, view);
                }
                else
                {
                    response = base.PackageAsBadResponse(meterNumber, OperationStatus.ValidationFailure, new string[] { $"No Record Found - {meterNumber}" });
                }
            }

            return response;
        }

        [HttpPost]
        [Route("api/AssetMgmt/MeterInstallations/New")]
        public IActionResult Add([FromBody] PostRequest<MeterInstallation> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.AddResource(request.Entity);
        }

        [HttpPost]
        [Route("api/AssetMgmt/MeterInstallations/Update")]
        public IActionResult Update([FromBody] PostRequest<MeterInstallation> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.UpdateResource(request.Entity);
        }
        [HttpPost]
        [Route("api/AssetMgmt/MeterInstallations/Sync")]
        public IActionResult Sync([FromBody] PostRequest<MeterSync> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }
            Dictionary<string, object> dictionary = new Dictionary<string, object>();
            dictionary.Add("Entity", request.Entity);
            bool identity = service.MeterSync(dictionary);

            return PackageAsOkResponse(null, identity, OperationStatus.Success);
        }

        [HttpPost]
        [Route("api/AssetMgmt/MeterInstallations/Resync")]
        public IActionResult Resync([FromBody] PostRequest<MeterResync> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }
            Dictionary<string, object> dictionary = new Dictionary<string, object>();
            dictionary.Add("Entity", request.Entity);
            bool identity = service.MeterResync(dictionary);
            return PackageAsOkResponse(null, identity, OperationStatus.Success);
        }

        [HttpGet]
        [Route("api/AssetMgmt/MeterInstallations/Search")]
        public IActionResult Search([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);
            DataTable dataTable = service.Search(request);
            return base.PackageAsOkResponse(request, dataTable);
        }

        [HttpGet]
        [Route("api/AssetMgmt/MeterInstallations/Consumer/{consumerNumber}")]
        public IActionResult Select([FromRoute] string consumerNumber)
        {
            if (string.IsNullOrEmpty(consumerNumber))
            {
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: consumerNumber");
            }

            DataTable dataTable = service.SelectConsumer(consumerNumber);
            return base.PackageAsOkResponse("", dataTable);
        }

        [HttpGet]
        [Route("api/AssetMgmt/MeterInstallations/InstalledMetersByConsumerNumber/{consumerNumber}")]
        public IActionResult InstalledMetersByConsumerNumber([FromRoute] string consumerNumber)
        {
            if (string.IsNullOrEmpty(consumerNumber))
            {
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: consumerNumber");
            }

            DataTable dataTable = service.GetInstallatedMetersByConsumerNumber(consumerNumber);
            return base.PackageAsOkResponse("", dataTable);
        }


        [HttpPost]
        [Route("api/AssetMgmt/MeterInstallations/GetInstalledMetersByMeterNumbers")]
        public IActionResult GetInstalledMetersByMeterNumbers([FromBody] List<string> meterNumbers)
        {
            if (meterNumbers.Count <= 0)
            {
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: meterNumbers");
            }

            DataTable dataTable = service.GetInstallatedMeters(meterNumbers);
            return base.PackageAsOkResponse("", dataTable);
        }

        [HttpPost("RetryFailedCommunication")]
        public IActionResult RetryFailedCommunication([FromQuery] string changeType, string targetUrl, [FromQuery] string authType = "appServiceKey", [FromQuery] string authValue = null)
        {
            try
            {
                logger.LogInformation("RetryFailedCommunication Called | ChangeType: {ChangeType}", changeType);

                // Example: Get URL from config or dynamic source
                //string targetUrl = configuration["NSCBaseUrl"];  // Assuming configuration injected

                service.ProcessRetryWithValidation(changeType, targetUrl, authType, authValue, null, sysConfiguration.JhatpatSyncCount);

                return Ok(new
                {
                    Message = $"Retry Process Completed for ChangeType: {changeType}",
                    ChangeType = changeType,
                    Status = "Success"
                });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "RetryFailedCommunication Failed | ChangeType: {ChangeType}", changeType);

                return BadRequest(new
                {
                    Error = ex.Message,
                    ChangeType = changeType,
                    Status = "Failed"
                });
            }
        }

        [HttpPost]
        [Route("WhatsAppIntegration")]
        public async Task<IActionResult> WhatsAppIntegration([FromBody] WhatsAppPayload payload)
        {
            if (payload == null)
                return BadRequest("Payload cannot be null.");

            var result = await service.whatsupService(payload);

            if (result.IsSuccess)
                return Ok(new { Message = result.Message });
            else
                return StatusCode(500, new { Message = result.Message, Details = result.ErrorDetails });
        }

        [HttpPost]
        [Route("api/AssetMgmt/UpdateMeterMode")]
        [BasicAuth]
        public async Task<IActionResult> RunUpdateAssetDataServiceFromJson([FromBody] List<UpdateMeterModeData> payload)
        {
            if (payload == null || !payload.Any())
                return BadRequest("No data provided.");

            string clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            var result = await service.UpdateMeterMode(payload, clientIp);
            return Ok(result);
        }

        [HttpPost]
        [Route("api/AssetMgmt/MeterInstallations/Get_NSC")]
        public async Task<IActionResult> GetNSCAsync(string status, string createdDateFrom, string createdDateTo, string appid)
        {
            try
            {
                if (!string.IsNullOrEmpty(status))
                {
                    status = char.ToUpper(status[0]) + status.Substring(1).ToLower();
                }


                DateTime? from = null;
                DateTime? to = null;

                if (!string.IsNullOrWhiteSpace(createdDateFrom))
                {
                    if (DateTime.TryParse(createdDateFrom, out DateTime fd))
                        from = fd;
                }

                if (!string.IsNullOrWhiteSpace(createdDateTo))
                {
                    if (DateTime.TryParse(createdDateTo, out DateTime td))
                        to = td;
                }

                if (string.IsNullOrWhiteSpace(appid))
                {
                    appid = null;
                }
                else
                {
                    appid = appid.Trim();
                }
                // --------------------------------------------
                //   CALL SERVICE (Service uses DateTime?)
                // --------------------------------------------
                var logs = await service.GetNSCFailedAsync(status, from, to, appid);

                if (logs == null || logs.Count == 0)
                {
                    var noDataResult = new
                    {
                        title = "NSC Details",
                        lastLoadTime = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),

                        view = new
                        {
                            dataGrid = new
                            {
                                headingData = new List<object>
{
    new
    {
        name = "Message",
        visible = true,
        columnName = "Message"
    }
},

                                options = new
                                {
                                    isShowSrNo = true,
                                    isEnableTranslation = true,
                                    showPaginationRow = false,
                                    serverPagination = false
                                },

                                rowData = new List<object>
{
    new Dictionary<string, object>
    {
        { "Message", "No Record Found." }
    }
},

                                pagination = new
                                {
                                    currentPage = 1,
                                    pageSize = 20,
                                    totalRecords = 0
                                }
                            }
                        },

                        operation = new
                        {
                            status = "Success",
                            date = DateTime.Now
                        }
                    };

                    return Ok(noDataResult);
                }

                // --------------------------------------------
                //   SINGLE RECORD OUTPUT
                // --------------------------------------------
                if (logs.Count == 1)
                {
                    var log = logs.First();

                    if (string.IsNullOrEmpty(log.RequestPayload))
                    {
                        return Ok(new { Message = "No valid NSC request payload found." });
                    }

                    var json = new JObject
                    {
                        ["RequestPayload"] = JObject.Parse(log.RequestPayload),
                        ["ResponsePayload"] = log.ResponsePayload ?? "",
                        ["status"] = log.Status ?? ""
                    };
                    var singleResult = BuildNscDetailView(json.ToString());
                    return Ok(singleResult);
                }

                // --------------------------------------------
                //   MULTIPLE RECORD OUTPUT
                // --------------------------------------------
                var mergedArray = new JArray(
                    logs
                        .Where(x => !string.IsNullOrEmpty(x.RequestPayload))
                        .Select(x => new JObject
                        {
                            ["RequestPayload"] = JObject.Parse(x.RequestPayload),
                            ["ResponsePayload"] = x.ResponsePayload ?? "",
                            ["status"] = x.Status ?? ""
                        })
                );

                var finalResult = BuildNscDetailView(mergedArray.ToString());
                return Ok(finalResult);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Error = "Failed to fetch NSC details",
                    Exception = ex.Message
                });
            }
        } 

        [HttpGet]
        [Route("api/AssetMgmt/MeterInstallations/Get_NSCByID/{appId}")]
        public async Task<IActionResult> GetNSCByAppIdAsync(string appId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(appId))
                {
                    return BadRequest(new
                    {
                        Message = "AppID is required."
                    });
                }

                var communicationLogs = await service.GetNSCFailedByAppIdAsync(
                    new List<string> { "Failed", "In progress" },
                    appId
                );

                var communicationLog = communicationLogs?.FirstOrDefault();

                if (communicationLog == null || string.IsNullOrEmpty(communicationLog.RequestPayload))
                {
                    return NotFound(new
                    {
                        Message = $"No meter NSC details found for AppID {appId}."
                    });
                }

                var result = BuildNscDetailViewByID(communicationLog.RequestPayload);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Error = "Failed to fetch NSC details",
                    Exception = ex.Message
                });
            }
        }


        [HttpPost]
        [Route("api/AssetMgmt/MeterInstallations/NSC")]
        public async Task<IActionResult> SendMeterInstallation([FromBody] MeterInstallationPayload payload)
        {
            if (payload == null)
                return BadRequest("Payload cannot be null.");
            try
            {
                //check for threshold
                var communicationLogs = await service.GetNSCFailedByAppIdAsync(
                    new List<string> { "Failed", "In progress" },
                    payload.NscMeteringAndConnectionDetailsTEntity.AppId
                );

                var communicationLog = communicationLogs?.FirstOrDefault();

                if (communicationLog == null || string.IsNullOrEmpty(communicationLog.RequestPayload))
                {
                    return NotFound(new
                    {
                        Message = $"No meter NSC details found for AppID {payload.NscMeteringAndConnectionDetailsTEntity.AppId}."
                    });
                }
                //Check the sysConfiguration.JhatpatSyncCount with communicationLog.SyncAttempts
                //else if (communicationLog.SyncAttempts >= sysConfiguration.JhatpatSyncCount)
                //{
                //    return Ok(new
                //    {
                //        status = "Failed",
                //        message = "Unable to update because the maximum attempt threshold has been reached.",
                //    });
                //}


                logger.LogInformation("Controller: Received meter installation request for AppId: {AppId}",
                    payload.NscMeteringAndConnectionDetailsTEntity.AppId);
                var result = await _mapper.RetrySendMeterInstallationAsync(payload);
                return Ok(new
                {
                    status = "Success",
                    message = result
                });

            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Controller: Error sending NSC installation for AppId: {AppId}",
                    payload.NscMeteringAndConnectionDetailsTEntity.AppId);
                return StatusCode(500, new
                {
                    status = "Failed",
                    message = ex.Message
                });
            }
        }
        [HttpGet]
        [Route("api/AssetMgmt/MeterInstallations/NSC/edit")]
        public async Task<IActionResult> GetNSCIsEdit()
        {
            try
            {
                List<NscIsEdit> result = await service.GetNscEditAsync();
                if (result == null)
                    return NotFound(new { message = "No data found" });
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Internal server error",
                    error = ex.Message
                });
            }
        }

        //[HttpGet]
        //[Route("api/AssetMgmt/MeterInstallations/GetNSCDashboard")]
        //public async Task<IActionResult> GetNSCDashboard(string fromdate, string todate)
        //{
        //    try
        //    {
        //        var data = await service.GetNSCDashboardAsync( fromdate, todate);
        //        return Ok(data);
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, ex.Message);
        //    }
        //}

        //[HttpGet]
        //[Route("api/AssetMgmt/MeterInstallations/GetNSCDashboardDetails")]
        //public async Task<IActionResult> GetNSCDashboardDetails( string fromdate, string todate, string type, string p_offhierarchy, string consumerno = null )         
        //{
        //    try
        //    {
        //        DataSet dataset;
        //        if (!string.IsNullOrWhiteSpace(consumerno))
        //        {
        //            dataset =  service.GetNSCDashboardDetailsByConsumerNOAsync(consumerno, type);
        //        }
        //        else
        //        {
        //            dataset =  service.GetNSCDashboardDetailsAsync(fromdate, todate, type, p_offhierarchy);
        //        }
             
        //        if (dataset == null || dataset.Tables.Count == 0 || dataset.Tables[0].Rows.Count == 0)
        //        {
        //            var bad = base.PackageAsBadResponse( consumerno, OperationStatus.ValidationFailure, new string[] { "No Record Found" } );
        //            return Ok(bad);
        //        }
        //        string jsonString = JsonConvert.SerializeObject(dataset.Tables[0]);
        //        var view = BuildNscDashboardDetailView(jsonString);

        //        return Ok(view);
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, ex.Message);
        //    }
        //}
        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                DataColumn meterNumber = dataTable.Columns["MeterNumber"];
                meterNumber.SetIsLink(true);
                meterNumber.SetRoute("viewMeterInstallation");

                dataTable.Columns["InstallationRemark"].SetNeedHover(true);
                dataTable.Columns["InstallationDate"].SetFormat("Date");

                var reasonForChange = masterDataConfiguration.GetmasterData("ReasonForChange");

                dataTable.Columns.Add("PaymentMode", typeof(string));

                foreach (DataColumn col in dataTable.Columns)
                {
                    col.ReadOnly = false;
                }

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ReasonForChange"] = reasonForChange?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("ReasonForChange")).Value;

                    string paymentMode = dr.ReadBool("IsPrePaid") ? "PrePaid" : "PostPaid";
                    dr["PaymentMode"] = paymentMode;
                }

                dataTable.Columns["PaymentMode"].SetOrdinal(dataTable.Columns["IsPrePaid"].Ordinal);
                dataTable.Columns.Remove("IsPrePaid");

                actions = actions ?? new List<Actions>();
                //actions.Add(new Actions { Label = "Update", ActionName = "Edit" });
                //actions.Add(new Actions { Label = "Meter MoveOut", ActionName = "MoveOut" });
                //actions.Add(new Actions { Label = "Meter Replacement", ActionName = "Replacement" });
                ////TODO: only for UPPCL
                //actions.Add(new Actions { Label = "Meter Sync", ActionName = "Sync" });
                //actions.Add(new Actions { Label = "Meter Resync", ActionName = "Resync" });


            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options, actions);
        }
        //public bool IsAllowedAMISPCode(string amispCode)
        //{
        //    var allowedCodes = new List<string> { "UPCL" };
        //    return allowedCodes.Contains(amispCode);
        //}
        protected override DownloadView BuildDownloadView(RangeRequest rangeRequest, DataTable dataTable)
        {
            DownloadView downloadView = null;

            if (dataTable.Columns.Count > 1)
            {
                dataTable.Columns.Add("ScrollNo", typeof(int));
                var reasonForChange = masterDataConfiguration.GetmasterData("ReasonForChange");
                int indexer = 1;

                dataTable.Columns.Add("Installation Date", typeof(string));
                dataTable.Columns["Installation Date"].SetOrdinal(dataTable.Columns["InstallationDate"].Ordinal);

                string shortDatePattern = user?.Configuration?.OrgConfig?.CultureInfo?.DateTimeFormats?.ShortDatePattern ?? "dd/MM/yyyy";

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ScrollNo"] = indexer++;
                    dr["ReasonForChange"] = reasonForChange.GetFindFirstOrDefault(x => x.Key == dr.ReadString("ReasonForChange")).Value;
                    dr["Installation Date"] = dr.ReadNullableDateTime("InstallationDate")?.ToString(shortDatePattern, CultureInfo.InvariantCulture);
                }

                downloadView = new DownloadView { Title = !string.IsNullOrEmpty(dataTable.TableName) ? dataTable.TableName : $"MeterInstallation" };

                dataTable.Columns["ScrollNo"].SetOrdinal(0);
                dataTable.Columns["ScrollNo"].ColumnName = "S.No.";
                dataTable.Columns["ConsumerNumber"].ColumnName = "Consumer Number";
                dataTable.Columns["MeterNumber"].ColumnName = "Meter Number";
                dataTable.Columns["PaymentMode"].ColumnName = "Payment Mode";
                dataTable.Columns["InitialReadingKWH"]!.ColumnName = "Initial Reading KWH";
                dataTable.Columns["InitialReadingKVAH"]!.ColumnName = "Initial Reading KVAH";
                dataTable.Columns["SanctionedLoad"].ColumnName = "Sanctioned Load";
                dataTable.Columns["OldMeterNumber"].ColumnName = "Old Meter Number";
                dataTable.Columns["ReasonForchange"].ColumnName = "Reason For change";
                dataTable.Columns["InstallationRemark"].ColumnName = "Installation Remark";

                dataTable.Columns.Remove("InstallationDate");

                downloadView.Data = dataTable;
            }

            return downloadView;
        }

        protected MeterInstallationDetailView BuildDetailView(DataSet dataSet)
        {
            MeterInstallationDetailView view = null;

            if (dataSet.Tables.Count > 0)
            {
                view = new MeterInstallationDetailView();
                var meter = dataSet.Tables[0];

                if (meter.Rows.Count > 0)
                {
                    view.ConsumerNumber = meter.Rows[0].ReadString("ConsumerNumber");
                    view.MeterNumber = meter.Rows[0].ReadString("MeterNumber");
                    view.Phase = meter.Rows[0].ReadString("Phase");
                    view.CTWC = meter.Rows[0].ReadString("CTWC");
                    view.InstallationType = meter.Rows[0].ReadString("InstallationType");
                    view.NatureOfPremises = meter.Rows[0].ReadString("NatureOfPremises");
                    view.InstallationDate = meter.Rows[0].ReadNullableDateTime("InstallationDate");
                    view.InstalledBy = meter.Rows[0].ReadString("InstalledBy");
                    view.InstallationAddress = meter.Rows[0].ReadString("InstallationAddress");
                    view.InstallationRemark = meter.Rows[0].ReadString("InstallationRemark");
                    view.SanctionedLoad = meter.Rows[0].ReadNullableDecimal("SanctionedLoad");
                    view.SanctionedLoadUnit = meter.Rows[0].ReadString("snctndloadunit");
                    view.TariffCategory = meter.Rows[0].ReadString("TariffCategory");
                    view.IsPrePaid = meter.Rows[0].ReadBool("IsPrePaid");
                    view.RechargeAmount = meter.Rows[0].ReadNullableInteger("RechargeAmount");
                    view.OldMeterNumber = meter.Rows[0].ReadString("OldMeterNumber");
                    view.LastReadingDate = meter.Rows[0].ReadNullableDateTime("LastReadingDate");
                    view.ReasonForChange = meter.Rows[0].ReadString("ReasonForchange");
                    view.OldMeterRemark = meter.Rows[0].ReadString("OldMeterRemark");
                    view.Latitude = meter.Rows[0].ReadNullableDecimal("Latitude");
                    view.Longitude = meter.Rows[0].ReadNullableDecimal("Longitude");
                    view.NetworkDeviceCode = meter.Rows[0].ReadString("NetworkDeviceCode");
                    view.OfficeHierarchy = meter.Rows[0].ReadString("OfficeHierarchy");
                    view.DTType = meter.Rows[0].ReadString("DTType");
                    view.DTCapacity = meter.Rows[0].ReadDecimal("DTCapacity");
                    view.FeederType = meter.Rows[0].ReadString("FeederType");

                    view.Consumername = meter.Rows[0].ReadString("consumername");
                    //view.Newmetermake = meter.Rows[0].ReadString("newmetermake");
                    //view.Isoldmeterreadingvisible = meter.Rows[0].ReadBool("isoldmeterreadingvisible");
                    view.Oldmetermake = meter.Rows[0].ReadString("oldmetermake");
                    view.Oldmeterstatus = meter.Rows[0].ReadString("oldmeterstatus");

                    view.SubStationName = meter.Rows[0].ReadString("SubStationName");
                    view.SubStationCode = meter.Rows[0].ReadString("SubStationCode");
                    view.FeederName = meter.Rows[0].ReadString("FeederName");
                    view.FeederCode = meter.Rows[0].ReadString("FeederCode");
                    view.DtName = meter.Rows[0].ReadString("DtName");
                    view.DtCode = meter.Rows[0].ReadString("DtCode");


                    view.CTRatio = meter.Rows[0].ReadString("CTRatio");
                    view.PTRatio = meter.Rows[0].ReadString("PTRatio");
                    view.ExternalCTRatio = meter.Rows[0].ReadString("ExternalCTRatio");
                    view.ExternalPTRatio = meter.Rows[0].ReadString("ExternalPTRatio");
                    view.MF = meter.Rows[0].ReadString("MF");

                    view.InitialMeterSeals = dataSet.Tables[1];
                    view.InitialMeterReadings = dataSet.Tables[2];
                    view.InitialMeterImagesAndVideo = dataSet.Tables[3];

                    if (view.InitialMeterImagesAndVideo != null && view.InitialMeterImagesAndVideo.Rows.Count > 0)
                    {
                        view.InitialMeterImagesAndVideo.Columns.Add("InitialMeterThumbnailImages", typeof(byte[]));

                        if (sysConfiguration.IsThumbnailGenerate)
                        {
                            Parallel.ForEach(view.InitialMeterImagesAndVideo.Rows.Cast<DataRow>().ToList(), new ParallelOptions { MaxDegreeOfParallelism = 8 }, dr =>
                             {
                                 string fileLocation = Path.Combine(dr.ReadString("FilePath"), dr.ReadString("FileName"));
                                 if (System.IO.File.Exists(fileLocation))
                                 {
                                     if (dr.ReadString("FileType") != "Video")
                                     {
                                         dr["InitialMeterThumbnailImages"] = base.GenerateThumbnail($"{fileLocation}").Result;
                                     }
                                 }
                             });
                        }

                        view.InitialMeterImagesAndVideo.Columns.Remove("FilePath");
                    }

                    if (!string.IsNullOrEmpty(view.OldMeterNumber))
                    {
                        view.OldMeterSealsDetail = dataSet.Tables[4];
                        view.OldMeterReadings = dataSet.Tables[5];
                        view.OldMeterImagesAndVideo = dataSet.Tables[6];

                        if (view.OldMeterImagesAndVideo != null && view.OldMeterImagesAndVideo.Rows.Count > 0)
                        {
                            view.OldMeterImagesAndVideo.Columns.Add("OldMeterThumbnailImages", typeof(byte[]));

                            if (sysConfiguration.IsThumbnailGenerate)
                            {
                                Parallel.ForEach(view.OldMeterImagesAndVideo.Rows.Cast<DataRow>().ToList(), new ParallelOptions { MaxDegreeOfParallelism = 8 }, dr =>
                                {
                                    string fileLocation = Path.Combine(dr.ReadString("FilePath"), dr.ReadString("FileName"));

                                    if (!fileLocation.ToLower().StartsWith("http://") || !fileLocation.ToLower().StartsWith("https://") && System.IO.File.Exists(fileLocation))
                                    {
                                        if (dr.ReadString("FileType") != "Video")
                                        {
                                            dr["OldMeterThumbnailImages"] = base.GenerateThumbnail($"{fileLocation}").Result;
                                        }
                                    }
                                });
                            }

                            view.OldMeterImagesAndVideo.Columns.Remove("FilePath");
                        }
                    }
                }
            }

            return view;
        }
        protected List<NSCDashboardDetailsResponse> BuildNSCDetailView(DataSet dataSet)
        {
            var result = new List<NSCDashboardDetailsResponse>();

            if (dataSet.Tables.Count > 0)
            {
                var meter = dataSet.Tables[0];

                foreach (DataRow row in meter.Rows)
                {
                    var view = new NSCDashboardDetailsResponse
                    {
                        ConsumerName = row.ReadString("consumername"),
                        ConsumerNo = row.ReadString("consumerno"),
                        phase = row.ReadString("phase"),
                        paymentmode = row.ReadString("paymentmode"),
                        installtype = row.ReadString("installtype")
                    };

                    result.Add(view);
                }
            }

            return result;
        }

        protected MeterInstallationView BuildInstallationDetailView(DataSet dataSet)
        {
            MeterInstallationView view = null;

            if (dataSet.Tables.Count > 0)
            {
                view = new MeterInstallationView();
                var meter = dataSet.Tables[0];

                if (meter.Rows.Count > 0)
                {
                    view.ConsumerNumber = meter.Rows[0].ReadString("ConsumerNumber");
                    view.MeterNumber = meter.Rows[0].ReadString("MeterNumber");
                    view.Phase = meter.Rows[0].ReadString("Phase");
                    view.CTWC = meter.Rows[0].ReadString("CTWC");
                    view.InstallationType = meter.Rows[0].ReadString("InstallationType");
                    view.NatureOfPremises = meter.Rows[0].ReadString("NatureOfPremises");
                    view.InstallationDate = meter.Rows[0].ReadNullableDateTime("InstallationDate");
                    view.InstalledBy = meter.Rows[0].ReadString("InstalledBy");
                    view.InstallationAddress = meter.Rows[0].ReadString("InstallationAddress");
                    view.InstallationRemark = meter.Rows[0].ReadString("InstallationRemark");
                    view.SanctionedLoad = meter.Rows[0].ReadNullableDecimal("SanctionedLoad");
                    view.TariffCategory = meter.Rows[0].ReadString("TariffCategory");
                    view.IsPrePaid = meter.Rows[0].ReadBool("IsPrePaid");
                    view.RechargeAmount = meter.Rows[0].ReadNullableInteger("RechargeAmount");
                    view.Latitude = meter.Rows[0].ReadNullableDecimal("Latitude");
                    view.Longitude = meter.Rows[0].ReadNullableDecimal("Longitude");
                    view.NetworkDeviceCode = meter.Rows[0].ReadString("NetworkDeviceCode");
                    view.OfficeHierarchy = meter.Rows[0].ReadString("OfficeHierarchy");
                }

                if (dataSet.Tables.Count == 4)
                {
                    view.InitialMeterSeals = dataSet.Tables[1];
                    view.InitialMeterReadings = dataSet.Tables[2];
                    view.InitialMeterImagesAndVideo = dataSet.Tables[3];

                    if (view.InitialMeterImagesAndVideo != null && view.InitialMeterImagesAndVideo.Rows.Count > 0)
                    {
                        view.InitialMeterImagesAndVideo.Columns.Add("InitialMeterThumbnailImages", typeof(byte[]));

                        Parallel.ForEach(view.InitialMeterImagesAndVideo.Rows.Cast<DataRow>().ToList(), new ParallelOptions { MaxDegreeOfParallelism = 8 }, dr =>
                        {
                            string fileLocation = Path.Combine(dr.ReadString("FilePath"), dr.ReadString("FileName"));
                            //fileLocation = fileLocation.Replace("E:", "E:");
                            logger.LogInformation($"Meter- {view.MeterNumber}, FileLocation - {fileLocation}");
                            if (System.IO.File.Exists(fileLocation))
                            {
                                if (dr.ReadString("FileType") != "Video")
                                {
                                    dr["InitialMeterThumbnailImages"] = base.GenerateThumbnail($"{fileLocation}").Result;
                                }
                            }
                        });

                        view.InitialMeterImagesAndVideo.Columns.Remove("FilePath");
                    }
                }
            }

            return view;
        }

        private RangeRequest BuildRangeRequest(string base64JsonString)
        {
            const string filterKeyCreatedDateFrom = "installationDateFrom";
            const string filterKeyCreatedDateTo = "installationDateTo";
            RangeRequest rangeRequest = null;
            int? start = null;
            int? end = null;
            int? totalRecords = null;
            Dictionary<string, string> search = null;
            Dictionary<string, object> filters = null;

            if (string.IsNullOrWhiteSpace(base64JsonString))
            {
                start = 1;
                end = 20;
                filters = new Dictionary<string, object>() {
                    { "installationDateFrom", System.DateTime.Now.Date.AddDays(-180)},
                     { "installationDateTo", System.DateTime.Now.Date.AddDays(1).AddMinutes(-1)},
                };

                rangeRequest = base.BuildRangeRequest(null, start, end, totalRecords, search, filters);
            }
            else
            {
                rangeRequest = base.BuildRangeRequest(base64JsonString);
                filters = rangeRequest.Filters;

                if (filters is not null)
                {
                    if (filters.ContainsKey(filterKeyCreatedDateFrom))
                    {
                        filters[filterKeyCreatedDateFrom] = GetDateTimeFromJsonFixFormat(filters[filterKeyCreatedDateFrom].ToString());
                    }

                    if (filters.ContainsKey(filterKeyCreatedDateTo))
                    {
                        var filterCreatedDate = Convert.ToDateTime(filters[filterKeyCreatedDateTo]).ToString("yyyy-MM-ddT00:00:00zzz");
                        filterCreatedDate = Convert.ToDateTime(filterCreatedDate).AddDays(1).AddSeconds(-1).ToString("yyyy-MM-ddTHH:mm:sszzz");
                        filters[filterKeyCreatedDateTo] = GetDateTimeFromJsonFixFormat(filterCreatedDate.ToString());
                    }
                }
            }

            return rangeRequest;
        }

        private RangeRequest BuildRangeSearchRequest(string base64JsonString)
        {
            const string filterKeyCreatedDateFrom = "installationDateFrom";
            const string filterKeyCreatedDateTo = "installationDateTo";
            RangeRequest rangeRequest = null;
            Dictionary<string, object> filters = null;

            rangeRequest = base.BuildRangeRequest(base64JsonString);
            filters = rangeRequest?.Filters;
            rangeRequest.Start = 1;
            rangeRequest.End = 10;

            if (filters is not null)
            {
                if (filters.ContainsKey(filterKeyCreatedDateFrom))
                {
                    filters[filterKeyCreatedDateFrom] = GetDateTimeFromJsonFixFormat(filters[filterKeyCreatedDateFrom].ToString());
                }

                if (filters.ContainsKey(filterKeyCreatedDateTo))
                {
                    var filterCreatedDate = Convert.ToDateTime(filters[filterKeyCreatedDateTo]).ToString("yyyy-MM-ddT00:00:00zzz");
                    filterCreatedDate = Convert.ToDateTime(filterCreatedDate).AddDays(1).AddSeconds(-1).ToString("yyyy-MM-ddTHH:mm:sszzz");
                    filters[filterKeyCreatedDateTo] = GetDateTimeFromJsonFixFormat(filterCreatedDate.ToString());
                }
            }

            return rangeRequest;
        }
        protected object BuildNscDetailView(string jsonString)
        {
            if (string.IsNullOrEmpty(jsonString))
                return null;

            List<object> rowData = new List<object>();

            JToken parsed = JToken.Parse(jsonString);

            if (parsed is JArray arr)
            {
                foreach (var item in arr)
                    AddRowData(item, rowData);
            }
            else if (parsed.Type == JTokenType.Object)
            {
                AddRowData(parsed, rowData);
            }
            var headingData = new List<object>
            {
                new { name = "AppId", visible = true, columnName = "AppId" },
                new { name = "MeterSrno", visible = true, columnName = "MeterSrno" },
                new { name = "MeterMake", visible = true, columnName = "MeterMake" },
                new { name = "MeterInstalldate", visible = true, columnName = "MeterInstalldate" },
                new { name = "MeterType", visible = true, columnName = "MeterType" },
                new { name = "RatingOfmeter", visible = true, columnName = "RatingOfmeter" },
                new { name = "StatusRemark", visible = true, columnName = "StatusRemark" },
                new { name = "Status", visible = true, columnName = "Status" }
            };
            var actions = new List<object>
            {
                new { label = "Update", actionName = "Edit" }
            };
            var finalView = new
            {
                title = "NSC Details",
                lastLoadTime = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                view = new
                {
                    dataGrid = new
                    {
                        headingData = headingData,
                        options = new
                        {
                            isShowSrNo = true,
                            isEnableTranslation = true,
                            showPaginationRow = false,
                            serverPagination = false
                        },
                        rowData = rowData,
                        actions = actions,
                        pagination = new
                        {
                            currentPage = 1,
                            pageSize = rowData.Count,
                            totalRecords = rowData.Count
                        }
                    }
                },
                operation = new
                {
                    status = "Success",
                    date = DateTime.Now
                }
            };
            return finalView;
        }

        private void AddRowData(JToken raw, List<object> rowData)
        {
            var meter = raw["RequestPayload"]?["nscMeteringAndConnectionDetailsTEntity"];
            if (meter == null)
                return;

            var obj = meter.Children<JProperty>()
                .ToDictionary(
                    prop => char.ToUpper(prop.Name[0]) + prop.Name.Substring(1),
                    prop => (object)prop.Value?.ToString() ?? ""
                );

            obj["StatusRemark"] = raw["ResponsePayload"]?.ToString() ?? "";
            obj["Status"] = raw["status"]?.ToString() ?? "";

            rowData.Add(obj);
        }

        protected object BuildNscDetailViewByID(string jsonString)
        {
            if (string.IsNullOrEmpty(jsonString))
                return null;
            JObject raw = JsonConvert.DeserializeObject<JObject>(jsonString);
            if (raw == null)
                return null;
            var payload = new MeterInstallationPayload();
            // Mapping Entities
            payload.NscMeteringAndConnectionDetailsTEntity =
                raw["nscMeteringAndConnectionDetailsTEntity"]?.ToObject<NscMeteringAndConnectionDetails>();
            payload.NscFeasibilityDetailsTEntity =
                raw["nscFeasibilityDetailsTEntity"]?.ToObject<NscFeasibilityDetails>();

            payload.WfmMeteringAndConnectionRequest =
                raw["wfmMeteringAndConnectionRequest"]?.ToObject<WfmMeteringAndConnectionRequest>();

            payload.MeterReadingMasterEntities =
                raw["meterReadingMasterEntities"]?.ToObject<List<MeterReadingMasterEntity>>();

            var finalJson = new
            {
                title = "NSC Edit Details",
                lastLoadTime = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fffffffzzz"),
                data = new
                {
                    nscMeteringAndConnectionDetailsTEntity = new
                    {
                        appId = payload.NscMeteringAndConnectionDetailsTEntity?.AppId,
                        meterSrno = payload.NscMeteringAndConnectionDetailsTEntity?.MeterSrno,
                        meterMake = payload.NscMeteringAndConnectionDetailsTEntity?.MeterMake,
                        meterInstalldate = payload.NscMeteringAndConnectionDetailsTEntity?.MeterInstalldate,
                        meterManufacturersealNumber = payload.NscMeteringAndConnectionDetailsTEntity?.MeterManufacturersealNumber,
                        meterType = payload.NscMeteringAndConnectionDetailsTEntity?.MeterType,
                        ratingOfmeter = payload.NscMeteringAndConnectionDetailsTEntity?.RatingOfmeter,
                        netMeterFlag = payload.NscMeteringAndConnectionDetailsTEntity?.NetMeterFlag,
                        lineCTRatio = payload.NscMeteringAndConnectionDetailsTEntity?.LineCTRatio,
                        linePTRatio = payload.NscMeteringAndConnectionDetailsTEntity?.LinePTRatio,
                        meterPTRatio = payload.NscMeteringAndConnectionDetailsTEntity?.MeterPTRatio,
                        meterCTRatio = payload.NscMeteringAndConnectionDetailsTEntity?.MeterCTRatio
                    },
                    nscFeasibilityDetailsTEntity = new
                    {
                        amispCode = payload.NscFeasibilityDetailsTEntity?.AmispCode,
                        longitude = payload.NscFeasibilityDetailsTEntity?.Longitude,
                        latitude = payload.NscFeasibilityDetailsTEntity?.Latitude,
                        dtrCode = payload.NscFeasibilityDetailsTEntity?.DtrCode,
                        feederCode = payload.NscFeasibilityDetailsTEntity?.FeederCode,
                        substaionCode = payload.NscFeasibilityDetailsTEntity?.SubstaionCode
                    },

                    wfmMeteringAndConnectionRequest = new
                    {
                        numberOfBoxSeal = payload.WfmMeteringAndConnectionRequest?.NumberOfBoxSeal?
                                .Select(s => new
                                {
                                    typeOfSeal = s.TypeOfSeal,
                                    sealValue = s.SealValue
                                }).ToList(),

                        numberOfmeterChamberseal = payload.WfmMeteringAndConnectionRequest?.NumberOfmeterChamberseal?
                                .Select(s => new
                                {
                                    typeOfSeal = s.TypeOfSeal,
                                    sealValue = s.SealValue
                                }).ToList(),

                        numberOfCTChamberSeal = payload.WfmMeteringAndConnectionRequest?.NumberOfCTChamberSeal?
                                .Select(s => new
                                {
                                    typeOfSeal = s.TypeOfSeal,
                                    sealValue = s.SealValue
                                }).ToList(),

                        numberOfmeterTPSeal = payload.WfmMeteringAndConnectionRequest?.NumberOfmeterTPSeal?
                                .Select(s => new
                                {
                                    typeOfSeal = s.TypeOfSeal,
                                    sealValue = s.SealValue
                                }).ToList(),

                        numberOfNICSeal = payload.WfmMeteringAndConnectionRequest?.NumberOfNICSeal?
                                .Select(s => new
                                {
                                    typeOfSeal = s.TypeOfSeal,
                                    sealValue = s.SealValue
                                }).ToList(),

                        numberOfmeterBodyseal = payload.WfmMeteringAndConnectionRequest?.NumberOfmeterBodyseal?
                                .Select(s => new
                                {
                                    typeOfSeal = s.TypeOfSeal,
                                    sealValue = s.SealValue
                                }).ToList(),
                        numberOfmeterManufacturerseal = payload.WfmMeteringAndConnectionRequest?.NumberOfmeterManufacturerseal?
                                .Select(s => new
                                {
                                    typeOfSeal = s.TypeOfSeal,
                                    sealValue = s.SealValue
                                }).ToList()
                    },
                    meterReadingMasterEntities = payload.MeterReadingMasterEntities?
                                    .Select(r => new
                                    {
                                        unit = r.Unit,
                                        tou = r.Tou,
                                        registerReading = r.RegisterReading
                                    }).ToList()
                },

                operation = new
                {
                    status = "Success",
                    date = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fffffffzzz")
                }
            };
            return JsonConvert.SerializeObject(finalJson, Formatting.Indented);
        }

        [HttpGet]
        [Route("api/AssetMgmt/MSEDCL/GetAvgUnits/{mtrno}")]
        public async Task<IActionResult> MSEDCLGetAvgUnitsByMtrNo([FromRoute] string mtrno)
        {
            if (string.IsNullOrEmpty(mtrno))
            {
                throw new ArgumentNullException(nameof(mtrno), "mtrno cannot be null");
            }
            string avgUnits = await service.GetMeterNumberByMtrNo(mtrno);

            return Ok(new
            {
                avgUnit = avgUnits
            });

        }

        [HttpPost]
        [Route("api/AssetMgmt/MeterInstallations/MeterStatusLookup")]
        [BasicAuth]
        public async Task<IActionResult> StatusLookup([FromBody] Dictionary<string, string> request)
        {
            if (request == null || request.Count == 0)
                return BadRequest(new { message = "At least one lookup field must be provided." });

            if (request.Count > 1)
                return BadRequest(new { message = "Only one lookup field is allowed per request." });

            var entry = request.First();
            string lookupKey = entry.Key;
            string lookupValue = entry.Value;

            if (string.IsNullOrWhiteSpace(lookupValue))
                return BadRequest(new { message = "Lookup value cannot be empty." });

            try
            {
                var result = await service.GetInstallationStatusAsync(lookupKey, lookupValue);

                return Ok(new
                {
                    mdmStatus = result.MdmStatus,
                    mdmToUbsRmsStatus = result.MdmToUbsRmsStatus,
                    ubsRmsStatus = result.UbsRmsStatus,
                    mdmKnoStatus = result.MdmKnoStatus
                });
            }
            catch (Exception ex)
            {
                string maskedValue = lookupValue?.Length > 3
                    ? lookupValue.Substring(0, 3) + "***"
                    : "***";
                logger.LogError(ex, "StatusLookup failed | Key: {LookupKey}, Value: {LookupValue}", lookupKey, maskedValue);
                return StatusCode(500, new { error = "An error occurred while processing the request.", message = ex.Message });
            }
        }


        #region jvvnl
        protected object BuildNscDashboardDetailView(string jsonString)
        {
            if (string.IsNullOrEmpty(jsonString))
                return null;

            List<object> rowData = new List<object>();

            JToken parsed = JToken.Parse(jsonString);

            if (parsed is JArray arr)
            {
                foreach (var item in arr)
                    AddRowDashboardData(item, rowData);
            }
            else if (parsed.Type == JTokenType.Object)
            {
                AddRowDashboardData(parsed, rowData);
            }
            var headingData = new List<object>
            {
                new { name = "Consumer No", columnName = "ConsumerNo" },
                new { name = "Meter No", columnName = "MtrNo" },
                new { name = "Consumer Name", columnName = "ConsumerName" },
                new { name = "Phase", columnName = "Phase" },
                new { name = "Payment Mode", columnName = "PaymentMode" },
                new { name = "Install Type", columnName = "InstallType" },
            
                new { name = "Zone", columnName = "Zone" },
                new { name = "Circle", columnName = "Circle" },
                new { name = "Division", columnName = "Division" },
                new { name = "Subdivision", columnName = "Subdivision" },
            
                new { name = "RequestID", columnName = "RequestId" },
                new { name = "RequestDate", columnName = "RequestDateTime" },
            
                new { name = "PushStatus", columnName = "PushStatus" },
                new { name = "PushTime", columnName = "PushTimestamp" },
            
                new { name = "InstallationStatus", columnName = "InstallationStatus" },
                new { name = "InstallationTime", columnName = "InstallationTimestamp" },
            
                new { name = "UBSResponse", columnName = "UBSResponse" },
                new { name = "SyncDate", columnName = "MeterSyncDate" },
                new { name = "SyncRemark", columnName = "MeterSyncRemark" },
            
                new { name = "KNo", columnName = "KNo" },
                new { name = "KNoReceivedDate", columnName = "KNoReceivedDate" },
                new { name = "KNoSynced", columnName = "KNoSynced" },
                new { name = "KNoSyncDate", columnName = "KNoSyncDate" }
            };
            var actions = new List<object>
            {
                new { label = "Update", actionName = "Edit" }
            };
            var finalView = new
            {
                title = "NSC Details",
                lastLoadTime = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                view = new
                {
                    dataGrid = new
                    {
                        headingData = headingData,
                        options = new
                        {
                            isShowSrNo = true,
                            isEnableTranslation = true,
                            showPaginationRow = false,
                            serverPagination = false
                        },
                        rowData = rowData,
                        actions = actions,
                        pagination = new
                        {
                            currentPage = 1,
                            pageSize = rowData.Count,
                            totalRecords = rowData.Count
                        }
                    }
                },
                operation = new
                {
                    status = "Success",
                    date = DateTime.Now
                }
            };
            return finalView;
        }
        private void AddRowDashboardData(JToken raw, List<object> rowData)
        {
            var obj = new Dictionary<string, object>();

            obj["ConsumerNo"] = raw["ConsumerNo"]?.ToString() ?? "";
            obj["MtrNo"] = raw["MtrNo"]?.ToString() ?? "";
            obj["ConsumerName"] = raw["ConsumerName"]?.ToString() ?? "";
            obj["Phase"] = raw["Phase"]?.ToString() ?? "";
            obj["PaymentMode"] = raw["PaymentMode"]?.ToString() ?? "";
            obj["InstallType"] = raw["InstallType"]?.ToString() ?? "";

           
            obj["Zone"] = raw["Zone"]?.ToString() ?? "";
            obj["Circle"] = raw["Circle"]?.ToString() ?? "";
            obj["Division"] = raw["Division"]?.ToString() ?? "";
            obj["Subdivision"] = raw["Subdivision"]?.ToString() ?? "";

            
            obj["RequestId"] = raw["RequestId"]?.ToString() ?? "";
            obj["RequestDateTime"] = raw["RequestDateTime"]?.ToString() ?? "";

            
            obj["PushStatus"] = raw["PushStatus"]?.ToString() ?? "";
            obj["PushTimestamp"] = raw["PushTimestamp"]?.ToString() ?? "";

            
            obj["InstallationStatus"] = raw["InstallationStatus"]?.ToString() ?? "";
            obj["InstallationTimestamp"] = raw["InstallationTimestamp"]?.ToString() ?? "";

            
            obj["UBSResponse"] = raw["UBSResponse"]?.ToString() ?? "";
            obj["MeterSyncDate"] = raw["MeterSyncDate"]?.ToString() ?? "";
            obj["MeterSyncRemark"] = raw["MeterSyncRemark"]?.ToString() ?? "";

            
            obj["KNo"] = raw["KNo"]?.ToString() ?? "";
            obj["KNoReceivedDate"] = raw["KNoReceivedDate"]?.ToString() ?? "";
            obj["KNoSynced"] = raw["KNoSynced"]?.ToString() ?? "";
            obj["KNoSyncDate"] = raw["KNoSyncDate"]?.ToString() ?? "";

            rowData.Add(obj);
        }
        #endregion

        #region MSEDCL Circle Wise Summary Report
        [HttpGet("api/AssetMgmt/MSEDCL/wfm-installation-report")]
        public async Task<IActionResult> GetWFMInstallationReport(
    string region = null,
    string zone = null,
    string circle = null)
        {
            var result = await service.GetWFMInstallationReport(
                region,
                zone,
                circle);

            return Ok(result);
        }


        #endregion
    }
}    
