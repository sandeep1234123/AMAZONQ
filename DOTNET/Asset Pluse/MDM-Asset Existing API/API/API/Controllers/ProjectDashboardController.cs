using BusinessIntelligence.MyProvider.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace API.Controllers
{
    //  [Authorize]
    public partial class ProjectController : BaseAssetMgmtController
    {
        [HttpGet]
        [Route("api/AssetMgmt/Projects/Dashboard/{projectName}")]
        public IActionResult Dashboard([FromRoute] string projectName)
        {
            if (string.IsNullOrEmpty(projectName))
            {
                throw new System.ArgumentNullException($"Project name is required");
            }

            DataSet dataset = service.GetDashboard(projectName);
            View view = BuildDashboardView(projectName, dataset);
            return base.PackageAsOkResponse(null, view);
        }

        [HttpGet]
        [Route("api/AssetMgmt/Projects/Dashboard/ModemtatusWiseLongevityDetails/{projectName}/{meterStatus}")]
        public IActionResult MeterStatusWiseLongevityDetails([FromRoute] string projectName, [FromRoute] string meterStatus)
        {
            if (string.IsNullOrEmpty(projectName) || string.IsNullOrEmpty(meterStatus))
            {
                string req = projectName is null ? "ProjectName" : "MeterStatus";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            Dictionary<string, string> longevity = masterDataConfiguration.GetmasterData("DashboardLongevityConfiguration");
            DataTable dataTable = service.MeterStatusWiseLongevityDetails(projectName, meterStatus, longevity);
            return base.PackageAsOkResponse("", dataTable);
        }

        [HttpGet]
        [Route("api/AssetMgmt/Projects/Dashboard/MeterTypeWiseLongevityDetails/{projectName}/{meterStatus}/{phase}/{ctwc}")]
        public IActionResult MeterTypeWiseLongevityDetails([FromRoute] string projectName, [FromRoute] string meterStatus, [FromRoute] string phase, [FromRoute] string ctwc)
        {
            if (string.IsNullOrEmpty(projectName) || string.IsNullOrEmpty(meterStatus) || string.IsNullOrEmpty(phase) || string.IsNullOrEmpty(ctwc))
            {
                string req = projectName is null ? "ProjectName" : meterStatus is null ? "MeterStatus" : phase is null ? "phase" : "ctwc";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            DataTable dataTable = service.MeterTypeWiseLongevityDetails(projectName, meterStatus, phase, ctwc);
            return base.PackageAsOkResponse("", dataTable);
        }

        [HttpGet]
        [Route("api/AssetMgmt/Projects/Dashboard/ManufactureWiseLongevityDetails/{projectName}/{meterStatus}/{manufacture}")]
        public IActionResult ManufactureWiseLongevityDetails([FromRoute] string projectName, [FromRoute] string meterStatus, [FromRoute] string manufacture)
        {
            if (string.IsNullOrEmpty(projectName) || string.IsNullOrEmpty(meterStatus) || string.IsNullOrEmpty(manufacture))
            {
                string req = projectName is null ? "ProjectName" : meterStatus is null ? "MeterStatus" : "Manufacture";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            DataTable dataTable = service.ManufactureWiseLongevityDetails(projectName, meterStatus, manufacture);
            return base.PackageAsOkResponse("", dataTable);
        }

        [HttpGet]
        [Route("api/AssetMgmt/Projects/Dashboard/VandorLongevityDetails/{projectName}/{vendor}/{workType}")]
        public IActionResult VandorLongevityDetails([FromRoute] string projectName, [FromRoute] string vendor, [FromRoute] string workType)
        {
            if (string.IsNullOrEmpty(projectName) || string.IsNullOrEmpty(vendor) || string.IsNullOrEmpty(workType))
            {
                string req = projectName is null ? "ProjectName" : vendor is null ? "vendor" : "workType";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            Dictionary<string, string> longevity = masterDataConfiguration.GetmasterData("DashboardLongevityConfiguration");
            DataTable dataTable = service.VandorLongevityDetails(projectName, vendor, workType, longevity);
            return base.PackageAsOkResponse("", dataTable);
        }

        protected DashboardView BuildDashboardView(string projectName, DataSet dataSet)
        {
            DashboardView view = new DashboardView();

            if (dataSet != null && dataSet.Tables.Count > 0)
            {
                var serverMeterStatus = masterDataConfiguration.GetmasterData("ServerMeterStatus");

                view.QuantityByMeterType = service.GetProjectMeterAvailabilityWiseMeterTypes(projectName);

                if (serverMeterStatus != null && serverMeterStatus.Count > 0)
                {
                    if (dataSet.Tables.Count > 0)
                    {
                        DataTable dt = dataSet.Tables[0];
                        var pendingMetersCount = 0;

                        dt = AddRowsNotMatchingDictionaryForMeterStatues(dt, serverMeterStatus);

                        if (view.QuantityByMeterType != null && view.QuantityByMeterType.Rows.Count > 0)
                        {
                            foreach (DataRow row in view.QuantityByMeterType.Rows)
                            {
                                pendingMetersCount += row.ReadInteger("PendingMetersCount");
                            }
                        }

                        dt.Rows.Add("Pending", pendingMetersCount);

                        dt.Columns["MtrStatus"].ColumnName = "MeterStatus";
                        dt.Columns["MtrCount"].ColumnName = "MeterCount";
                        view.MeterCountByStatus = dt;
                    }

                    if (dataSet.Tables.Count > 1)
                    {
                        DataTable dt = dataSet.Tables[1];

                        dt = AddRowsNotMatchingDictionaryForMeterType(dt, serverMeterStatus);

                        if (view.QuantityByMeterType != null && view.QuantityByMeterType.Rows.Count > 0)
                        {
                            foreach (DataRow row in view.QuantityByMeterType.Rows)
                            {
                                dt.Rows.Add("Pending", row.ReadString("Phase"), row.ReadString("CTWC"), $"{row.ReadString("Phase")}-{row.ReadString("CTWC")}", row.ReadInteger("PendingMetersCount"));
                            }
                        }

                        dt.Columns["MtrStatus"].ColumnName = "MeterStatus";
                        dt.Columns["Phase"].ColumnName = "Phase";
                        dt.Columns["CTWC"].ColumnName = "CTWC";
                        dt.Columns["Type"].ColumnName = "Type";
                        dt.Columns["MtrCount"].ColumnName = "MeterCount";
                        view.MeterCountByMeterType = dt;
                    }

                    if (dataSet.Tables.Count > 2)
                    {
                        DataTable dt = dataSet.Tables[2];
                        dt = AddRowsNotMatchingDictionaryForManufacture(dt, serverMeterStatus);

                        DataTable meterAvailabilityWiseManufacture = service.GetProjectMeterAvailabilityWiseManufacture(projectName);

                        if (meterAvailabilityWiseManufacture != null && meterAvailabilityWiseManufacture.Rows.Count > 0)
                        {
                            foreach (DataRow row in meterAvailabilityWiseManufacture.Rows)
                            {
                                dt.Rows.Add("Pending", row.ReadString("Manufacture"), row.ReadInteger("PendingMetersCount"));
                            }
                        }

                        dt.Columns["MtrStatus"].ColumnName = "MeterStatus";
                        dt.Columns["MfrName"].ColumnName = "ManufactureName";
                        dt.Columns["MtrCount"].ColumnName = "MeterCount";
                        view.MeterCountByMF = dt;
                    }
                }

                if (dataSet.Tables.Count > 3)
                {
                    DataTable dt = dataSet.Tables[3];
                    dt.Columns["CmpnyName"].ColumnName = "CompanyName";
                    dt.Columns["WrkType"].ColumnName = "WorkType";
                    dt.Columns["MtrCount"].ColumnName = "MeterCount";
                    dt.Columns.Add("DisplayName", typeof(string));

                    if (dt != null && dt.Rows.Count > 0)
                    {
                        DataRow rowToMove = dt.Rows.Cast<DataRow>().FirstOrDefault(x => x.ReadString("CompanyName").ToLower() == "utility");
                        if (rowToMove != null)
                        {
                            DataRow newRow = dt.NewRow();
                            newRow.ItemArray = rowToMove.ItemArray;
                            newRow["DisplayName"] = string.IsNullOrWhiteSpace(sysConfiguration.UtilityName) ? newRow.ReadString("CompanyName") : sysConfiguration.UtilityName;

                            dt.Rows.Remove(rowToMove);
                            dt.Rows.InsertAt(newRow, 0);
                        }
                    }

                    view.MeterCountByVendor = dt;
                }

                if (dataSet.Tables.Count > 4)
                {
                    DataTable dt = dataSet.Tables[4];
                    dt.Columns["WrkType"].ColumnName = "WorkType";
                    dt.Columns["VendorCount"].ColumnName = "VendorCount";
                    view.VendorCountByVendorType = dt;
                }

            }

            return view;
        }

        private DataTable AddRowsNotMatchingDictionaryForMeterStatues(DataTable dataTable, Dictionary<string, string> dictionary)
        {
            DataTable dt = dataTable.Clone();
            dt.Clear();

            foreach (var entry in dictionary)
            {
                int value = 0;

                foreach (DataRow row in dataTable.Rows)
                {
                    if (row["MtrStatus"].ToString() == entry.Key)
                    {
                        value = row.ReadInteger("MtrCount");
                        break;
                    }
                }

                dt.Rows.Add(entry.Key, value);
            }

            return dt;
        }

        private DataTable AddRowsNotMatchingDictionaryForMeterType(DataTable dataTable, Dictionary<string, string> dictionary)
        {
            DataTable dt = dataTable.Clone();
            dt.Clear();

            foreach (var entry in dictionary)
            {
                bool found = false;

                foreach (DataRow row in dataTable.Rows)
                {
                    if (row["MtrStatus"].ToString() == entry.Key)
                    {
                        found = true;
                        dt.Rows.Add(row.ReadString("MtrStatus"), row.ReadString("Phase"), row.ReadString("CTWC"), row.ReadString("Type"), row.ReadInteger("MtrCount"));
                    }
                }

                if (!found)
                {
                    dt.Rows.Add(entry.Key, "", "", "", 0);
                }
            }

            return dt;
        }

        private DataTable AddRowsNotMatchingDictionaryForManufacture(DataTable dataTable, Dictionary<string, string> dictionary)
        {
            DataTable dt = dataTable.Clone();
            dt.Clear();

            foreach (var entry in dictionary)
            {
                bool found = false;

                foreach (DataRow row in dataTable.Rows)
                {
                    if (row["MtrStatus"].ToString() == entry.Key)
                    {
                        found = true;
                        dt.Rows.Add(row.ReadString("MtrStatus"), row.ReadString("MfrName"), row.ReadInteger("MtrCount"));
                    }
                }

                if (!found)
                {
                    dt.Rows.Add(entry.Key, "", 0);
                }
            }

            return dt;
        }


        #region JioDashboard
        [HttpGet]
        [Route("api/AssetMgmt/Jio/Dashboard")]
        public async Task<IActionResult> JioDashboard([FromQuery] string fromdate, [FromQuery] string todate)
        {
            var result = await service.GetJioDashboardAsync(fromdate, todate);

            return base.PackageAsOkResponse("", result);
        }

        [HttpGet]
        [Route("api/AssetMgmt/Jio/Requests")]
        public async Task<IActionResult> GetJioRequests(
    [FromQuery] string fromdate,
    [FromQuery] string todate,
    [FromQuery] string status,
    [FromQuery] string search,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20,
    [FromQuery] bool download = false,
    [FromQuery] string format = "xls")
        {
            object result = null;

            // --- PHASE 1: DATA FETCHING ---
            try
            {
                if (download)
                {
                    page = 1;
                    pageSize = 500000;
                }

                // Fetch data from service
                result = await service.GetJioRequestsAsync(fromdate, todate, status, search, page, pageSize);

                if (result == null)
                {
                    return PackageAsBadResponse("GetJioRequests", OperationStatus.ValidationFailure, new[] { "No Record Found" });
                }

                if (!download)
                {
                    return base.PackageAsOkResponse("", result);
                }
            }
            catch (Exception ex)
            {
                // If the error happens here, your LINQ/Service layer is throwing it due to bad DB data
                return StatusCode(500, $"Data Fetch Error: {ex.Message}");
            }

            // --- PHASE 2: JSON EXTRACTION & STREAMING ---
            try
            {
                System.Text.Json.JsonElement requestsArray = default;
                bool found = false;

                using (var doc = System.Text.Json.JsonSerializer.SerializeToDocument(result))
                {
                    var root = doc.RootElement;
                    if (root.TryGetProperty("data", out var dataNode) || root.TryGetProperty("Data", out dataNode))
                    {
                        if (dataNode.TryGetProperty("requests", out requestsArray) || dataNode.TryGetProperty("Requests", out requestsArray))
                        {
                            found = true;
                        }
                    }
                    else if (root.TryGetProperty("requests", out requestsArray) || root.TryGetProperty("Requests", out requestsArray))
                    {
                        found = true;
                    }

                    if (!found || requestsArray.ValueKind != System.Text.Json.JsonValueKind.Array || requestsArray.GetArrayLength() == 0)
                    {
                        return PackageAsBadResponse("GetJioRequests", OperationStatus.ValidationFailure, new[] { "No data found to export." });
                    }

                    string fileName = $"JioRequests_{DateTime.Now:yyyyMMdd}";

                    Response.Clear();
                    Response.Headers.Add("Content-Disposition", $"attachment; filename={fileName}.{format}");
                    Response.ContentType = format.Equals("csv", StringComparison.OrdinalIgnoreCase) ? "text/csv" : "application/vnd.ms-excel";

                    using (var sw = new StreamWriter(Response.Body, System.Text.Encoding.UTF8, bufferSize: 8192, leaveOpen: true))
                    {
                        var firstItem = requestsArray.EnumerateArray().FirstOrDefault();
                        if (firstItem.ValueKind != System.Text.Json.JsonValueKind.Undefined)
                        {
                            var headers = firstItem.EnumerateObject().Select(p => p.Name).ToList();

                            if (format.Equals("csv", StringComparison.OrdinalIgnoreCase))
                            {
                                // Write Headers
                                await sw.WriteLineAsync(string.Join(",", headers.Select(header => $"\"{header}\"")));

                                // Write Rows incrementally
                                foreach (var row in requestsArray.EnumerateArray())
                                {
                                    var values = headers.Select(header =>
                                    {
                                        string cellVal = "";
                                        // BULLETPROOF NULL CHECK
                                        if (row.TryGetProperty(header, out var cellProp) && cellProp.ValueKind != System.Text.Json.JsonValueKind.Null)
                                        {
                                            cellVal = cellProp.ToString();
                                        }
                                        return $"\"{cellVal.Replace("\"", "\"\"")}\"";
                                    });
                                    await sw.WriteLineAsync(string.Join(",", values));
                                }
                            }
                            else
                            {
                                // Write HTML Table incrementally
                                await sw.WriteAsync("<table border='1'><tr>");
                                foreach (var header in headers)
                                {
                                    await sw.WriteAsync($"<th style='background-color:#EFEFEF;'>{header}</th>");
                                }
                                await sw.WriteAsync("</tr>");

                                foreach (var row in requestsArray.EnumerateArray())
                                {
                                    await sw.WriteAsync("<tr>");
                                    foreach (var header in headers)
                                    {
                                        string cellVal = "";
                                        // BULLETPROOF NULL CHECK
                                        if (row.TryGetProperty(header, out var cellProp) && cellProp.ValueKind != System.Text.Json.JsonValueKind.Null)
                                        {
                                            cellVal = cellProp.ToString();
                                        }
                                        await sw.WriteAsync($"<td>{System.Web.HttpUtility.HtmlEncode(cellVal)}</td>");
                                    }
                                    await sw.WriteAsync("</tr>");
                                }
                                await sw.WriteAsync("</table>");
                            }
                        }
                        await sw.FlushAsync();
                    }
                }

                return new EmptyResult();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Export extraction failed: {ex.Message}");
            }
        }
    }
        #endregion

    }

