using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.MyProvider.Data.Assets.Model;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Logging;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Essentials.Web;
using iText.Kernel.Exceptions;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OfficeOpenXml;
using Providers.Repository.Data.DTOs.Enum;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using WS_NotificationService.Data;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    public class BaseAssetMgmtController : ResourceController
    {
        const string filterKeyCreatedDateFrom = "createdDateFrom";
        const string filterKeyCreatedDateTo = "createdDateTo";
        private IBaseApplicationService resourceService { get; }
        private ILogger logger { get; }
        private readonly INotificationPublisher notificationPublisher;
        private readonly NotificationConfigurations notificationConfigurations;
        private IMeterInstallationService installationService;
        private ApplicationUser user;
        private AutoMapper.Configuration.IConfiguration configuration;

        protected BaseAssetMgmtController(IBaseApplicationService service, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger logger)
            : base(service, user, configuration, logger)
        {
            resourceService = service;
            this.logger = logger;
            this.notificationPublisher = notificationPublisher;
            this.notificationConfigurations = notificationConfigurations;
        }

        protected void ExtractDateFilters(Dictionary<string, object> filters)
        {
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

        protected IActionResult GetListDownload(RangeRequest request, bool download = false, string format = "xls")
        {
            IActionResult response = null;

            if (download)
            {
                request.Start = 1;
                request.End = request.TotalRecords ?? request.End;
            }
            response = base.GetList(request);
            if (response is OkObjectResult okObjectRest)
            {
                DefaultResponse data = (DefaultResponse)okObjectRest.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                if (dt.Rows.Count < 2 && request.Start > 1 && dt.Columns.Count == 1)
                {
                    int? start = request.Start;
                    int? end = request.End;
                    request.Start = start - (end - start) - 1;
                    request.End = end - (end - start) - 1;
                    request.TotalRecords = 0;
                    response = base.GetList(request);
                }
            }

            if (download && response is OkObjectResult okObjectResult)
            {
                DefaultResponse data = (DefaultResponse)okObjectResult.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                DownloadView downloadView = BuildDownloadView(request, dt);
                if (format == "xls")
                {
                    response = DownloadExcel(downloadView);
                }
                else if (format == "csv")
                {
                    response = DownloadCSV(downloadView);
                }
                else
                {
                    response = DownloadPDF(downloadView);
                }
            }

            return response;
        }
        protected IActionResult GetMCOListDownload(RangeRequest request, bool download = false, string format = "xls")
        {
            IActionResult response = null;

            if (download)
            {
                request.Start = 1;
                request.End = request.TotalRecords ?? request.End;
            }
            response = base.GetMCOResyncList(request);
            if (response is OkObjectResult okObjectRest)
            {
                DefaultResponse data = (DefaultResponse)okObjectRest.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                if (dt.Rows.Count < 2 && request.Start > 1 && dt.Columns.Count == 1)
                {
                    int? start = request.Start;
                    int? end = request.End;
                    request.Start = start - (end - start) - 1;
                    request.End = end - (end - start) - 1;
                    request.TotalRecords = 0;
                    response = base.GetMCOResyncList(request);
                }
            }

            if (download && response is OkObjectResult okObjectResult)
            {
                DefaultResponse data = (DefaultResponse)okObjectResult.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                DownloadView downloadView = BuildDownloadView(request, dt);
                if (format == "xls")
                {
                    response = DownloadExcel(downloadView);
                }
                else if (format == "csv")
                {
                    response = DownloadCSV(downloadView);
                }
                else
                {
                    response = DownloadPDF(downloadView);
                }
            }

            return response;
        }
        protected IActionResult GetNScListDownload(RangeRequest request, string type, string p_offhierarchy, string p_offhierarchy_name, bool download = false, string format = "xls")
        {
            IActionResult response = null;

            if (download)
            {
                request.Start = 1;
                request.End = request.TotalRecords ?? request.End;
            }
            response = base.GetNSCList(request, type, p_offhierarchy, p_offhierarchy_name);
            if (response is OkObjectResult okObjectRest)
            {
                DefaultResponse data = (DefaultResponse)okObjectRest.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                if (dt.Rows.Count < 2 && request.Start > 1 && dt.Columns.Count == 1)
                {
                    int? start = request.Start;
                    int? end = request.End;
                    request.Start = start - (end - start) - 1;
                    request.End = end - (end - start) - 1;
                    request.TotalRecords = 0;
                    response = base.GetNSCList(request, type, p_offhierarchy, p_offhierarchy_name);
                }
            }

            if (download && response is OkObjectResult okObjectResult)
            {
                DefaultResponse data = (DefaultResponse)okObjectResult.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                DownloadView downloadView = BuildDownloadView(request, dt);
                if (format == "xls")
                {
                    response = DownloadExcel(downloadView);
                }
                else if (format == "csv")
                {
                    response = DownloadCSV(downloadView);
                }
                else
                {
                    response = DownloadPDF(downloadView);
                }
            }

            return response;
        }
        protected IActionResult GetErrorListDownload(RangeRequest request, bool download = false, string format = "xls")
        {
            IActionResult response = null;

            if (download)
            {
                request.Start = 1;
                request.End = request.TotalRecords ?? request.End;
            }
            response = base.GetErrorList(request);
            if (response is OkObjectResult okObjectRest)
            {
                DefaultResponse data = (DefaultResponse)okObjectRest.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                if (dt.Rows.Count < 2 && request.Start > 1 && dt.Columns.Count == 1)
                {
                    int? start = request.Start;
                    int? end = request.End;
                    request.Start = start - (end - start) - 1;
                    request.End = end - (end - start) - 1;
                    request.TotalRecords = 0;
                    response = base.GetList(request);
                }
            }

            if (download && response is OkObjectResult okObjectResult)
            {
                DefaultResponse data = (DefaultResponse)okObjectResult.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                DownloadView downloadView = BuildDownloadView(request, dt);
                if (format == "xls")
                {
                    response = DownloadExcel(downloadView);
                }
                else if (format == "csv")
                {
                    response = DownloadCSV(downloadView);
                }
                else
                {
                    response = DownloadPDF(downloadView);
                }
            }

            return response;
        }

        protected IActionResult GetErrorListDownloadSM(RangeRequest request, bool download = false, string format = "xls")
        {
            IActionResult response = null;

            if (download)
            {
                request.Start = 1;
                request.End = request.TotalRecords ?? request.End;
            }
            response = base.GetErrorListSM(request);
            if (response is OkObjectResult okObjectRest)
            {
                DefaultResponse data = (DefaultResponse)okObjectRest.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                if (dt.Rows.Count < 2 && request.Start > 1 && dt.Columns.Count == 1)
                {
                    int? start = request.Start;
                    int? end = request.End;
                    request.Start = start - (end - start) - 1;
                    request.End = end - (end - start) - 1;
                    request.TotalRecords = 0;
                    response = base.GetList(request);
                }
            }

            if (download && response is OkObjectResult okObjectResult)
            {
                DefaultResponse data = (DefaultResponse)okObjectResult.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                DownloadView downloadView = BuildDownloadView(request, dt);
                if (format == "xls")
                {
                    response = DownloadExcel(downloadView);
                }
                else if (format == "csv")
                {
                    response = DownloadCSV(downloadView);
                }
                else
                {
                    response = DownloadPDF(downloadView);
                }
            }

            return response;
        }

        protected IActionResult GetListDownloadSm(RangeRequest request, bool download = false, string format = "xls")
        {
            IActionResult response = null;

            if (download)
            {
                request.Start = 1;
                request.End = request.TotalRecords ?? request.End;
            }
            response = base.GetListSm(request);
            if (response is OkObjectResult okObjectRest)
            {
                DefaultResponse data = (DefaultResponse)okObjectRest.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                if (dt.Rows.Count < 2 && request.Start > 1 && dt.Columns.Count == 1)
                {
                    int? start = request.Start;
                    int? end = request.End;
                    request.Start = start - (end - start) - 1;
                    request.End = end - (end - start) - 1;
                    request.TotalRecords = 0;
                    response = base.GetList(request);
                }
            }

            if (download && response is OkObjectResult okObjectResult)
            {
                DefaultResponse data = (DefaultResponse)okObjectResult.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                DownloadView downloadView = BuildDownloadView(request, dt);
                if (format == "xls")
                {
                    response = DownloadExcel(downloadView);
                }
                else if (format == "csv")
                {
                    response = DownloadCSV(downloadView);
                }
                else
                {
                    response = DownloadPDF(downloadView);
                }
            }

            return response;
        }

        protected virtual DownloadView BuildDownloadView(RangeRequest rangeRequest, DataTable datatable)
        {
            return new DownloadView { Title = datatable.TableName, Data = datatable };
        }

        protected virtual IActionResult DownloadExcel(DownloadView dt)
        {
            MemoryStream stream = new MemoryStream();

            using (ExcelPackage package = new ExcelPackage())
            {
                ExcelWorksheet worksheet = package.Workbook.Worksheets.Add(dt.Title);

                // Write the column names to the worksheet
                for (int col = 0; col < dt.Data.Columns.Count; col++)
                {
                    worksheet.Cells[1, col + 1].Value = dt.Data.Columns[col].ColumnName;
                }

                // Write the data rows to the worksheet
                for (int row = 0; row < dt.Data.Rows.Count; row++)
                {
                    for (int col = 0; col < dt.Data.Columns.Count; col++)
                    {
                        var item = dt.Data.Rows[row][col];
                        var contentCell = worksheet.Cells[row + 2, col + 1];
                        contentCell.Value = item;

                        if (item is DateTime dateTime)
                        {
                            contentCell.Style.Numberformat.Format = "dd/mm/yyyy h:mm:ss AM/PM";
                        }
                    }
                }

                package.SaveAs(stream);
                stream.Position = 0;
            }

            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{dt.Title}.xlsx");
        }

        protected virtual IActionResult DownloadPDF(DownloadView dt)
        {
            DataTable dataTable = dt.Data;
            MemoryStream memoryStream = new MemoryStream();

            // Create a new PDF writer
            PdfWriter pdfWriter = new PdfWriter(memoryStream);
            PdfDocument pdfDocument = new PdfDocument(pdfWriter);
            Document document = new Document(pdfDocument);

            // Create a table with the number of columns in the DataTable
            Table table = new Table(dataTable.Columns.Count);

            // Set the table headers from the DataTable column names
            foreach (DataColumn column in dataTable.Columns)
            {
                Cell cell = new Cell().Add(new Paragraph(column.ColumnName));
                table.AddHeaderCell(cell);
            }

            // Add data rows to the table
            foreach (DataRow row in dataTable.Rows)
            {
                foreach (DataColumn column in dataTable.Columns)
                {
                    table.AddCell(new Cell().Add(new Paragraph(row[column].ToString())));
                }
            }

            // Set the width of the table to fit the page
            PageSize pageSize;
            // Set the width of the table to fit the page
            if (dataTable.Columns.Count > 10)
            {
                // Adjust font size for more columns
                table.SetFontSize(8);
                // Set A1 landscape
                pageSize = PageSize.A1.Rotate();
                table.SetWidth(UnitValue.CreatePercentValue(100));
            }
            else
            {
                // Set A4 size
                pageSize = PageSize.A4;
                table.SetWidth(UnitValue.CreatePointValue(pageSize.GetWidth() - (document.GetLeftMargin() + document.GetRightMargin())));
            }

            // Set the page size through PdfDocument
            pdfDocument.SetDefaultPageSize(pageSize);
            // Add the table to the document
            document.Add(table);

            // Close the document
            document.Close();

            // Get the generated PDF as a byte array
            byte[] pdfBytes = memoryStream.ToArray();

            // Do something with the PDF, such as saving it to a file or sending it as a response
            return File(pdfBytes, "application/pdf", $"{dt.Title}.pdf");
        }

        protected virtual IActionResult DownloadCSV(DownloadView dt)
        {
            MemoryStream stream = new MemoryStream();
            StreamWriter writer = new StreamWriter(stream, Encoding.UTF8);

            // Write column headers
            for (int col = 0; col < dt.Data.Columns.Count; col++)
            {
                writer.Write(dt.Data.Columns[col].ColumnName);
                if (col < dt.Data.Columns.Count - 1)
                    writer.Write(",");
                else
                    writer.Write("\n");
            }

            // Write data rows
            for (int row = 0; row < dt.Data.Rows.Count; row++)
            {
                for (int col = 0; col < dt.Data.Columns.Count; col++)
                {
                    var item = dt.Data.Rows[row][col];
                    writer.Write(item);
                    if (col < dt.Data.Columns.Count - 1)
                        writer.Write(",");
                    else
                        writer.Write("\n");
                }
            }

            writer.Flush();
            stream.Position = 0;

            return File(stream, "text/csv", $"{dt.Title}.csv");
        }


        protected async Task<byte[]> GenerateThumbnail(string imagePath, int thumbnailWidth = 50, int thumbnailHeight = 50)
        {
            byte[] thumbnailBytes = null;
            using (System.Drawing.Image originalImage = System.Drawing.Image.FromFile(imagePath))
            {
                using (Bitmap thumbnailBitmap = new Bitmap(thumbnailWidth, thumbnailHeight))
                {
                    // Create a Graphics object
                    using (Graphics thumbnailGraphics = Graphics.FromImage(thumbnailBitmap))
                    {
                        // Set the interpolation mode
                        thumbnailGraphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Low;

                        // Draw the thumbnail image
                        thumbnailGraphics.DrawImage(originalImage, 0, 0, thumbnailWidth, thumbnailHeight);

                        // Save the thumbnail image to a MemoryStream
                        using (MemoryStream thumbnailStream = new MemoryStream())
                        {
                            thumbnailBitmap.Save(thumbnailStream, ImageFormat.Jpeg);
                            thumbnailBytes = thumbnailStream.ToArray();
                        }
                    }
                }
            }

            return thumbnailBytes;
        }

        protected virtual IActionResult MSEDCL_AddResource(object entity, string operation = null)
        {
            try
            {
                var identity = base.MSEDCL_AddResource(entity, operation);
                Notification(entity, ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName);
                return identity;
            }
            catch (Exception exception)
            {
                return PackageAsServerErrorResponse(exception.Message);
            }
        }
        protected virtual IActionResult DeleteResource(object entity, string operation = null)
        {
            OperationStatus status = OperationStatus.Success;
            Dictionary<string, object> dictionary = new Dictionary<string, object>();
            dictionary.Add("Entity", entity);
            try
            {
                bool identity = resourceService.Delete(dictionary, operation);

                if (identity && operation != LifecycleSource.PD.ToString())
                {
                    Notification(entity, ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName);
                }

                return PackageAsOkResponse(null, identity, status);
            }
            catch (ServiceValidationException ex)
            {
                status = OperationStatus.ValidationFailure;
                return PackageAsBadResponse(null, status, ex.ValidationErrors);
            }
            catch (Exception exception)
            {
                return PackageAsServerErrorResponse(exception.Message);
            }
        }
        protected virtual IActionResult UpdateResource(object entity, string operation = null)
        {
            OperationStatus status = OperationStatus.Success;
            Dictionary<string, object> dictionary = new Dictionary<string, object>();
            dictionary.Add("Entity", entity);
            try
            {
                bool identity = resourceService.Update(dictionary);

                if (identity)
                {
                    Notification(entity, ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName);
                }

                return PackageAsOkResponse(null, identity, status);
            }
            catch (ServiceValidationException ex)
            {
                status = OperationStatus.ValidationFailure;
                return PackageAsBadResponse(null, status, ex.ValidationErrors);
            }
            catch (Exception exception)
            {
                return PackageAsServerErrorResponse(exception.Message);
            }
        }

        /// <summary>
        /// UpdateResourceObject
        /// </summary>
        /// <param name="entity"></param>
        /// <param name="operation"></param>
        /// <returns></returns>
        protected virtual IActionResult UpdateResourceObject(object entity, string operation = null)
        {
            OperationStatus status = OperationStatus.Success;
            Dictionary<string, object> dictionary = new Dictionary<string, object>();
            dictionary.Add("Entity", entity);
            try
            {
                bool identity = true;
                dynamic response = resourceService.UpdateObject(dictionary); 

                if (response?.Success)
                {
                    Notification(entity, ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName);
                }

                return PackageAsOkResponse(null, response, status, new string[]
    { response?.Status, response?.Message});
            }
            catch (ServiceValidationException ex)
            {
                status = OperationStatus.ValidationFailure;
                return PackageAsBadResponse(null, status, ex.ValidationErrors);
            }
            catch (Exception exception)
            {
                return PackageAsServerErrorResponse(exception.Message);
            }
        }
        protected virtual IActionResult UpdateResourceSM(object entity, string operation = null)
        {
            OperationStatus status = OperationStatus.Success;
            Dictionary<string, object> dictionary = new Dictionary<string, object>();
            dictionary.Add("Entity", entity);
            try
            {
                bool identity = resourceService.UpdateSM(dictionary);

                if (identity)
                {
                    Notification(entity, ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName);
                }

                return PackageAsOkResponse(null, identity, status);
            }
            catch (ServiceValidationException ex)
            {
                status = OperationStatus.ValidationFailure;
                return PackageAsBadResponse(null, status, ex.ValidationErrors);
            }
            catch (Exception exception)
            {
                return PackageAsServerErrorResponse(exception.Message);
            }
        }

        protected void Notification(object request, string catagory, string events)
        {
            if (notificationConfigurations.IsNotificationEventActive(catagory, $"{events}{catagory}"))
            {
                notificationPublisher.Publish(new Notification { Category = catagory, Title = $"{events}{catagory}", EventTime = new DateTime(), Parameters = JsonSerializer.Serialize(request) });
            }
        }

        protected virtual IActionResult AddResource(object entity, string operation = null)
        {
            try
            {
                var identity = base.AddResource(entity, operation);
                Notification(entity, ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName);
                return identity;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Error occurred in AddResource: {message}", exception.Message);
                return PackageAsServerErrorResponse(exception.Message);
            }
        }
        protected virtual IActionResult MI_Add(object entity, string operation = null)
        {
            try
            {
                var identity = base.MI_Add(entity, operation);
                Notification(entity, ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName);
                return identity;
            }
            catch (Exception exception)
            {
                return PackageAsServerErrorResponse(exception.Message);
            }
        }
        //Added for fixation of filters
        protected DateTime GetDateTimeFromJsonFixFormat(string dateTimeAsString)
        {
            var date = Convert.ToDateTime(dateTimeAsString).ToString("yyyy-MM-ddTHH:mm:sszzz");
            return Convert.ToDateTime(date);
        }
        protected virtual IActionResult DTCmaster_Add(object entity, string operation = null)
        {
            IActionResult result = null;
            try
            {
                List<CreatedResult_MI> identity = base.DTCmaster_Add(entity, operation);
                if (identity != null && identity.Count > 0)
                {
                    result = new OkObjectResult(identity);
                }
                else
                {
                    throw new Exception("No response received from the Add method.");
                }
                Notification(entity, ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName);
            }
            catch (Exception exception)
            {
                var errorResponse = new ResponseArray1
                {
                    REQUEST_ID = null, // You need to set the actual request ID or leave it null
                    STATUS = "FAILED",
                    DESCRIPTION = exception.Message
                };

                result = new OkObjectResult(errorResponse);
            }
            return result;
        }
        protected virtual IActionResult Feedermaster_Add(object entity, string operation = null)
        {
            IActionResult result = null;
            try
            {
                List<CreatedResult_MI> identity = base.Feedermaster_AddResource(entity, operation);
                if (identity != null && identity.Count > 0)
                {
                    result = new OkObjectResult(identity);
                }
                else
                {
                    throw new Exception("No response received from the Add method.");
                }

                Notification(entity, ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName);
            }
            catch (Exception exception)
            {
                var errorResponse = new ResponseArray1
                {
                    REQUEST_ID = null, // You need to set the actual request ID or leave it null
                    STATUS = "FAILED",
                    DESCRIPTION = exception.Message
                };

                result = new OkObjectResult(errorResponse);
            }
            return result;

        }

        protected virtual IActionResult Substationmaster_Add(object entity, string operation = null)
        {
            IActionResult result = null;
            try
            {
                List<CreatedResult_MI> identity = base.Substationmaster_AddResource(entity, operation);
                if (identity != null && identity.Count > 0)
                {
                    result = new OkObjectResult(identity);
                }
                else
                {
                    throw new Exception("No response received from the Add method.");
                }
                Notification(entity, ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName);
            }
            catch (Exception exception)
            {
                var errorResponse = new ResponseArray1
                {
                    REQUEST_ID = null, // You need to set the actual request ID or leave it null
                    STATUS = "FAILED",
                    DESCRIPTION = exception.Message
                };

                //var errorResponseUpperCase = ConvertKeysToUpperCase(errorResponse);

                result = new OkObjectResult(errorResponse);
            }
            return result;

        }

        //Response for UPPCL ProcessResourceOperation can be reused for add, update, delete operations.
        protected IActionResult ProcessResourceOperation(object entity, Func<Dictionary<string, object>, (bool isSuccess, string message)> operationFunc)
        {
            if (entity is null)
            {
                throw new ArgumentNullException(nameof(entity), "Value cannot be null.");
            }

            string responseCode = "MDMERR-009";
            string responseMsg = "Service has encountered an error";
            string meterNo = entity?.GetType().GetProperty("MeterNumber")?.GetValue(entity)?.ToString();
            string requestId = entity?.GetType().GetProperty("RequestId")?.GetValue(entity)?.ToString();
            //RequestContext requestContext = GetRequestContextInstance();

            Dictionary<string, object> parameters = new() { { "Entity", entity } };

            try
            {
                (bool isSuccess, string message) = operationFunc(parameters);

                responseCode = message == "2" ? "MDM-002" : "MDM-000";
                responseMsg = message == "2" ? "Consumer detail not found" : "Transaction posted successfully";

                Notification(entity, ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName);
            }
            catch (ServiceValidationException exception)
            {
                responseCode = "MDMERR-003";
                responseMsg = $"Validation error: {string.Join(", ", exception.ValidationErrors)}";
            }
            catch (Npgsql.PostgresException pgException) when (pgException.SqlState == "23505")
            {
                responseCode = "MDM-001";
                responseMsg = "Duplicate transaction";
            }
            catch (Npgsql.PostgresException pgException)
            {
                responseMsg = $"Service has encountered an error: {pgException.MessageText}";
            }
            catch (Exception exception)
            {
                logger.Error(new Error
                {
                    MessageID = requestId,
                    ReportingProcessLogical = Title,
                    ProcessingStage = "Processing Resource Operation",
                    InterpretedErrorMessage = "Error processing resource",
                    Exception = exception
                });

                if (exception.InnerException is Npgsql.PostgresException pgEx)
                {
                    responseCode = pgEx.SqlState == "23505" ? "MDM-001" : "MDMERR-009";
                    responseMsg = pgEx.SqlState == "23505" ? "Duplicate transaction" : $"Service has encountered an error: {pgEx.MessageText}";
                }
            }

            return ResourceResponse.CreateResponse(requestId, meterNo, responseCode, responseMsg);
        }
    }
}
