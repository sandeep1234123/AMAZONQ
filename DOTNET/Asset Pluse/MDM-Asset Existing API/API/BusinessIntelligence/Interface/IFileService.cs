using System.Collections.Generic;
using System.Data;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;

namespace BusinessIntelligence.Interface
{
    public interface IFileService : IBaseApplicationService
    {
        DataTable GetFiles(string fileType);
        DataTable GetMeterFiles(string fileType);
        DataTable GetFileDetails(string fileName, string fileType);
        List<UploadedFile> AddTemporaryFiles(TempUploadedFiles tempFiles);
        UploadedFile SaveFile(UploadedFileWithUpdatedFileName uploadedFile);
        UploadedFile SaveFileNew(UploadedFileWithUpdatedFileName uploadedFile);
        List<UploadedFile> SaveFiles(List<UploadedFileWithUpdatedFileName> uploadedFiles);
        List<UploadedFile> SaveFilesNew(List<UploadedFileWithUpdatedFileName> uploadedFiles);
    }
}
