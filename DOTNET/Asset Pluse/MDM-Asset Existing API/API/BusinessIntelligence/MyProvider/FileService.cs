using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Providers;
using Providers.Repository.Data.DTOs.Enum;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text.Json;

namespace BusinessIntelligence
{
    public class FileService : BaseApplicationService, IFileService
    {
        private readonly IFileRepository repository;
        private readonly ILogger<FileService> logger;
        private IConfiguration configuration { get; }

        public FileService(IFileRepository fileRepository, ILogger<FileService> logger, ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
            this.repository = fileRepository;
            this.configuration = configuration;
            this.logger = logger;
        }

        public DataTable GetFiles(string fileType)
        {
            return repository.GetFiles(fileType, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable GetMeterFiles(string fileType)
        {
            return repository.GetMeterFiles(fileType, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable GetFileDetails(string fileName, string fileType)
        {
            DataTable fileDetails = repository.GetFileDetails(fileName, fileType, Context.TenantID, Context.UserID);

            if (fileDetails.Rows.Count > 0)
            {
                string absoluteFilePath = fileDetails.Rows[0].ReadString("FilePath");
                string storedFileName = fileDetails.Rows[0].ReadString("FileName");

                if (!string.IsNullOrWhiteSpace(absoluteFilePath))
                {
                    string filePath = Path.Combine(absoluteFilePath, storedFileName);

                    if ((filePath.ToLower().StartsWith("http://") || filePath.ToLower().StartsWith("https://")) && Utility.FileExists(filePath))
                    {
                        fileDetails.Rows[0]["FilePath"] = filePath.Replace('\\', '/');
                    }
                    else if (File.Exists(filePath))
                    {
                        fileDetails.Rows[0]["FilePath"] = filePath;
                    }
                    else
                    {
                        throw new FileNotFoundException($"File Name: '{fileName}', File Type: '{fileType}' not found at expected location ('{filePath}')");
                    }
                }
            }

            return fileDetails;
        }

        #region Add
        protected override bool ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            TempUploadedFiles fileDetails = parameters["Entity"] as TempUploadedFiles;

            if (!System.Enum.IsDefined(typeof(FileType), fileDetails.FileType.ToLower()))
            {
                throw ServiceValidationException.GetInstance(null, new string[] { $"FileType - '{fileDetails.FileType}'  is invalied" });
            }

            foreach (var file in fileDetails.Files)
            {
                if (string.IsNullOrWhiteSpace(file.FileName))
                {
                    throw ServiceValidationException.GetInstance(null, new string[] { $"'File Name' is required" });
                }

                if (fileDetails.FileType.ToLower() == "rfp" || fileDetails.FileType.ToLower() == "inspectionreport" || fileDetails.FileType.ToLower() == "deliverychallannumber" || fileDetails.FileType.ToLower() == "dispatchinstructionnumber")
                {
                    DataTable isExist = GetFileDetails(file.FileName, fileDetails.FileType);

                    if (isExist.Rows.Count > 0)
                    {
                        errors.Add($"File '{file.FileName}' already exist");
                    }
                }
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray());
            }

            return isValidRequest;
        }

        protected override string AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            List<UploadedFile> fileDetails = new List<UploadedFile>();

            TempUploadedFiles tempFiles = parameters["Entity"] as TempUploadedFiles;

            string targetFolder = Path.Combine(DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture), Guid.NewGuid().ToString());
            string targetLocation = Path.Combine(GetFileStoreBaseLocation("Temp"), targetFolder);
            EnsureDirectory(targetLocation);

            foreach (var file in tempFiles.Files)
            {
                string filePath = Path.Combine(targetFolder, file.FileName);

                using (var stream = new FileStream(Path.Combine(targetLocation, file.FileName), FileMode.Create))
                {
                    file.CopyTo(stream);
                }

                UploadedFile uploadfile = new UploadedFile { FileName = file.FileName, FilePath = targetFolder, FileType = tempFiles.FileType, IsTemporary = true };
                fileDetails.Add(uploadfile);
            }

            //return JsonSerializer.Serialize(fileDetails);
            return JsonConvert.SerializeObject(fileDetails);
        }

