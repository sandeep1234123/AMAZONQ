using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Npgsql;
using Providers.Common.Data;
using Providers.Repository.Interfaces;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class BulkImportRepository : BaseApplicationRepository, IBulkImportRepository
    {
        public BulkImportRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = @"SELECT CreatedDate, CreatedBy, FileName, Status, ActionName, ImportStartDate, ImportEndDate, Remark";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM BulkRequestLogs";

            string whereClause = string.Empty;

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" CreatedDate <= @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0 && rangeRequest.Search.ContainsKey("fileName"))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                {
                    whereClause += " AND";
                }
                string fileName = rangeRequest.Search["fileName"].ToString();
                whereClause += $" fileName {DataLibraryHelper.CaseInsensitiveLike()} @fileName";
                parameters.Add("@fileName", $"%{fileName}%");
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "CreatedDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["CreatedDate"].ColumnName = "UploadedDateTime";
                dataTable.Columns["CreatedBy"].ColumnName = "UploadedBy";
                dataTable.Columns["FileName"].ColumnName = "FileName";
                dataTable.Columns["ActionName"].ColumnName = "ActionName";
                dataTable.Columns["ImportStartDate"].ColumnName = "ImportStartDate";
                dataTable.Columns["ImportEndDate"].ColumnName = "ImportEndDate";
                dataTable.Columns["Remark"].ColumnName = "Remark";
            }

            return dataTable;
        }

        public DataTable GetBulkImportLogList(RangeRequest rangeRequest, bool isCountRequired)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = @" SELECT logid,requestparameters,requesttime,status,successcount,failedcount,clientip";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM BulkInsertLog ";

            string whereClause = string.Empty;

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" requesttime >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" requesttime <= @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "requesttime", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["logid"].ColumnName = "LogId";
                dataTable.Columns["requestparameters"].ColumnName = "Payload";
                dataTable.Columns["requesttime"].ColumnName = "RequestDate";
                dataTable.Columns["status"].ColumnName = "Status";
                dataTable.Columns["clientip"].ColumnName = "ClientIp";                
                dataTable.Columns["successcount"].ColumnName = "SuccessCount";
                dataTable.Columns["failedcount"].ColumnName = "FailedCount";
            }

            return dataTable;
        }

        public DataTable GetBulkImportLogListForMeterByLogId(int logid)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

             query = @" SELECT mtrno,errormessage FROM public.BulkInsertLogByMeterWise ";

            string whereClause = string.Empty;

            if (logid > 0)
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" bulklogid = @logid";
                    parameters.Add("@logid", logid);
                

            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            DataTable dataTable = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["mtrno"].ColumnName = "Mtr No";
                dataTable.Columns["errormessage"].ColumnName = "Error message";

            }

            return dataTable;
        }

        

        public DataTable GetImportFile(string status, string fileName = null)
        {
            DataTable dataTable = null;
            ParameterCollection parameters = new ParameterCollection();

            string query = @"SELECT FileName, FilePath, ActionName, Status, ImportStartDate, ImportEndDate, CreatedDate FROM BulkRequestLogs";

            string whereClause = null;

            if (!string.IsNullOrEmpty(status))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                {
                    whereClause += " AND";
                }

                whereClause = $" Status  = @Status";
                parameters.Add("@Status", status);
            }

            if (!string.IsNullOrEmpty(fileName))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                {
                    whereClause += " AND";
                }

                whereClause = $" FileName  = @FileName";
                parameters.Add("@FileName", fileName);
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["FileName"].ColumnName = "FileName";
                dataTable.Columns["FilePath"].ColumnName = "FilePath";
                dataTable.Columns["ActionName"].ColumnName = "ActionName";
                dataTable.Columns["Status"].ColumnName = "Status";
                dataTable.Columns["ImportStartDate"].ColumnName = "ImportStartDate";
                dataTable.Columns["ImportEndDate"].ColumnName = "ImportEndDate";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }

        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string fileName = rangeRequest.Search["fileName"];

            string query = $@"SELECT FileName FROM BulkRequestLogs WHERE FileName {DataLibraryHelper.CaseInsensitiveLike()} @FileName";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@FileName", $"%{fileName}%");

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    query += @$" AND CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    query += @$" AND CreatedDate <= @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            query = PaginationQuery(query, "FileName", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["FileName"].ColumnName = "fileName";
            }

            return dataTable;
        }


        //Check the Project code
        public string ProjectNameExists(string projectName)
        {
            string query = @"
                           SELECT COUNT(1)
                           FROM project
                           WHERE prjctname = @ProjectName
                           LIMIT 1";

            var parameters = new ParameterCollection();
            parameters.Add("@ProjectName", projectName);
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            var result = dataLibrary.ExecuteScalar(query, parameters);
            return result != null && Convert.ToInt32(result) > 0 ? "Valid Project" : "Invalid Project";
        }
        private bool IsValidValue(string value, List<string> validValues)
        {
            return validValues.Contains(value, StringComparer.OrdinalIgnoreCase);
        }

        //SAVE DATA IN ASSET TABLE
        //public BooleanResponse SaveAssetsData(string query, DataTable parameters)
        //{
        //    var response = new BooleanResponse();
        //    List<string> validationErrors = new List<string>();

        //    // Define valid values for columns (you can expand this dictionary as needed)
        //    var validationRules = new Dictionary<string, List<string>>
        //    {
        //        { "phase", new List<string> { "1 Phase", "3 Phase" } },
        //        { "mtrngmode", new List<string> { "Forwarded", "Net", "NetBill" } }
        //    };

        //    try
        //    {
        //        // Validate project name (prjctname) for each row
        //        DataColumn projectNameColumn = parameters.Columns
        //            .Cast<DataColumn>()
        //            .FirstOrDefault(col => col.ColumnName.Equals("prjctname", StringComparison.OrdinalIgnoreCase));

        //        if (projectNameColumn != null)
        //        {
        //            foreach (DataRow row in parameters.Rows)
        //            {
        //                string projectName = row[projectNameColumn.ColumnName]?.ToString()?.Trim();
        //                string projectValidationResult = ProjectNameExists(projectName);
        //                if (projectValidationResult == "Invalid Project")
        //                {
        //                    validationErrors.Add($"Invalid Project Name '{projectName ?? "NULL"}' found. Please provide a valid project name.");
        //                }
        //            }
        //        }

        //        // Perform validation for columns as per validationRules
        //        foreach (var rule in validationRules)
        //        {
        //            string columnName = rule.Key;
        //            List<string> validValues = rule.Value;

        //            // Case-insensitive search for the column in the DataTable
        //            DataColumn column = parameters.Columns
        //                .Cast<DataColumn>()
        //                .FirstOrDefault(col => col.ColumnName.Equals(columnName, StringComparison.OrdinalIgnoreCase));

        //            if (column != null)
        //            {
        //                foreach (DataRow row in parameters.Rows)
        //                {
        //                    string columnValue = row[column.ColumnName]?.ToString()?.Trim();

        //                    // Check if the value is valid according to the list of valid values
        //                    if (!IsValidValue(columnValue, validValues))
        //                    {
        //                        validationErrors.Add($"Invalid value '{columnValue ?? "NULL"}' for column '{columnName}'. Valid values are: {string.Join(", ", validValues)}.");
        //                    }
        //                }
        //            }
        //        }

        //        // If any validation errors found, return the validation failure response
        //        if (validationErrors.Any())
        //        {
        //            response.Status = ResponseStatus.Failed;
        //            response.Message = "Validation Failed.";
        //            response.ErrorDescription = string.Join(" | ", validationErrors); // joining all errors with separator
        //            response.ErrorsDescription = validationErrors; // optional: full list separately if needed
        //            return response;
        //        }

        //        // Execute the SQL query if validation passes
        //        using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
        //        {
        //            response.Data = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(query, ToSqlParameters(parameters), false));
        //            if (!response.Data)
        //            {
        //                response.Message = ResponseStatus.Failed.ToString();
        //                response.Status = ResponseStatus.Failed;
        //            }
        //        }
        //    }
        //    catch (PostgresException ex)
        //    {
        //        response.Message = ResponseStatus.Failed.ToString();
        //        response.Status = ResponseStatus.Failed;
        //        response.ErrorDescription = ex.MessageText;

        //        if (Convert.ToInt16(ex.ErrorCode) == (int)ResponseStatus.Duplicate)
        //        {
        //            response.Message = ResponseStatus.Duplicate.ToString();
        //            response.Status = ResponseStatus.Duplicate;
        //        }
        //    }

        //    return response;
        //}



        //SAVE DATA IN ASSET TABLE -- previous
        public BooleanResponse SaveAssetsData(string query, DataTable parameters)
        {
            var response = new BooleanResponse();
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    response.Data = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(query, ToSqlParameters(parameters), false));
                    if (!response.Data)
                    {
                        response.Message = ResponseStatus.Failed.ToString();
                        response.Status = ResponseStatus.Failed;
                    }
                }
            }
            catch (PostgresException ex)
            {
                response.Message = ResponseStatus.Failed.ToString();
                response.Status = ResponseStatus.Failed;
                response.ErrorDescription = ex.MessageText;
                if (Convert.ToInt16(ex.ErrorCode) == ((Int16)ResponseStatus.Duplicate))
                {
                    response.Message = ResponseStatus.Duplicate.ToString();
                    response.Status = ResponseStatus.Duplicate;
                }

            }
            return response;
        }

        public int InsertBulkLogs(string fileName, string filePath, string actionName, string status, string remark, DateTime? startDate, DateTime? endDate, int tenantID, int userID)
        {
            int identity = -1;

            string sqlQuery = @"INSERT INTO BulkRequestLogs(FileName, FilePath, ActionName, Status, Remark, ImportStartDate, ImportEndDate, CreatedDate, CreatedBy) 
                                VALUES (@FileName, @FilePath, @ActionName, @Status, @Remark, @StartDate, @EndDate, @CreatedDate, @CreatedBy)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@FileName", fileName);
            parameters.Add("@FilePath", filePath);
            parameters.Add("@ActionName", actionName);
            parameters.Add("@Status", status);
            parameters.Add("@Remark", remark);
            parameters.Add<DateTime>("@StartDate", startDate);
            parameters.Add<DateTime>("@EndDate", endDate);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            return identity;
        }

        public int UpdateBulkdata(string fileName, string filePath, string actionName, string status, string remark, DateTime? startDate, DateTime? endDate, DateTime? createdDate, int tenantID, int userID)
        {
            int identity = -1;

            string sqlQuery = @"Update BulkRequestLogs SET Status = @Status, Remark = @Remark, ImportStartDate = @StartDate,
                                ImportEndDate = @EndDate WHERE FileName = @filename
                                AND FilePath = @FilePath AND ActionName = @ActionName AND CreatedDate = @CreatedDate";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@FileName", fileName);
            parameters.Add("@FilePath", filePath);
            parameters.Add("@ActionName", actionName);
            parameters.Add("@Status", status);
            parameters.Add("@Remark", remark);
            parameters.Add<DateTime>("@StartDate", startDate);
            parameters.Add<DateTime>("@EndDate", endDate);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add<DateTime>("@CreatedDate", createdDate);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            return identity;
        }

        public int UpdateImportFileStatus(string fileName, string filePath, string actionName, string status, string remark, DateTime? createdDate)
        {
            int identity = -1;

            string query = @"Update BulkRequestLogs SET Status = @Status, Remark = @Remark, ImportEndDate = @EndDate WHERE FileName = @filename
                                AND FilePath = @FilePath AND ActionName = @ActionName AND CreatedDate = @CreatedDate";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@FileName", fileName);
            parameters.Add("@FilePath", filePath);
            parameters.Add("@ActionName", actionName);
            parameters.Add("@Status", status);
            parameters.Add("@Remark", remark);
            parameters.Add<DateTime>("@EndDate", DateTime.Now);
            parameters.Add<DateTime>("@CreatedDate", createdDate);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(query, parameters, true));
            }

            return identity;
        }

        public void PostMeterCreation(int bulkUploadId, string status)
        {
            try
            {
                ParameterCollection spParameters = new ParameterCollection();
                spParameters.Add("@bulkid", bulkUploadId);
                spParameters.Add("@status", status);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteStoreProcedure("postmetercreation", spParameters);
                }
            }
            catch { }
        }



        public void PostModemCreation(int bulkUploadId, string status)
        {
            try
            {
                ParameterCollection spParameters = new ParameterCollection();
                spParameters.Add("@bulkid", bulkUploadId);
                spParameters.Add("@status", status);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteStoreProcedure("postmodemcreation", spParameters);
                }
            }
            catch { }
        }

        public async Task<List<object>> InsertbulkMeter(string query, string meters,string clientIp)
        {
            List<object> responseList = new List<object>();

            try
            {
                ParameterCollection spParameters = new ParameterCollection();
                spParameters.Add("meters_data", meters);
                spParameters.Add("clientIp", clientIp);

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    // Execute PostgreSQL function that returns TABLE(id, status, message)
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(query, spParameters);

                    // Convert DataTable to List<object>
                    if (dt != null && dt.Rows.Count > 0)
                    {
                        responseList = dt.AsEnumerable()
                            .Select(row => new
                            {
                                id = row["id"]?.ToString(),
                                status = row["status"]?.ToString(),
                                message = row["message"]?.ToString()
                            })
                            .Cast<object>()
                            .ToList();
                    }
                }
            }
            catch (Exception ex)
            {
                // optional: log error
                responseList.Add(new
                {
                    id = (string)null,
                    status = "failed",
                    message = ex.Message
                });
            }

            return responseList;
        }

        private ParameterCollection ToSqlParameters(DataTable parameter)
        {
            ParameterCollection parameters = new ParameterCollection();
            var columns = parameter.Columns.Cast<DataColumn>();
            foreach (var column in columns)
            {
                //Sandeep Check the empty value then set null
                parameters.Add($"@{column.ColumnName.ToLower()}", (!string.IsNullOrWhiteSpace(parameter.Rows[0][column].ToString()) ? parameter.Rows[0][column].ToString() : null) );
            }
            return parameters;
        }
    }
}
