using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MSEDCL;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.WorkFlowMapping;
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
using Providers;
using Providers.Repository.Data.DTOs.Enum;
using Providers.Repository.Data.DTOs.Request;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;
using static Providers.Repository.Data.DTOs.Enum.AssetEnum;

namespace API.Controllers
{
    //[Authorize]
    public class MSEDCL_MeterInstallationController : BaseAssetMgmtController
    {
        private readonly IMeterInstallationService service;
        private readonly ILogger<MSEDCL_MeterInstallationController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;
        public MSEDCL_MeterInstallationController(IMeterInstallationService installationService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<MSEDCL_MeterInstallationController> logger)
       : base(installationService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = installationService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
        }

        /// <summary>
        /// upsert dt and feeder meter
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        /// <exception cref="System.ArgumentNullException"></exception>
        [HttpPost]
        [Route("api/AssetMgmt/MSEDCL/MeterInstallations_MSEDCL/New")]
        public IActionResult Add_MSEDCL([FromBody] PostRequest<MeterInstallation_MSEDCL> request)
        {
            // Log the request
            logger.LogInformation("Received MeterInstallation request: {@Request}", request);
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                logger.LogWarning("Null parameter: {ParamName}", req);
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }
            request.Entity.MeterRole = GetMeterRole(request.Entity.MeterCategory);
            //for check meter, PD, UAN, Ok meter 
            request.Entity.IsInserted = request.Entity.IsInserted;
            request.Entity.ConsumerUAN = request.Entity.ConsumerUAN;
            request.Entity.ServiceConnectionId = request.Entity.ServiceConnectionId;
            request.Entity.MeterRole = GetMeterRole(request.Entity.MeterCategory);
            request.Entity.MeterRoleId = (short)request.Entity.MeterRole;

            string source = request?.Entity?.Extension?.GetValueOrDefault("source");
            IActionResult response;
            //conditional check for meter life cycle part
            if (source == LifecycleSource.PD.ToString())//delete Meter from MI and back to inventary
            {
                response = base.DeleteResource(request.Entity, LifecycleSource.PD.ToString());
            }
            else if (request.Entity.IsInserted == 1)//1 means always insert
            {
                if (request.Entity.MeterRole.HasValue && request.Entity.MeterRole == MeterRole.CheckMeter)
                {
                    response = base.MSEDCL_AddResource(request.Entity, MeterRole.CheckMeter.ToString());
                }
                else
                {
                    response = base.MSEDCL_AddResource(request.Entity);
                }
            }
            else if (request.Entity.IsInserted == 0)//0 means always insert
            {
                response = base.UpdateResource(request, "EDIT");
            }
            else
            {
                response = base.MSEDCL_AddResource(request.Entity);
            }

            return response; 
        }

        [Obsolete]
        [HttpPost]
        [Route("api/AssetMgmt/MSEDCL/Consumer/MI/New")]
        public IActionResult MeterInstallation([FromBody] PostRequest<MI> request)
        {
            // Log the request
            logger.LogInformation("Received MeterInstallation request: {@Request}", request);

            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                logger.LogWarning("Null parameter: {ParamName}", req);
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }
            request.Entity.MeterRole = GetMeterRole(request.Entity.MeterCategory);
            string source = request?.Entity?.Extension?.GetValueOrDefault("source");
            IActionResult response;
            //conditional check for meter life cycle part
            if (source == LifecycleSource.PD.ToString())//delete Meter from MI and back to inventary
            {
                response = base.DeleteResource(request.Entity, LifecycleSource.PD.ToString());
            }
            else if (request.Entity.IsInserted == 1)//1 means always insert
            {
                if (request.Entity.MeterRole.HasValue && request.Entity.MeterRole == MeterRole.CheckMeter)
                {
                    response = base.MI_Add(request.Entity, MeterRole.CheckMeter.ToString());
                }
                else
                {
                    response = base.MI_Add(request.Entity);
                }
            }
            else if (request.Entity.IsInserted == 0)//0 means always insert
            {
                response = base.UpdateResource(request.Entity, "EDIT");
            }
            else
            {
                response = base.MI_Add(request.Entity);
            }

