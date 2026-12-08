using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.DataStructures;
using Microsoft.AspNetCore.Mvc;
using Providers.Repository.Data.DTOs.Request;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Collections.Generic;
using System.Text.Json;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web.Views;
using Genus.IoT.Essentials.Extensions;
using BusinessIntelligence.MyProvider.Data;
using System;
using System.Text.RegularExpressions;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using BusinessIntelligence.WorkFlowMapping;
using Microsoft.Extensions.Options;
using BusinessIntelligence.Configuration;
using Microsoft.AspNetCore.Authorization;
using System.Globalization;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
  // [Authorize]
    public class MoveOutController : BaseAssetMgmtController
    {
        private readonly IMoveOutService service;
        private readonly ILogger<MoveOutController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;
        public MoveOutController(IMoveOutService moveOutservice, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<MoveOutController> logger)
        : base(moveOutservice, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = moveOutservice;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
        }

        [HttpGet]
        [Route("api/AssetMgmt/MoveOut")]
        [Route("api/AssetMgmt/MoveOut/{meterNumber}")]
        public IActionResult List([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] string consumerNumber, [FromQuery] DateTime? moveOutDate, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataSet ds = service.GetMoveOutMeterDetails(meterNumber, consumerNumber, moveOutDate);
                View view = BuildDetailView(ds);
                if (view != null)
                {
                    response = base.PackageAsOkResponse(meterNumber, view);
                }
                else
                {
                    OperationStatus status = OperationStatus.ValidationFailure;
                    response = base.PackageAsBadResponse(meterNumber, status, new string[] { $"No Record Found - {meterNumber}" });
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
        [Route("api/AssetMgmt/MoveOut/Search")]
        public IActionResult SearchMoveOutMeter([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);
            DataTable dataTable = service.SearchMoveOutMeter(request);

            return base.PackageAsOkResponse(request, dataTable);
        }

        [HttpPost]
        [Route("api/AssetMgmt/MoveOut/New")]
        public IActionResult Add([FromBody] PostRequest<MeterMoveOut> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.AddResource(request.Entity);
        }

        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                DataColumn meterNumber = dataTable.Columns["MeterNumber"];
                meterNumber.SetIsLink(true);
                meterNumber.SetRoute("viewMeterMoveOut");

                dataTable.Columns["MoveOutRmk"].SetNeedHover(true);
                dataTable.Columns["MoveOutDate"].SetFormat("Date");

                dataTable.Columns.Add("PaymentMode", typeof(string));
                if (dataTable.Columns.Contains("ReasonForMoveOut"))
                {
                    dataTable.Columns["ReasonForMoveOut"].ReadOnly = false;
                }
                var rfm = masterDataConfiguration.GetmasterData("ReasonForMoveOut");
                dataTable.Columns["ReasonForMoveOut"].ReadOnly = false; 
                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ReasonForMoveOut"] = rfm.FirstOrDefault(x => x.Key == dr.ReadString("ReasonForMoveOut")).Value;

                    string paymentMode = dr.ReadBool("IsPrePaid") ? "PrePaid" : "PostPaid";
                    dr["PaymentMode"] = paymentMode;
                }

                dataTable.Columns["PaymentMode"].SetOrdinal(dataTable.Columns["IsPrePaid"].Ordinal);
                dataTable.Columns.Remove("IsPrePaid");

            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options);
        }

        protected override DownloadView BuildDownloadView(RangeRequest rangeRequest, DataTable dataTable)
        {
            DownloadView downloadView = null;

            if (dataTable.Columns.Count > 1)
            {
                dataTable.Columns.Add("ScrollNo", typeof(int));
                var rfm = masterDataConfiguration.GetmasterData("ReasonForMoveOut");
                int indexer = 1;

                dataTable.Columns.Add("Moveout Date", typeof(string));
                dataTable.Columns["Moveout Date"].SetOrdinal(dataTable.Columns["MoveOutDate"].Ordinal);

                string shortDatePattern = user?.Configuration?.OrgConfig?.CultureInfo?.DateTimeFormats?.ShortDatePattern ?? "dd/MM/yyyy";

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ScrollNo"] = indexer++;
                    dr["ReasonForMoveOut"] = rfm.FirstOrDefault(x => x.Key == dr.ReadString("ReasonForMoveOut")).Value;
                    dr["Moveout Date"] = dr.ReadNullableDateTime("MoveOutDate")?.ToString(shortDatePattern, CultureInfo.InvariantCulture);
                }

                downloadView = new DownloadView { Title = !string.IsNullOrEmpty(dataTable.TableName) ? dataTable.TableName : $"MeterMoveOut" };
                dataTable.Columns["ScrollNo"].SetOrdinal(0);
                dataTable.Columns["ScrollNo"].ColumnName = "S.No.";
                dataTable.Columns["ConsumerNumber"].ColumnName = "Consumer Number";
                dataTable.Columns["MeterNumber"].ColumnName = "Meter Number";
                dataTable.Columns["PaymentMode"].ColumnName = "Payment Mode";
                dataTable.Columns["LastRdngKWh"].ColumnName = "Last Reading KWh";
                dataTable.Columns["LastRdngKVAh"].ColumnName = "Last Reading KVAh";
                dataTable.Columns["SanctionedLoad"].ColumnName = "Sanctioned Load";
                dataTable.Columns["ReasonForMoveOut"]!.ColumnName = "Reason For MoveOut";
                dataTable.Columns["MoveOutRmk"].ColumnName = "Moveout Remark";

                dataTable.Columns.Remove("MoveOutDate");

                downloadView.Data = dataTable;
            }

            return downloadView;
        }

        protected MeterMoveOutView BuildDetailView(DataSet dataSet)
        {
            MeterMoveOutView view = null;

            if (dataSet.Tables.Count > 0)
            {
                var meter = dataSet.Tables[0];

                if (meter.Rows.Count > 0)
                {
                    view = new MeterMoveOutView();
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
                    view.MoveOutLastReadingDate = meter.Rows[0].ReadNullableDateTime("MoveOutLastReadingDate");
                    view.ReasonToMoveOut = meter.Rows[0].ReadString("ReasonToMoveOut");
                    view.MoveOutRmk = meter.Rows[0].ReadString("MoveOutRmk");
                    view.MoveOutDate = meter.Rows[0].ReadNullableDateTime("MoveOutDate");
                    view.MoveOutBy = meter.Rows[0].ReadString("MoveOutBy");
                    view.Latitude = meter.Rows[0].ReadNullableDecimal("Latitude");
                    view.Longitude = meter.Rows[0].ReadNullableDecimal("Longitude");
                    view.NetworkDeviceCode = meter.Rows[0].ReadString("NetworkDeviceCode");
                    view.OfficeHierarchy = meter.Rows[0].ReadString("OfficeHierarchy");
                }

                if (dataSet.Tables.Count == 7)
                {
                    view.InitialMeterSeals = dataSet.Tables[1];
                    view.InitialMeterReadings = dataSet.Tables[2];
                    view.InitialMeterImagesAndVideo = dataSet.Tables[3];
                    view.MoveOutMeterSealsDetail = dataSet.Tables[4];
                    view.MoveOutMeterLastReadings = dataSet.Tables[5];
                    view.MoveOutMeterImagesAndVideo = dataSet.Tables[6];

                    if (view.InitialMeterImagesAndVideo != null && view.InitialMeterImagesAndVideo.Rows.Count > 0)
                    {
                        view.InitialMeterImagesAndVideo.Columns.Add("InitialMeterThumbnailImages", typeof(byte[]));

                        if (sysConfiguration.IsThumbnailGenerate)
                        {
                            Parallel.ForEach(view.InitialMeterImagesAndVideo.Rows.Cast<DataRow>().ToList(), new ParallelOptions { MaxDegreeOfParallelism = 8 }, dr =>
                            {
                                string fileLocation = Path.Combine(dr.ReadString("FilePath"), dr.ReadString("FileName"));
                                logger.LogInformation($"InitialMeterImagesAndVideo Meter- {view.MeterNumber}, FileLocation - {fileLocation}");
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

                    if (view.MoveOutMeterImagesAndVideo != null && view.MoveOutMeterImagesAndVideo.Rows.Count > 0)
                    {
                        view.MoveOutMeterImagesAndVideo.Columns.Add("MoveOutMeterThumbnailImages", typeof(byte[]));

                        if (sysConfiguration.IsThumbnailGenerate)
                        {
                            Parallel.ForEach(view.MoveOutMeterImagesAndVideo.Rows.Cast<DataRow>().ToList(), new ParallelOptions { MaxDegreeOfParallelism = 8 }, dr =>
                            {
                                string fileLocation = Path.Combine(dr.ReadString("FilePath"), dr.ReadString("FileName"));
                                logger.LogInformation($"MoveOutMeterThumbnailImages Meter- {view.MeterNumber}, FileLocation - {fileLocation}");
                                if (System.IO.File.Exists(fileLocation))
                                {
                                    if (dr.ReadString("FileType") != "Video")
                                    {
                                        dr["MoveOutMeterThumbnailImages"] = base.GenerateThumbnail($"{fileLocation}").Result;
                                    }
                                }
                            });
                        }

                        view.MoveOutMeterImagesAndVideo.Columns.Remove("FilePath");
                    }
                }
            }

            return view;
        }

        private RangeRequest BuildRangeRequest(string base64JsonString)
        {
            const string filterKeyCreatedDateFrom = "moveOutDateFrom";
            const string filterKeyCreatedDateTo = "moveOutDateTo";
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
                    { filterKeyCreatedDateFrom, System.DateTime.Now.Date.AddDays(-60)},
                    { filterKeyCreatedDateTo, System.DateTime.Now.Date.AddDays(1).AddMinutes(-1)},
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
            const string filterKeyCreatedDateFrom = "moveOutDateTo";
            const string filterKeyCreatedDateTo = "moveOutDateTo";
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
    }
}
