using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using BusinessIntelligence.WorkFlowMapping;
using Providers;
using Microsoft.Extensions.Options;
using BusinessIntelligence.Configuration;
using System.Globalization;
using WS_NotificationService.Interfaces;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;
using Providers.Utility;

namespace API.Controllers
{
    //[Authorize]
    public class ModemInstallationController : BaseAssetMgmtController
    {
        private readonly IModemInstallationService service;
        private readonly ILogger<ModemInstallationController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;

        public ModemInstallationController(IModemInstallationService installationService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<ModemInstallationController> logger)
       : base(installationService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = installationService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
        }

        //[Authorize("M-View")]
        [HttpGet]
        [Route("api/AssetMgmt/ModemInstallation")]
        [Route("api/AssetMgmt/ModemInstallation/{modemNumber}")]
        public IActionResult List([FromQuery] string filter, [FromRoute] string modemNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(modemNumber))
            {
                DataSet ds = service.GetDetails(modemNumber);
                View view = BuildDetailView(ds);

                if (view != null)
                {
                    response = base.PackageAsOkResponse(modemNumber, view);
                }
                else
                {
                    response = base.PackageAsBadResponse(modemNumber, OperationStatus.ValidationFailure, new string[] { $"No Record Found - {modemNumber}" });
                }
            }
            else
            {
                RangeRequest request = this.BuildRangeRequest(filter);
                response = base.GetListDownload(request, download, format);
            }


            return response;
        }

        //[HttpGet]
        //[Route("api/AssetMgmt/ModemInstallation/InstalledModemDetail/{modemNumber}")]
        //public IActionResult GetInstallatedModemDetails([FromRoute] string modemNumber)
        //{
        //    IActionResult response = null;
        //    if (!string.IsNullOrEmpty(modemNumber))
        //    {
        //        DataSet ds = service.GetInstallatedModemDetails(modemNumber);
        //        View view = BuildInstallationDetailView(ds);

        //        if (view != null)
        //        {
        //            response = base.PackageAsOkResponse(modemNumber, view);
        //        }
        //        else
        //        {
        //            response = base.PackageAsBadResponse(modemNumber, OperationStatus.ValidationFailure, new string[] { $"No Record Found - {modemNumber}" });
        //        }
        //    }

        //    return response;
        //}

        [HttpPost]
        [Route("api/AssetMgmt/ModemInstallation/New")]
        public IActionResult Add([FromBody] PostRequest<ModemInstallation> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.AddResource(request.Entity);
        }

        [HttpPost]
        [Route("api/AssetMgmt/ModemInstallation/Update")]
        public IActionResult Update([FromBody] PostRequest<ModemInstallation> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.UpdateResource(request.Entity);
        }

        [HttpGet]
        [Route("api/AssetMgmt/ModemInstallation/Search")]
        public IActionResult Search([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);
            DataTable dataTable = service.Search(request);
            return base.PackageAsOkResponse(request, dataTable);
        }

        //[HttpGet]
        //[Route("api/AssetMgmt/ModemInstallation/Consumer/{consumerNumber}")]
        //public IActionResult Select([FromRoute] string consumerNumber)
        //{
        //    if (string.IsNullOrEmpty(consumerNumber))
        //    {
        //        throw new System.ArgumentNullException($"Value cannot be null. Parameter name: consumerNumber");
        //    }

        //    DataTable dataTable = service.SelectConsumer(consumerNumber);
        //    return base.PackageAsOkResponse("", dataTable);
        //}

        //[HttpGet]
        //[Route("api/AssetMgmt/ModemInstallation/InstalledModemByConsumerNumber/{consumerNumber}")]
        //public IActionResult InstalledModemsByConsumerNumber([FromRoute] string consumerNumber)
        //{
        //    if (string.IsNullOrEmpty(consumerNumber))
        //    {
        //        throw new System.ArgumentNullException($"Value cannot be null. Parameter name: consumerNumber");
        //    }

        //    DataTable dataTable = service.GetInstallatedModemsByConsumerNumber(consumerNumber);
        //    return base.PackageAsOkResponse("", dataTable);
        //}

        //[HttpPost]
        //[Route("api/AssetMgmt/ModemInstallation/GetInstalledModemByModemNumbers")]
        //public IActionResult GetInstalledModemsByModemNumbers([FromBody] List<string> modemNumbers)
        //{
        //    if (modemNumbers.Count <= 0)
        //    {
        //        throw new System.ArgumentNullException($"Value cannot be null. Parameter name: modemNumbers");
        //    }

        //    DataTable dataTable = service.GetInstallatedModems(modemNumbers);
        //    return base.PackageAsOkResponse("", dataTable);
        //}

        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                DataColumn modemNumber = dataTable.Columns["modemNumber"];
                modemNumber.SetIsLink(true);
                modemNumber.SetRoute("viewModemInstallation");

                dataTable.Columns["InstallationRemark"].SetNeedHover(true);
                dataTable.Columns["InstallationDate"].SetFormat("Date");

                var reasonForChange = masterDataConfiguration.GetmasterData("ReasonForChange");
                var modemCondition = masterDataConfiguration.GetmasterData("ModemCondition");

