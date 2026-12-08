using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Request;
using System.Data;

namespace Providers.Repository.Interfaces
{
    public interface IFileRepository
    {
        DataTable GetFiles(string fileType, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetMeterFiles(string fileType, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetFileDetails(string fileName, string fileType, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable SearchFile(string fileName, int tenantID, int userID, bool isDebuggingEnabled = false);
        string AddFile(UploadedFile FileDetails, int tenantID, int userID);
        void UpdateFile(string FileName, UploadedFile FileDetails, int tenantID, int userID);
        void DeleteFile(string FileName);
    }
}