        public List<UploadedFile> AddTemporaryFiles(TempUploadedFiles tempFiles)
        {
            if (!System.Enum.IsDefined(typeof(FileType), tempFiles.FileType.ToLower()))
            {
                throw ServiceValidationException.GetInstance(null, new string[] { $"FileType - '{tempFiles.FileType}'  is invalied" });
            }

            List<UploadedFile> fileDetails = new List<UploadedFile>();

            string targetFolder = Path.Combine(DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture), Guid.NewGuid().ToString());
            string targetLocation = Path.Combine(GetFileStoreBaseLocation("Temp"), targetFolder);
            EnsureDirectory(targetLocation);

            List<string> errors = new List<string>();

            foreach (var file in tempFiles.Files)
            {
                if (string.IsNullOrWhiteSpace(file.FileName))
                {
                    throw ServiceValidationException.GetInstance(null, new string[] { $"'File Name' is required" });
                }

                DataTable isExist = new DataTable();
                if (tempFiles.FileType.ToLower() == "rfp" && tempFiles.FileType.ToLower() == "inspectionreport" && tempFiles.FileType.ToLower() == "deliverychallannumber" && tempFiles.FileType.ToLower() == "dispatchinstructionnumber")
                {
                    isExist = GetFileDetails(file.FileName, tempFiles.FileType);
                }

                if (isExist?.Rows.Count > 0)
                {
                    errors.Add($"File '{file.FileName}' is already exist");
                }
                else
                {
                    string filePath = Path.Combine(targetFolder, file.FileName);

                    using (var stream = new FileStream(Path.Combine(targetLocation, file.FileName), FileMode.Create))
                    {
                        file.CopyTo(stream);
                    }

                    UploadedFile uploadfile = new UploadedFile { FileName = file.FileName, FilePath = targetFolder, FileType = tempFiles.FileType, IsTemporary = true };
                    fileDetails.Add(uploadfile);
                }
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray());
            }