                //dataTable.Columns.Add("ModemCondition", typeof(string));
                dataTable.Columns["ReasonForChange"].ReadOnly = false;
                dataTable.Columns["ModemCondition"].ReadOnly = false;
                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ReasonForChange"] = reasonForChange?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("ReasonForchange")).Value;
                    dr["ModemCondition"] = modemCondition?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("ModemCondition")).Value;
                }

                dataTable.Columns["ModemCondition"].ToString();


                actions = actions ?? new List<Actions>();
                actions.Add(new Actions { Label = "Update", ActionName = "Edit" });
                actions.Add(new Actions { Label = "Modem MoveOut", ActionName = "MoveOut" });
                actions.Add(new Actions { Label = "Modem Replacement", ActionName = "Replacement" });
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

                downloadView = new DownloadView { Title = !string.IsNullOrEmpty(dataTable.TableName) ? dataTable.TableName : $"ModemInstallation" };

                dataTable.Columns["ScrollNo"].SetOrdinal(0);
                dataTable.Columns["ScrollNo"].ColumnName = "S.No.";
                dataTable.Columns["ConsumerNumber"].ColumnName = "Consumer Number";
                dataTable.Columns["modemNumber"].ColumnName = "Modem Number";
                dataTable.Columns["Type"].ColumnName = "Type";
                //dataTable.Columns["ModemSerialNo"]!.ColumnName = "Modem Serial No";
                dataTable.Columns["ModemMake"]!.ColumnName = "Modem Make";
                dataTable.Columns["ModemCondition"].ColumnName = "Modem Condition";
                dataTable.Columns["ModemCableType"].ColumnName = "Modem Cable Type";
                dataTable.Columns["OldMeterNumber"].ColumnName = "Old Meter Number";
                dataTable.Columns["ReasonForchange"].ColumnName = "Reason For change";
                dataTable.Columns["InstallationRemark"].ColumnName = "Installation Remark";

                dataTable.Columns.Remove("InstallationDate");

                downloadView.Data = dataTable;
            }

            return downloadView;
        }

        protected ModemInstallationDetailView BuildDetailView(DataSet dataSet)
        {
            ModemInstallationDetailView view = null;

            if (dataSet.Tables.Count > 0)
            {
                view = new ModemInstallationDetailView();
                var modem = dataSet.Tables[0];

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
                    //view.LastReadingDate = modem.Rows[0].ReadNullableDateTime("LastReadingDate");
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

        protected ModemInstallationView BuildInstallationDetailView(DataSet dataSet)
        {
            ModemInstallationView view = null;

            if (dataSet.Tables.Count > 0)
            {
                view = new ModemInstallationView();
                var modem = dataSet.Tables[0];

                if (modem.Rows.Count > 0)
                {
                    view.ConsumerNumber = modem.Rows[0].ReadString("ConsumerNumber");

                    view.InstallationType = modem.Rows[0].ReadString("InstallationType");

                    view.InstallationDate = modem.Rows[0].ReadNullableDateTime("InstallationDate");
                    view.InstalledBy = modem.Rows[0].ReadString("InstalledBy");
                    view.InstallationAddress = modem.Rows[0].ReadString("InstallationAddress");
                    view.InstallationRemark = modem.Rows[0].ReadString("InstallationRemark");
                    view.Latitude = modem.Rows[0].ReadNullableDecimal("Latitude");
                    view.Longitude = modem.Rows[0].ReadNullableDecimal("Longitude");
                    view.NetworkDeviceCode = modem.Rows[0].ReadString("NetworkDeviceCode");
                    view.OfficeHierarchy = modem.Rows[0].ReadString("OfficeHierarchy");

                }

                if (dataSet.Tables.Count == 4)
                {
                    view.ModemSeals = dataSet.Tables[1];
                    //view.InitialMeterReadings = dataSet.Tables[2];
                    view.ModemImagesAndVideo = dataSet.Tables[3];

                    if (view.ModemImagesAndVideo != null && view.ModemImagesAndVideo.Rows.Count > 0)
                    {
                        view.ModemImagesAndVideo.Columns.Add("InitialMeterThumbnailImages", typeof(byte[]));

                        Parallel.ForEach(view.ModemImagesAndVideo.Rows.Cast<DataRow>().ToList(), new ParallelOptions { MaxDegreeOfParallelism = 8 }, dr =>
                        {
                            string fileLocation = Path.Combine(dr.ReadString("FilePath"), dr.ReadString("FileName"));
                            //fileLocation = fileLocation.Replace("E:", "E:");
                            logger.LogInformation($"Meter- {view.ModemNumber}, FileLocation - {fileLocation}");
                            if (System.IO.File.Exists(fileLocation))
                            {
                                if (dr.ReadString("FileType") != "Video")
                                {
                                    dr["InitialMeterThumbnailImages"] = base.GenerateThumbnail($"{fileLocation}").Result;
                                }
                            }
                        });

                        view.ModemImagesAndVideo.Columns.Remove("FilePath");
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
    }
}
