using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Providers.Repository.Data.DTOs.Request;
using Microsoft.AspNetCore.StaticFiles;
using System.Data;
using System.IO;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.DataStructures;
using System;
using System.Collections.Generic;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Essentials.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using WS_NotificationService.Interfaces;
using BusinessIntelligence.Configuration;
using System.Net.Http;
using System.Web;

namespace API.Controllers
{
    //[Authorize]
    [ApiController]
    public class FileController : BaseAssetMgmtController
    {
        private readonly IFileService service;
        private readonly ILogger<FileController> logger;

        public FileController(IFileService fileService, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<FileController> logger)
        : base(fileService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = fileService;
        }

        [HttpGet]
        [Route("api/AssetMgmt/Files")]
        [Route("api/AssetMgmt/Files/{fileName}")]
        public IActionResult GetFileDetails([FromRoute] string fileName, [FromQuery] string fileType)
        {
            IActionResult result = null;

            if (!string.IsNullOrEmpty(fileName))
            {
                result = FetchFile(fileName, fileType);
            }
            else if (!string.IsNullOrEmpty(fileType))
            {
                result = FetchFilesDetailsByType(fileType);
            }
            else
            {
                result = base.BadRequest();
            }

            return result;
        }

        [HttpPost("api/AssetMgmt/Files/TemporaryUpload")]
        public IActionResult TemporaryUpload(IFormFileCollection files, [FromForm] string fileType)
        {
            if (files.Count == 0 || string.IsNullOrEmpty(fileType))
            {
                string req = files.Count == 0 ? "files" : "fileType";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            Dictionary<string, object> dictionary = new Dictionary<string, object>();
            dictionary.Add("Entity", new TempUploadedFiles { Files = files, FileType = fileType });

            try
            {
                string result = service.Add(new RequestContext(), null, dictionary);
                List<UploadedFile> fileDetails = JsonSerializer.Deserialize<List<UploadedFile>>(result);
                return PackageAsOkResponse(fileType, fileDetails);
            }
            catch (ServiceValidationException ex)
            {
                OperationStatus status = OperationStatus.ValidationFailure;
                string[] array = ex.ValidationErrors;
                return PackageAsBadResponse(null, status, array);
            }
        }

        [HttpPost("api/AssetMgmt/Files/SaveFile")]
        public UploadedFile SaveFile(UploadedFileWithUpdatedFileName uploadedFile)
        {
            return service.SaveFile(uploadedFile);
        }

        private IActionResult FetchFilesDetailsByType(string fileType)
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(fileType))
            {
                DataTable dataTable = new DataTable();
                string fileTypeLwr = fileType.ToLower();

                if (fileTypeLwr == "inspectionreport" || fileTypeLwr == "dispatchinstructionnumber" || fileTypeLwr == "deliverychallannumber")
                {
                    dataTable = service.GetMeterFiles(fileType);
                }
                else
                {
                    dataTable = service.GetFiles(fileType);
                    foreach (DataRow dr in dataTable.Rows)
                    {
                        string completeFilePath = Path.Combine(dr.ReadString("FilePath"), dr.ReadString("FileName"));
                        if (!System.IO.File.Exists(completeFilePath) && !(completeFilePath.ToLower().StartsWith("http://") || completeFilePath.ToLower().StartsWith("https://")))
                        {
                            dr.Delete();
                        }
                    }
                }

                dataTable.Columns.Remove("FilePath");
                dataTable.AcceptChanges();
                response = base.PackageAsOkResponse(fileType, dataTable);
            }

            return response;
        }

        private IActionResult FetchFile(string fileName, string fileType)
        {
            IActionResult result = null;
            try
            {
                var fileDetails = service.GetFileDetails(fileName, fileType);
                if (fileDetails.Rows.Count > 0)
                {
                    string downloadFileName = fileDetails.Rows[0].ReadString("FileName");
                    string completeFilePath = fileDetails.Rows[0].ReadString("FilePath");

                    if (completeFilePath.ToLower().StartsWith("http://") || completeFilePath.ToLower().StartsWith("https://"))
                    {
                        using (var httpClient = new HttpClient())
                        {
                            var fileBytes = httpClient.GetByteArrayAsync(completeFilePath).Result;
                            result = File(fileBytes, "application/octet-stream", downloadFileName);
                        }
                    }
                    else
                    {
                        new FileExtensionContentTypeProvider().TryGetContentType(downloadFileName, out string contentType);
                        result = PhysicalFile(completeFilePath, contentType ?? "application/octet-stream", downloadFileName);
                    }
                }
                else
                {
                    throw new FileNotFoundException($"File Name: '{fileName}', File Type: '{fileType}' not found");
                }
            }
            catch (FileNotFoundException ex)
            {
                result = PackageAsBadResponse(null, OperationStatus.Failure, new string[] { ex.Message });
            }
            catch (Exception exception)
            {
                result = PackageAsBadResponse(null, OperationStatus.Failure, new string[] { exception.Message });
            }

            return result;
        }

    }
}
