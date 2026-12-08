using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data;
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
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    // [Authorize]
    public class MeterReplacementController : BaseAssetMgmtController
    {
        private readonly IMeterReplacementService service;
        private readonly ILogger<MeterReplacementController> logger;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;
        public MeterReplacementController(IMeterReplacementService installationService, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<MeterReplacementController> logger)
       : base(installationService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = installationService;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
        }

        [HttpGet]
        [Route("api/AssetMgmt/MeterReplacement")]
        [Route("api/AssetMgmt/MeterReplacement/{meterNumber}")]
        public IActionResult List([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] string consumerNumber, [FromQuery] DateTime? replacementDate, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataSet ds = service.GetDetails(meterNumber, consumerNumber, replacementDate);
                View view = BuildDetailView(ds);

                if (view != null)
                {
                    response = base.PackageAsOkResponse(meterNumber, view);
                }

                else
                {
                    response = base.PackageAsBadResponse(meterNumber, OperationStatus.ValidationFailure, new string[] { $"No Record Found - {meterNumber} - {consumerNumber} - {replacementDate}" });
                }
            }
            else
            {
                RangeRequest request = this.BuildRangeRequest(filter);
                response = base.GetListDownload(request, download, format);
            }

            return response;
        }

        [HttpPost]
        [Route("api/AssetMgmt/MeterReplacement/New")]
        public IActionResult Add([FromBody] PostRequest<MeterInstallation> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.AddResource(request.Entity);
        }

        [HttpGet]
        [Route("api/AssetMgmt/MeterReplacement/Search")]
        public IActionResult Search([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);
            DataTable dataTable = service.Search(request);
            return base.PackageAsOkResponse(request, dataTable);
        }

        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                DataColumn meterNumber = dataTable.Columns["OldMeterNumber"];
                meterNumber.SetIsLink(true);
                meterNumber.SetRoute("viewMeterReplacement");

                dataTable.Columns["ReplacementRemark"].SetNeedHover(true);
                dataTable.Columns["ReplacementDate"].SetFormat("Date");
                dataTable.Columns["LastReadingDate"].SetFormat("Date");
                dataTable.Columns["InstallationDate"].SetFormat("Date");
            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options);
        }

        protected MeterInstallationDetailView BuildDetailView(DataSet dataSet)
        {
            MeterInstallationDetailView view = null;

            if (dataSet.Tables.Count > 0)
            {
                view = new MeterInstallationDetailView();

                DataTable meter = dataSet.Tables[0];

                if (meter.Rows.Count > 0)
                {
                    view.ConsumerNumber = meter.Rows[0].ReadString("ConsumerNumber");
                    view.MeterNumber = meter.Rows[0].ReadString("MeterNumber");
                    view.InstallationType = meter.Rows[0].ReadString("InstallationType");
                    //view.NatureOfPremises = meter.Rows[0].ReadString("NatureOfPremises");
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
                    view.Phase = meter.Rows[0].ReadString("Phase");
                    view.CTWC = meter.Rows[0].ReadString("CTWC");
                    view.Latitude = meter.Rows[0].ReadNullableDecimal("Latitude");
                    view.Longitude = meter.Rows[0].ReadNullableDecimal("Longitude");
                    view.NetworkDeviceCode = meter.Rows[0].ReadString("NetworkDeviceCode");
                    view.OfficeHierarchy = meter.Rows[0].ReadString("OfficeHierarchy");
                    view.NatureOfPremises = meter.Rows[0].ReadString("NatureOfPremises");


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
                                    //fileLocation = fileLocation.Replace("E:", "E:");
                                    logger.LogInformation($"Meter- {view.MeterNumber}, FileLocation - {fileLocation}");
                                    if (System.IO.File.Exists(fileLocation))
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

        protected override DownloadView BuildDownloadView(RangeRequest rangeRequest, DataTable dataTable)
        {
            DownloadView downloadView = null;

            if (dataTable.Columns.Count > 1)
            {
                dataTable.Columns.Add("ScrollNo", typeof(int));
                int indexer = 1;

                dataTable.Columns.Add("Replacement Date", typeof(string));
                dataTable.Columns["Replacement Date"].SetOrdinal(dataTable.Columns["ReplacementDate"].Ordinal);

                dataTable.Columns.Add("Installation Date", typeof(string));
                dataTable.Columns["Installation Date"].SetOrdinal(dataTable.Columns["InstallationDate"].Ordinal);

                dataTable.Columns.Add("Last Reading Date", typeof(string));
                dataTable.Columns["Last Reading Date"].SetOrdinal(dataTable.Columns["LastReadingDate"].Ordinal);

                string shortDatePattern = user?.Configuration?.OrgConfig?.CultureInfo?.DateTimeFormats?.ShortDatePattern ?? "dd/MM/yyyy";

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ScrollNo"] = indexer++;
                    dr["Replacement Date"] = dr.ReadNullableDateTime("ReplacementDate")?.ToString(shortDatePattern, CultureInfo.InvariantCulture);
                    dr["Installation Date"] = dr.ReadNullableDateTime("InstallationDate")?.ToString(shortDatePattern, CultureInfo.InvariantCulture);
                    dr["Last Reading Date"] = dr.ReadNullableDateTime("LastReadingDate")?.ToString(shortDatePattern, CultureInfo.InvariantCulture);
                }

                downloadView = new DownloadView { Title = !string.IsNullOrEmpty(dataTable.TableName) ? dataTable.TableName : $"MeterReplacement" };
                dataTable.Columns["ScrollNo"].SetOrdinal(0);
                dataTable.Columns["ScrollNo"].ColumnName = "S.No.";
                dataTable.Columns["ConsumerNumber"].ColumnName = "Consumer Number";
                dataTable.Columns["OldMeterNumber"].ColumnName = "Old Meter Number";
                dataTable.Columns["LastRdngKWh"]!.ColumnName = "Last Reading KWh";
                dataTable.Columns["LastRdngKVAh"]!.ColumnName = "Last Reading KVAh";
                dataTable.Columns["NewMeterNumber"].ColumnName = "New Meter Number";
                dataTable.Columns["ReplacementRemark"].ColumnName = "Replacement Remark";

                dataTable.Columns.Remove("ReplacementDate");
                dataTable.Columns.Remove("InstallationDate");
                dataTable.Columns.Remove("LastReadingDate");

                downloadView.Data = dataTable;
            }

            return downloadView;
        }

        private RangeRequest BuildRangeRequest(string base64JsonString)
        {
            const string filterKeyDateFrom = "replacementDateFrom";
            const string filterKeyDateTo = "replacementDateTo";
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
                    { filterKeyDateFrom, System.DateTime.Now.Date.AddDays(-60)},
                    { filterKeyDateTo, System.DateTime.Now.Date.AddDays(1).AddMinutes(-1)},
                };

                rangeRequest = base.BuildRangeRequest(null, start, end, totalRecords, search, filters);
            }
            else
            {
                rangeRequest = base.BuildRangeRequest(base64JsonString);
                filters = rangeRequest.Filters;

                if (filters is not null)
                {
                    if (filters.ContainsKey(filterKeyDateFrom))
                    {
                        filters[filterKeyDateFrom] = GetDateTimeFromJsonFixFormat(filters[filterKeyDateFrom].ToString());
                    }

                    if (filters.ContainsKey(filterKeyDateTo))
                    {
                        var filterCreatedDate = Convert.ToDateTime(filters[filterKeyDateTo]).ToString("yyyy-MM-ddT00:00:00zzz");
                        filterCreatedDate = Convert.ToDateTime(filterCreatedDate).AddDays(1).AddSeconds(-1).ToString("yyyy-MM-ddTHH:mm:sszzz");
                        filters[filterKeyDateTo] = GetDateTimeFromJsonFixFormat(filterCreatedDate.ToString());
                    }
                }
            }

            return rangeRequest;
        }

        private RangeRequest BuildRangeSearchRequest(string base64JsonString)
        {
            const string filterKeyCreatedDateFrom = "replacementDateFrom";
            const string filterKeyCreatedDateTo = "replacementDateTo";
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



        [HttpGet]
        [Route("api/AssetMgmt/MeterReplacementHistory/GetHistory")]
        public IActionResult GetMeterReplacementHistory([FromQuery] string consumerNumber, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] string feeder, [FromQuery] string dtr, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            try
            {
                logger.LogInformation("MeterReplacementHistory Request | Consumer: {Consumer} | FromDate: {From} | ToDate: {To} | Feeder: {Feeder} | DTR: {DTR}",
                                       consumerNumber,
                                       fromDate?.ToString("yyyy-MM-dd HH:mm:ss") ?? "NULL",
                                       toDate?.ToString("yyyy-MM-dd HH:mm:ss") ?? "NULL",
                                       feeder ?? "NULL",
                                       dtr ?? "NULL");

                if (string.IsNullOrEmpty(consumerNumber))
                    return base.PackageAsBadResponse("ConsumerNumber required", OperationStatus.ValidationFailure);

                DataTable dt = service.GetMeterReplacementHistory(consumerNumber, fromDate, toDate, feeder, dtr);

                logger.LogInformation("MeterReplacementHistory Response | Consumer: {Consumer} | Rows Returned: {Rows}",
                                       consumerNumber,
                                       dt?.Rows.Count ?? 0);

                if (dt == null || dt.Rows.Count == 0)
                    return base.PackageAsBadResponse($"No history found for consumer {consumerNumber}", OperationStatus.Failure);

                //if (download)
                //    return base.DownloadTable(dt, "MeterReplacementHistory", format);

                return base.PackageAsOkResponse(consumerNumber, dt);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in MeterReplacementHistory | Consumer: {Consumer} | Error: {Message}", consumerNumber, ex.Message);
            }

            return base.PackageAsBadResponse("Internal server error", OperationStatus.Failure);

        }
    }
}