            return fileDetails;
        }

        public UploadedFile SaveFile(UploadedFileWithUpdatedFileName uploadedFile)
        { //sandeep making conversion add Convert.boolean to handle the nullable 
            if (Convert.ToBoolean(uploadedFile.IsTemporary))
            {
                string sourceFolder = Path.Combine(GetFileStoreBaseLocation("Temp"), uploadedFile.FilePath);
                string filePath = Path.Combine(sourceFolder, uploadedFile.FileName);

                if (!string.IsNullOrWhiteSpace(uploadedFile.FileType) && File.Exists(filePath))
                {
                    string destinationFolder = GetFileStoreBaseLocation(uploadedFile.FileType);
                    uploadedFile.FilePath = Path.GetFullPath(destinationFolder);
                    EnsureDirectory(destinationFolder);
                    uploadedFile.FileName = string.IsNullOrWhiteSpace(uploadedFile.UpdatedFileName) ? uploadedFile.FileName : uploadedFile.UpdatedFileName;
                    File.Move(filePath, Path.Combine(destinationFolder, uploadedFile.FileName));
                    repository.AddFile(uploadedFile, Context.TenantID, Context.UserID);
                    uploadedFile.IsTemporary = false;
                }
                else
                {
                    logger.LogError($"File Name: '{uploadedFile.FileName}', File Type: '{uploadedFile.FileType}' not found at expected location ('{filePath}')");
                }
            }
            else 
            {
                try
                {
                    repository.AddFile(uploadedFile, Context.TenantID, Context.UserID);
                }
                catch
                { }
            }

            return uploadedFile;
        }
        public UploadedFile SaveFileNew(UploadedFileWithUpdatedFileName uploadedFile)
        { //sandeep making conversion add Convert.boolean to handle the nullable 
            if (Convert.ToBoolean(uploadedFile.IsTemporary))
            {
                string sourceFolder = Path.Combine(GetFileStoreBaseLocation("Temp"), uploadedFile.FilePath);
                string filePath = Path.Combine(sourceFolder, uploadedFile.FileName);

                if (!string.IsNullOrWhiteSpace(uploadedFile.FileType) && File.Exists(filePath))
                {
                    string destinationFolder = GetFileStoreBaseLocation(uploadedFile.FileType);
                    uploadedFile.FilePath = Path.GetFullPath(destinationFolder);
                    EnsureDirectory(destinationFolder);
                    uploadedFile.FileName = string.IsNullOrWhiteSpace(uploadedFile.UpdatedFileName) ? uploadedFile.FileName : uploadedFile.UpdatedFileName;
                    File.Move(filePath, Path.Combine(destinationFolder, uploadedFile.FileName));
                    //repository.AddFile(uploadedFile, Context.TenantID, Context.UserID);
                    uploadedFile.IsTemporary = false;
                }
                else
                {
                    logger.LogError($"File Name: '{uploadedFile.FileName}', File Type: '{uploadedFile.FileType}' not found at expected location ('{filePath}')");
                }
            }
            else
            {
                try
                {
                    //repository.AddFile(uploadedFile, Context.TenantID, Context.UserID);
                }
                catch
                { }
            }

            return uploadedFile;
        }

        public List<UploadedFile> SaveFiles(List<UploadedFileWithUpdatedFileName> uploadFiles)
        {
            List<UploadedFile> uploadedFiles = null;
            if (uploadFiles != null)
            {
                foreach (var uploadedFile in uploadFiles)
                {
                    if (uploadedFiles is null)
                    {
                        uploadedFiles = new List<UploadedFile>();
                    }

                    uploadedFiles.Add(SaveFile(uploadedFile));
                }
            }

            return uploadedFiles;
        }

        public List<UploadedFile> SaveFilesNew(List<UploadedFileWithUpdatedFileName> uploadFiles)
        {
            List<UploadedFile> uploadedFiles = null;
            if (uploadFiles != null)
            {
                foreach (var uploadedFile in uploadFiles)
                {
                    if (uploadedFiles is null)
                    {
                        uploadedFiles = new List<UploadedFile>();
                    }

                    uploadedFiles.Add(SaveFileNew(uploadedFile));
                }
            }

            return uploadedFiles;
        }

        #endregion Add

        private string GetFileStoreBaseLocation(string fileType)
        {
            string fileStoreBaseLocation = configuration.GetFolder("FileStore");

            switch (fileType.ToLower())
            {
                case "rfp":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("RFP");
                        break;
                    }
                case "inspectionreport":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("InspectionReport");
                        break;
                    }
                case "deliverychallannumber":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("DeliveryChallanNumber");
                        break;
                    }
                case "dispatchinstructionnumber":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("DispatchInstructionNumber");
                        break;
                    }
                case "installationmeterimage":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("InstallationMeterImage");
                        break;
                    }
                case "installationmetervideo":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("InstallationMeterVideo");
                        break;
                    }
                case "moveoutmeterimage":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("MoveOutMeterImage");
                        break;
                    }
                case "moveoutmetervideo":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("MoveOutMeterVideo");
                        break;
                    }
                case "oldmeterimage":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("OldMeterImage");
                        break;
                    }
                case "oldmetervideo":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("OldMeterVideo");
                        break;
                    }
                case "temp":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("TemporaryFileStore");
                        break;
                    }
                case "MIDataSharePath":
                    {
                        fileStoreBaseLocation = configuration.GetFolder("MIDataSharePath");
                        break;
                    }
            }

            return fileStoreBaseLocation;
        }

        private void EnsureDirectory(string directoryPath)
        {
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }
        }
    }
}
