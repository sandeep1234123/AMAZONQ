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
using Providers.Repository.Data.DTOs.DB;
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
    //[Authorize]
    public class ModemReplacementController : BaseAssetMgmtController
    {
        private readonly IModemReplacementService service;
        private readonly ILogger<ModemReplacementController> logger;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;
        public ModemReplacementController(IModemReplacementService installationService, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<ModemReplacementController> logger)
       : base(installationService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = installationService;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
        }

        //[HttpGet]
        //[Route("api/AssetMgmt/ModemReplacement")]
        //[Route("api/AssetMgmt/ModemReplacement/{modemNumber}")]
        //public IActionResult List([FromQuery] string filter, [FromRoute] string modemNumber, [FromQuery] string consumerNumber, [FromQuery] DateTime? replacementDate, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        //{
        //    IActionResult response = null;
        //    if (!string.IsNullOrEmpty(modemNumber))
        //    {
        //        DataSet ds = service.GetDetails(modemNumber, consumerNumber, replacementDate);
        //        View view = BuildDetailView(ds);

        //        if (view != null)
        //        {
        //            response = base.PackageAsOkResponse(modemNumber, view);
        //        }
        //        else
        //        {
        //            response = base.PackageAsBadResponse(modemNumber, OperationStatus.ValidationFailure, new string[] { $"No Record Found - {modemNumber} - {consumerNumber} - {replacementDate}" });
        //        }
        //    }
        //    else
        //    {
        //        RangeRequest request = this.BuildRangeRequest(filter);
        //        response = base.GetListDownload(request, download, format);
        //    }

        //    return response;
        //}

        [HttpPost]
        [Route("api/AssetMgmt/ModemReplacement/New")]
        public IActionResult Add([FromBody] PostRequest<ModemReplacement> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.AddResource(request.Entity);
        }

        //[HttpGet]
        //[Route("api/AssetMgmt/ModemReplacement/Search")]
        //public IActionResult Search([FromQuery] string filter)
        //{
        //    RangeRequest request = this.BuildRangeSearchRequest(filter);
        //    DataTable dataTable = service.Search(request);
        //    return base.PackageAsOkResponse(request, dataTable);
        //}

        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                DataColumn meterNumber = dataTable.Columns["OldMeterNumber"];
                meterNumber.SetIsLink(true);
                meterNumber.SetRoute("viewModemReplacement");

                dataTable.Columns["ReplacementRemark"].SetNeedHover(true);
                dataTable.Columns["ReplacementDate"].SetFormat("Date");
                dataTable.Columns["LastReadingDate"].SetFormat("Date");
                dataTable.Columns["InstallationDate"].SetFormat("Date");
            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options);
        }

        protected ModemInstallationDetailView BuildDetailView(DataSet dataSet)
        {
            ModemInstallationDetailView view = null;

            if (dataSet.Tables.Count > 0)
            {
                view = new ModemInstallationDetailView();

                DataTable modem = dataSet.Tables[0];

                if (modem.Rows.Count > 0)
                {
                    view.ConsumerNumber = modem.Rows[0].ReadString("ConsumerNumber");
                    view.ModemNumber = modem.Rows[0].ReadString("ModemNumber");
                    view.InstallationType = modem.Rows[0].ReadString("InstallationType");
                    view.InstallationDate = modem.Rows[0].ReadNullableDateTime("InstallationDate");
                    view.InstalledBy = modem.Rows[0].ReadString("InstalledBy");
                    view.InstallationAddress = modem.Rows[0].ReadString("InstallationAddress");
                    view.InstallationRemark = modem.Rows[0].ReadString("InstallationRemark");
                    view.OldMeterNumber = modem.Rows[0].ReadString("OldMeterNumber");
                    view.LastReadingDate = modem.Rows[0].ReadNullableDateTime("LastReadingDate");
                    view.ReasonForChange = modem.Rows[0].ReadString("ReasonForchange");
                    view.OldMeterRemark = modem.Rows[0].ReadString("OldMeterRemark");
                    view.Latitude = modem.Rows[0].ReadNullableDecimal("Latitude");
                    view.Longitude = modem.Rows[0].ReadNullableDecimal("Longitude");
                    view.NetworkDeviceCode = modem.Rows[0].ReadString("NetworkDeviceCode");
                    view.OfficeHierarchy = modem.Rows[0].ReadString("OfficeHierarchy");
                    view.ModemSerialNumber = modem.Rows[0].ReadString("ModemSerialNumber");
                    view.ModemMake = modem.Rows[0].ReadString("ModemMake");
                    view.ModemCondition = modem.Rows[0].ReadString("ModemCondition");
                    view.ModemCableType = modem.Rows[0].ReadString("ModemCableType");


                    view.OldMeterSealsDetail = dataSet.Tables[1];
                    view.OldMeterReadings = dataSet.Tables[2];
                    view.OldMeterImagesAndVideo = dataSet.Tables[3];

                    if (view.OldMeterImagesAndVideo != null && view.OldMeterImagesAndVideo.Rows.Count > 0)
                    {
                        view.OldMeterImagesAndVideo.Columns.Add("InitialModemThumbnailImages", typeof(byte[]));

                        if (sysConfiguration.IsThumbnailGenerate)
                        {
                            Parallel.ForEach(view.OldMeterImagesAndVideo.Rows.Cast<DataRow>().ToList(), new ParallelOptions { MaxDegreeOfParallelism = 8 }, dr =>
                            {
                                string fileLocation = Path.Combine(dr.ReadString("FilePath"), dr.ReadString("FileName"));
                                if (System.IO.File.Exists(fileLocation))
                                {
                                    if (dr.ReadString("FileType") != "Video")
                                    {
                                        dr["InitialModemThumbnailImages"] = base.GenerateThumbnail($"{fileLocation}").Result;
                                    }
                                }
                            });
                        }

                        view.OldMeterImagesAndVideo.Columns.Remove("FilePath");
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
                                    logger.LogInformation($"Meter- {view.ModemNumber}, FileLocation - {fileLocation}");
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
    }
}