            return response;
        }

        [HttpPost]
        [ServiceFilter(typeof(UpperCaseJsonResultFilter))]
        [Route("api/AssetMgmt/MSEDCL/Master/DTC")]
        public IActionResult DTCMaster([FromBody] DTCmaster_msedcl[] request)
        {
            
            try
            {
                if (request is null)
                {
                    string req = request is null ? "request" : "request.Entity";
                    throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
                }

                // Log the request payload
                logger.LogInformation("DTCMaster - Request Received: {Request}", JsonConvert.SerializeObject(request));

                // Call your base method and capture response
                var response = base.DTCmaster_Add(request);

                // Log the response
                logger.LogInformation("DTCMaster - Response Sent: {Response}", JsonConvert.SerializeObject(response));

                return response;
            }
            catch (Exception ex) 
            {
                logger.LogError(ex, "DTCMaster - Exception occurred");
                throw;
            }

            //return base.DTCmaster_Add(request);
        }
        [HttpPost]
        [ServiceFilter(typeof(UpperCaseJsonResultFilter))]
        [Route("api/AssetMgmt/MSEDCL/Master/Feeder")]
        public IActionResult FeederMaster([FromBody] FeederMaster_msedcl[] request)
        {
            try
            {
                if (request is null)
                {
                    string req = request is null ? "request" : "request.Entity";
                    throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
                }
                // Log the request payload
                logger.LogInformation("FeederMaster - Request Received: {Request}", JsonConvert.SerializeObject(request));

                // Call your base method and capture response
                var response = base.Feedermaster_Add(request);

                // Log the response
                logger.LogInformation("FeederMaster - Response Sent: {Response}", JsonConvert.SerializeObject(response));

                return response;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "FeederMaster - Exception occurred");
                throw;
            }

        }
        [HttpPost]
        [ServiceFilter(typeof(UpperCaseJsonResultFilter))]
        [Route("api/AssetMgmt/MSEDCL/Master/Substation")]
        public IActionResult Substationmaster([FromBody] SubstationMaster_msedcl[] request)
        {
            try
            {
                if (request is null)
                {
                    string req = request is null ? "request" : "request.Entity";
                    throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
                }
                // Log the request payload
                logger.LogInformation("SubstationMaster - Request Received: {Request}", JsonConvert.SerializeObject(request));

                // Call your base method and capture response
                var response = base.Substationmaster_Add(request);

                // Log the response
                logger.LogInformation("SubstationMaster - Response Sent: {Response}", JsonConvert.SerializeObject(response));

                return response;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "SubstationMaster - Exception occurred");
                throw;
            }
          
        }
        [HttpGet]
        [Route("api/AssetMgmt/MSEDCL/MeterInstallations")]
        [Route("api/AssetMgmt/MSEDCL/MeterInstallations/{meterNumber}")]
        public IActionResult List([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataSet ds = service.MSEDCL_GetDetails(meterNumber);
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

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ReasonForChange"] = reasonForChange?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("ReasonForChange")).Value;

                    string paymentMode = dr.ReadBool("IsPrePaid") ? "PrePaid" : "PostPaid";
                    dr["PaymentMode"] = paymentMode;
                }

                dataTable.Columns["PaymentMode"].SetOrdinal(dataTable.Columns["IsPrePaid"].Ordinal);
                dataTable.Columns.Remove("IsPrePaid");

                actions = actions ?? new List<Actions>();
                actions.Add(new Actions { Label = "Update", ActionName = "Edit" });
                actions.Add(new Actions { Label = "Meter MoveOut", ActionName = "MoveOut" });
                actions.Add(new Actions { Label = "Meter Replacement", ActionName = "Replacement" });
            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options, actions);
        }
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
        protected MSEDCL_MeterInstallationDetailView BuildDetailView(DataSet dataSet)
        {
            MSEDCL_MeterInstallationDetailView view = null;

            if (dataSet.Tables.Count > 0)
            {
                view = new MSEDCL_MeterInstallationDetailView();
                var meter = dataSet.Tables[0];
                var meterInstallation = dataSet.Tables[4];

                if (meter.Rows.Count > 0)
                {
                    view.ConsumerNumber = meter.Rows[0].ReadString("ConsumerNumber") ?? string.Empty;
                    view.MeterNumber = meter.Rows[0].ReadString("MeterNumber") ?? string.Empty;
                    view.Phase = meter.Rows[0].ReadString("Phase") ?? string.Empty;
                    view.CTWC = meter.Rows[0].ReadString("CTWC") ?? string.Empty;
                    view.InstallationType = meter.Rows[0].ReadString("InstallationType") ?? string.Empty;
                    view.NatureOfPremises = meter.Rows[0].ReadString("NatureOfPremises") ?? string.Empty;
                    view.InstallationDate = meter.Rows[0].ReadNullableDateTime("InstallationDate") ?? null;
                    view.InstalledBy = meter.Rows[0].ReadString("InstalledBy") ?? string.Empty;
                    view.InstallationAddress = meter.Rows[0].ReadString("InstallationAddress") ?? string.Empty;
                    view.InstallationRemark = meter.Rows[0].ReadString("InstallationRemark") ?? string.Empty;
                    view.SanctionedLoad = meter.Rows[0].ReadNullableDecimal("SanctionedLoad") ?? null;
                    view.TariffCategory = meter.Rows[0].ReadString("TariffCategory") ?? string.Empty;
                    view.IsPrePaid = meter.Rows[0].ReadBool("IsPrePaid");
                    view.RechargeAmount = meter.Rows[0].ReadNullableInteger("RechargeAmount") ?? null;
                    view.OldMeterNumber = meter.Rows[0].ReadString("OldMeterNumber") ?? string.Empty;
                    view.LastReadingDate = meter.Rows[0].ReadNullableDateTime("LastReadingDate") ?? null;
                    view.ReasonForChange = meter.Rows[0].ReadString("ReasonForchange") ?? string.Empty;
                    view.OldMeterRemark = meter.Rows[0].ReadString("OldMeterRemark") ?? string.Empty;
                    view.Latitude = meter.Rows[0].ReadNullableDecimal("Latitude") ?? null;
                    view.Longitude = meter.Rows[0].ReadNullableDecimal("Longitude") ?? null;
                    view.NetworkDeviceCode = meter.Rows[0].ReadString("NetworkDeviceCode") ?? string.Empty;
                    view.OfficeHierarchy = meter.Rows[0].ReadString("OfficeHierarchy") ?? string.Empty;
                    if (meterInstallation.Rows.Count > 0)
                    {
                        view.BU = meterInstallation.Rows[0].ReadString("bu") ?? null;
                        view.MeterInstallationType = meterInstallation.Rows[0].ReadString("MeterInstallationType") ?? string.Empty;
                        view.GeographicalAreaType = meterInstallation.Rows[0].ReadString("GeographicalAreaType") ?? string.Empty;
                        view.Add_Replace_Flag = meterInstallation.Rows[0].ReadString("Add_Replace_Flag") ?? string.Empty;
                        view.CTPT_Flag = meterInstallation.Rows[0].ReadString("CTPT_Flag") ?? string.Empty;
                        view.Meter_Type_Id = meterInstallation.Rows[0].ReadString("Meter_Type_Id") ?? string.Empty;
                        view.Scheme_Code = meterInstallation.Rows[0].ReadString("Scheme_Code") ?? string.Empty;
                        view.Scheme_Name = meterInstallation.Rows[0].ReadString("Scheme_Name") ?? string.Empty;
                        view.Meter_AMP = meterInstallation.Rows[0].ReadString("Meter_AMP") ?? string.Empty;
                        view.Meter_CT_Ratio = meterInstallation.Rows[0].ReadString("Meter_CT_Ratio") ?? string.Empty;
                        view.Meter_PT_Ratio = meterInstallation.Rows[0].ReadString("Meter_PT_Ratio") ?? string.Empty;
                        view.Connected_CT_Ratio = meterInstallation.Rows[0].ReadString("Connected_CT_Ratio") ?? string.Empty;
                        view.Connected_PT_Ratio = meterInstallation.Rows[0].ReadString("Connected_PT_Ratio") ?? string.Empty;
                      
                    }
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
                            view.OldMeterSealsDetail = dataSet.Tables[5];
                            view.OldMeterReadings = dataSet.Tables[6];
                            view.OldMeterImagesAndVideo = dataSet.Tables[7];
 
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
        /// <summary>
        /// Get Meter Role against Meter Catergory
        /// </summary>
        /// <param name="meterRole"></param>
        /// <returns></returns>
        private static MeterRole? GetMeterRole(string meterRole)
        {
            switch (meterRole?.ToUpper())
            {
                case "MAIN METER": return MeterRole.ConsumerMeter;
                case "CHECK METER": return MeterRole.CheckMeter;
                case "FEEDER METER": return MeterRole.FeederMeter;
                case "DT METER": return MeterRole.DTMeter;
                default: return MeterRole.ConsumerMeter;
            }
        }
    }
}
