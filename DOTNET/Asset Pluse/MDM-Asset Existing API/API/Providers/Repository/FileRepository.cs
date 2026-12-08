using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using System;
using System.Data;

namespace Providers.Repository
{
    public class FileRepository : BaseApplicationRepository, IFileRepository
    {
        public FileRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }

        public DataTable GetFiles(string fileType, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = @"SELECT FileName, FileType, FilePath FROM File WHERE FileType = @FileType";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@FileType", fileType.ToLower());

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["FileName"].ColumnName = "FileName";
                dataTable.Columns["FileType"].ColumnName = "FileType";
                dataTable.Columns["FilePath"].ColumnName = "FilePath";
            }

            return dataTable;
        }

        public DataTable GetMeterFiles(string fileType, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string selectClauses = string.Empty;
            string whereClauses = string.Empty;
            string join = string.Empty;

            switch (fileType.ToLower())
            {
                case "inspectionreport":
                    selectClauses = $"InspctnRpt AS FileNumber, InspctnRptFile AS FileName, File.FilePath, '{fileType.ToLower()}' AS FileType";
                    whereClauses = "Where InspctnRpt IS NOT NULL";
                    join = $"LEFT JOIN File ON MeterFiles.InspctnRptFile = File.FileName AND File.FileType = '{fileType.ToLower()}'";
                    break;
                case "dispatchinstructionnumber":
                    selectClauses = $"DsptchInstrctnNo AS FileNumber, DsptchInstrctnFile AS FileName, File.FilePath, '{fileType.ToLower()}' AS FileType";
                    whereClauses = "Where DsptchInstrctnNo IS NOT NULL";
                    join = $"LEFT JOIN File ON MeterFiles.DsptchInstrctnFile = File.FileName AND File.FileType = '{fileType.ToLower()}'";
                    break;
                case "deliverychallannumber":
                    selectClauses = $"DlvryChlnNo AS FileNumber, DlvryChlnFile AS FileName, File.FilePath, '{fileType.ToLower()}' AS FileType";
                    whereClauses = "Where DlvryChlnNo IS NOT NULL";
                    join = $"LEFT JOIN File ON MeterFiles.DlvryChlnFile = File.FileName AND File.FileType = '{fileType.ToLower()}'";
                    break;
                default:
                    // code block
                    break;
            }

            string query = $@"Select distinct {selectClauses} from MeterFiles {join}  {whereClauses}";

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, new ParameterCollection());
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["FileNumber"].ColumnName = "FileNumber";
                dataTable.Columns["FileName"].ColumnName = "FileName";
                dataTable.Columns["FileType"].ColumnName = "FileType";
                dataTable.Columns["FilePath"].ColumnName = "FilePath";
            }

            return dataTable;
        }

        public DataTable GetFileDetails(string fileName, string fileType, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = @"SELECT FileName, FilePath, FileType, CreatedDate, CreatedBy FROM File WHERE FileName = @FileName AND FileType = @FileType";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@FileName", fileName);
            if (!string.IsNullOrEmpty(fileType))
            {
                parameters.Add("@FileType", fileType.ToLower());
            }
            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["FileName"].ColumnName = "FileName";
                dataTable.Columns["FilePath"].ColumnName = "FilePath";
                dataTable.Columns["FileType"].ColumnName = "FileType";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dataTable.Columns["CreatedBy"].ColumnName = "CreatedBy";
            }

            return dataTable;
        }

        public DataTable SearchFile(string fileName, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = @$"SELECT FileName, FilePath, FileType, CreatedDate WHERE File 
                                WHERE FileName {DataLibraryHelper.CaseInsensitiveLike()} @fileName ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@fileName", $"%{fileName}%");

            //query = PaginationQuery(query, "FileName", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["FileName"].ColumnName = "FileName";
            }
            return dataTable;
        }

        public string AddFile(UploadedFile fileDetails, int tenantID, int userID)
        {
            int identity = -1;

            string sqlQuery = @"INSERT INTO File(FileName, FilePath, FileType, CreatedDate, CreatedBy) VALUES (@FileName, @FilePath, @FileType, @CreatedDate, @CreatedBy)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@FileName", fileDetails.FileName);
            parameters.Add("@FilePath", fileDetails.FilePath);
            parameters.Add("@FileType", fileDetails.FileType.ToLower());
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
            }

            return identity.ToString();
        }

        public void UpdateFile(string fileName, UploadedFile fileDetails, int tenantID, int userID)
        {
            string sqlQuery = @"UPDATE File SET FilePath = @FilePath, FileType = @FileType WHERE FileName = @FileName";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@FilePath", "");
            parameters.Add("@FileType", fileDetails.FileType);
            parameters.Add("@FileName", fileDetails.FileName);


            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }
        }

        public void DeleteFile(string FileName)
        {
            string sqlQuery = @"UPDATE File SET IsActive = false WHERE FileName = @FileName";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@FileName", FileName);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
            }
        }
    }
}
