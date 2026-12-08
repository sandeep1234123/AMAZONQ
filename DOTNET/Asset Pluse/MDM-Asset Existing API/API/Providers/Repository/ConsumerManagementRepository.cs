using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json.Linq;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
namespace Providers.Repository
{
    public class ConsumerManagementRepository : BaseApplicationRepository, IConsumerManagementRepository 
    {
        //public ConsumerManagementRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        //{

        //}
        //Added by Sandeep for use the Consumer Portal connection string

        public ConsumerManagementRepository(ConsumerStoreContext consumerStoreContext) : base(consumerStoreContext)
        {

        }

        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = $@"SELECT KNo FROM Consumer";
            string whereClause = string.Empty;
            DataTable dataTable = null;
            ParameterCollection parameters = new ParameterCollection();

            if (rangeRequest.Search?.Count > 0 && rangeRequest.Search.ContainsKey("consumerNumber"))
            {
                string consumerNumber = rangeRequest.Search["consumerNumber"].ToString();
                whereClause = $"KNo {DataLibraryHelper.CaseInsensitiveLike()} @KNo";
                parameters.Add("@KNo", $"%{consumerNumber}%");
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            query = PaginationQuery(query, "KNo", "asc", rangeRequest, parameters);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["KNo"].ColumnName = "consumerNumber";
            }

            return dataTable;
        }

        public string GetAddConsumer(string consumerNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string consumer = string.Empty;

            string query = $@"SELECT KNo FROM Consumer WHERE Lower(KNo) = Lower(@KNo)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@KNo", consumerNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                consumer = Convert.ToString(dataLibrary.ExecuteScalar(query, parameters));

                if (string.IsNullOrEmpty(consumer))
                {
                    Add(new Consumer { KNo = consumerNumber }, tenantID, userID);
                    consumer = consumerNumber;
                }
            }

            return consumer;
        }


        public string GetAddConsumer(MeterInstallation installationDetails, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string consumer = string.Empty;
            string consumerNumber = installationDetails.ConsumerNumber;

            string query = $@"SELECT KNo FROM Consumer WHERE Lower(KNo) = Lower(@KNo)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@KNo", consumerNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                consumer = Convert.ToString(dataLibrary.ExecuteScalar(query, parameters));

                if (string.IsNullOrEmpty(consumer))
                {
                    AddFromInstallation(installationDetails, tenantID, userID);
                    consumer = consumerNumber;
                }
            }

            return consumer;
        }

        public ConsumerMobileInfoDto GetConsumerMobileInfo(string consumerNumber)
        {
            string query = @"SELECT kno AS consumerNumber,mobile,source,jioconsumerstatus
                            FROM consumer WHERE LOWER(kno) = LOWER(@kno)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@kno", consumerNumber);

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable == null || dataTable.Rows.Count == 0)
                return null;

            DataRow row = dataTable.Rows[0];

            return new ConsumerMobileInfoDto
            {
                ConsumerNumber = Convert.ToString(row["consumerNumber"]),
                MobileNumber = Convert.ToString(row["mobile"]),
                IsAppRegistered = Convert
                    .ToString(row["source"])
                    ?.ToLower(),
                JioConsumerStatus = row["jioconsumerstatus"] != DBNull.Value
                                  && Convert.ToBoolean(row["jioconsumerstatus"])
            };
        }

        public ApiResponse UpdateConsumerMobileInfo(ConsumerMobileUpdateInfoDto request)
        {
            string message = string.Empty;
            if (!Regex.IsMatch(request.NewMobileNumber, "^[6-9][0-9]{9}$"))
            {
                return ApiResponse.Fail("INVALID_MOBILE", "Mobile number should be in 10 digits");
            }

            ConsumerMobileInfoDto consumer = GetConsumerMobileInfo(request.ConsumerNumber);

            if (consumer == null)
            {
                return ApiResponse.Fail("CONSUMER_NOT_FOUND", "Invalid consumer number");
            }

            if (!string.IsNullOrEmpty(consumer.IsAppRegistered) &&
                consumer.IsAppRegistered.Equals("Registration", StringComparison.OrdinalIgnoreCase))
            {
                return ApiResponse.Fail(
                    "UPDATE_NOT_ALLOWED",
                    "Mobile number already registered on mobile app / Jio consumer active");
            }

            if (consumer.JioConsumerStatus)
            {
                return ApiResponse.Fail(
                    "UPDATE_NOT_ALLOWED",
                    "Mobile number already registered on mobile app / Jio consumer active");
            }

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {

                    string checkQuery = @"SELECT * FROM consumer WHERE LOWER(kno) = LOWER(@kno) and mobile = @mobile";

                    ParameterCollection checkParams = new ParameterCollection();
                    checkParams.Add("@kno", request.ConsumerNumber);
                    checkParams.Add("@mobile", request.NewMobileNumber);

                    int existingCount = Convert.ToInt32(dataLibrary.ExecuteScalar(checkQuery, checkParams));

                    if (existingCount == 0)
                    {
                        // Update Consumer table
                        string updateQuery = @"UPDATE consumer SET mobile = @mobile
                                    WHERE LOWER(kno) = LOWER(@kno)";

                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@mobile", request.NewMobileNumber);
                        parameters.Add("@kno", request.ConsumerNumber);
                        dataLibrary.SQLExecuteNonQuery(updateQuery, parameters, true);


                        string auditQuery = @"
                        INSERT INTO consumer_mobile_update_audit
                        (consumer_number, old_mobile, new_mobile, reason)
                        VALUES
                        (@consumer_number, @old_mobile, @new_mobile, @reason)";

                        ParameterCollection auditParams = new ParameterCollection();
                        auditParams.Add("@consumer_number", request.ConsumerNumber);
                        auditParams.Add("@old_mobile", consumer.MobileNumber);
                        auditParams.Add("@new_mobile", request.NewMobileNumber);
                        auditParams.Add("@reason", request.Reason);

                        dataLibrary.SQLExecuteNonQuery(auditQuery, auditParams);

                        message = "Mobile number updated successfully";
                        return ApiResponse.Success(message);
                    }
                    else
                    {
                        message = "Same Mobile Number already exist";
                        return ApiResponse.Fail("409 Conflict", message);
                    }
                }
                catch (Exception ex)
                {
                    throw;
                }
            }
        }

        public BulkUpdateResponse BulkUpdateConsumerMobile(IFormFile file)
        {
            int success = 0, failure = 0;
            List<BulkResultRow> resultRows = new();

            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream);

            // Skip header
            string header = reader.ReadLine();

            while (!reader.EndOfStream)
            {
                string line = reader.ReadLine();

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var columns = ParseCsvLine(line);

                if (columns.Length < 3)
                {
                    failure++;
                    resultRows.Add(new BulkResultRow
                    {
                        Status = "FAILED",
                        FailureReason = "Invalid CSV format"
                    });
                    continue;
                }

                string consumerNumber = columns[0].Trim();
                string newMobile = columns[1].Trim();
                string reason = columns[2].Trim();

                if (string.IsNullOrEmpty(consumerNumber) ||
                    string.IsNullOrEmpty(newMobile) ||
                    string.IsNullOrEmpty(reason))
                {
                    failure++;
                    resultRows.Add(new BulkResultRow
                    {
                        ConsumerNumber = consumerNumber,
                        Status = "FAILED",
                        FailureReason = "Missing required data"
                    });
                    continue;
                }

                var request = new ConsumerMobileUpdateInfoDto
                {
                    ConsumerNumber = consumerNumber,
                    NewMobileNumber = newMobile,
                    Reason = reason
                };

                ApiResponse response;

                try
                {
                    response = UpdateConsumerMobileInfo(request);
                }
                catch
                {
                    response = ApiResponse.Fail("SYSTEM_ERROR", "Internal error");
                }

                if (response.IsSuccess)
                {
                    success++;
                    resultRows.Add(new BulkResultRow
                    {
                        ConsumerNumber = consumerNumber,
                        Status = "SUCCESS",
                        SuccessReason = response.Message

                    });
                }
                else
                {
                    failure++;
                    resultRows.Add(new BulkResultRow
                    {
                        ConsumerNumber = consumerNumber,
                        Status = "FAILED",
                        FailureReason = response.Message
                    });
                }
            }

            return new BulkUpdateResponse
            {
                TotalRecords = success + failure,
                SuccessCount = success,
                FailureCount = failure,
                ResultFilePath = GenerateResultCsv(resultRows)
            };
        }

        private string[] ParseCsvLine(string line)
        {
            var values = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"'); // Escaped quote
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    values.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }

            values.Add(current.ToString());
            return values.ToArray();
        }



        private string GenerateResultCsv(List<BulkResultRow> rows)
        {
            string fileName = $"BulkMobileUpdateResult_{DateTime.Now:yyyyMMddHHmmss}.csv";
            string filePath = Path.Combine("BulkResults", fileName);

            Directory.CreateDirectory("BulkResults");

            using (var writer = new StreamWriter(filePath))
            {
                writer.WriteLine("ConsumerNumber,Status,FailureReason");

                foreach (var row in rows)
                {
                    writer.WriteLine($"{row.ConsumerNumber},{row.Status},{row.FailureReason}");
                }
            }

            return filePath;
        }


        public DataTable Get(
                RangeRequest rangeRequest,
                bool isCountRequired,
                int tenantID,
                int userID,
                bool isDebuggingEnabled = false)
        {
            string query;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = @"
                    SELECT
                        audit_id        AS AuditId,
                        consumer_number AS ConsumerNumber,
                        old_mobile      AS OldMobile,
                        new_mobile      AS NewMobile,
                        reason          AS Reason,
                        updated_at      AS UpdatedAt
                    FROM consumer_mobile_update_audit
                ";

            string selectQueryForCount = @"
                    SELECT COUNT(1)
                    FROM consumer_mobile_update_audit
                ";

            query = isCountRequired ? selectQueryForCount : selectQueryForList;

            List<string> whereConditions = new List<string>();

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("fromDate"))
                {
                    DateTime fromDate = Convert.ToDateTime(rangeRequest.Filters["fromDate"]);
                    whereConditions.Add("updated_at >= @FromDate");
                    parameters.Add("@FromDate", fromDate);
                }

                if (rangeRequest.Filters.ContainsKey("toDate"))
                {
                    DateTime toDate = Convert.ToDateTime(rangeRequest.Filters["toDate"]);
                    whereConditions.Add("updated_at <= @ToDate");
                    parameters.Add("@ToDate", toDate);
                }
            }

            if (rangeRequest.Search?.Count > 0 &&
                rangeRequest.Search.TryGetValue("consumerNumber", out string consumerNumber))
            {
                whereConditions.Add(
                    $"consumer_number {DataLibraryHelper.CaseInsensitiveLike()} @ConsumerNumber");
                parameters.Add("@ConsumerNumber", $"%{consumerNumber}%");
            }

            if (whereConditions.Any())
            {
                query += " WHERE " + string.Join(" AND ", whereConditions);
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(
                    query,
                    "updated_at",
                    "desc",
                    rangeRequest,
                    parameters);
            }

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dataTable;
        }

        //InitialMasterSync - fetch id from kno 
        private int FetchidfromApplicationId(string applicationId)
        {
            int identity = -1;
            string sqlQuery = @"select id from public.consumer WHERE kno = @applicationId ";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@applicationId", applicationId);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                return identity = Convert.ToInt32(dataLibrary.ExecuteScalar(sqlQuery, parameters));
            }
        }
        //TODO: First Adapter to call
        public void UpdateKnoConsumer(InitialMasterSync initialMasterDetails, string applicationId, int tenantID, int userID)
        {
            //fetch the consumerno with id
            int id = FetchidfromApplicationId(applicationId);

            int identity = -1;
            string sqlQuery = @"UPDATE public.consumer SET kno = @kno WHERE id = @id ";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@kno", initialMasterDetails.AccountId);
            parameters.Add("@id", id);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }
        }

        public async Task UpdateKnoConsumerAsync(InitialMasterSync initialMasterDetails, string applicationId, int tenantID, int userID)
        {
            //fetch the consumerno with id
            int id = FetchidfromApplicationId(applicationId);

            int identity = -1;
            string sqlQuery = @"UPDATE public.consumer SET kno = @kno WHERE id = @id ";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@kno", initialMasterDetails.AccountId);
            parameters.Add("@id", id);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                object result = await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
                identity = Convert.ToInt32(identity);
            }
        }
        public int UpdateConsumer(InitialMasterSync initialMasterDetails, int tenantID, int userID)
        {
            int identity = -1;

            try
            {
                bool canUpdateEmail = true;

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
                {
                    // 1. Check if email already exists for another consumer
                    if (!string.IsNullOrEmpty(initialMasterDetails.Email))
                    {
                        string checkEmailQuery = @"SELECT COUNT(*) 
                                           FROM consumer 
                                           WHERE email = @email 
                                             AND kno <> @accountId";

                        ParameterCollection checkParams = new ParameterCollection();
                        checkParams.Add("@email", initialMasterDetails.Email);
                        checkParams.Add("@accountId", initialMasterDetails.AccountId);

                        int existingEmailCount = Convert.ToInt32(
                            dataLibrary.ExecuteScalar(checkEmailQuery, checkParams)
                        );

                        if (existingEmailCount > 0)
                        {
                            // Email already exists ? do not update email
                            canUpdateEmail = false;
                        }
                    }

                    // 2. Build UPDATE query
                    string query;
                    if (canUpdateEmail)
                    {
                        query = @"UPDATE consumer 
                          SET consumername = @consumername,
                              email = @email,
                              mobile = @mobilenumber,
                              adds = @adds,
                              pincode = @pincode
                          WHERE kno = @accountId";
                    }
                    else
                    {
                        query = @"UPDATE consumer 
                          SET consumername = @consumername,
                              mobile = @mobilenumber,
                              adds = @adds,
                              pincode = @pincode
                          WHERE kno = @accountId";
                    }

                    // 3. Add parameters
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@consumername", initialMasterDetails.ConsumerName);
                    if (canUpdateEmail)
                        parameters.Add("@email", initialMasterDetails.Email);
                    parameters.Add("@mobilenumber", initialMasterDetails.MobileNumber.ToString());
                    parameters.Add("@adds", $"{initialMasterDetails.Address1} {initialMasterDetails.Address2} {initialMasterDetails.Address3}");
                    parameters.Add("@pincode", initialMasterDetails.Postcode.ToString());
                    parameters.Add("@accountId", initialMasterDetails.AccountId);

                    // 4. Execute update
                    identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(query, parameters, true));
                }
            }
            catch (Exception ex)
            {
                // Log the error
                // logger.LogError(ex, "Error updating consumer record.");

                identity = -1; // or any code to indicate failure
            }

            return identity;
        }

        public async Task<int> UpdateConsumerAsync(InitialMasterSync initialMasterDetails, int tenantID, int userID)
        {
            int identity = -1;

            try
            {
                bool canUpdateEmail = true;

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
                {
                    // 1. Check if email already exists for another consumer
                    if (!string.IsNullOrEmpty(initialMasterDetails.Email))
                    {
                        string checkEmailQuery = @"SELECT COUNT(*) 
                                           FROM consumer 
                                           WHERE email = @email 
                                             AND kno <> @accountId";

                        ParameterCollection checkParams = new ParameterCollection();
                        checkParams.Add("@email", initialMasterDetails.Email);
                        checkParams.Add("@accountId", initialMasterDetails.AccountId);

                        int existingEmailCount = Convert.ToInt32(
                            dataLibrary.ExecuteScalar(checkEmailQuery, checkParams)
                        );

                        if (existingEmailCount > 0)
                        {
                            // Email already exists ? do not update email
                            canUpdateEmail = false;
                        }
                    }

                    // 2. Build UPDATE query
                    string query;
                    if (canUpdateEmail)
                    {
                        query = @"UPDATE consumer 
                          SET consumername = @consumername,
                              email = @email,
                              mobile = @mobilenumber,
                              adds = @adds,
                              pincode = @pincode
                          WHERE kno = @accountId";
                    }
                    else
                    {
                        query = @"UPDATE consumer 
                          SET consumername = @consumername,
                              mobile = @mobilenumber,
                              adds = @adds,
                              pincode = @pincode
                          WHERE kno = @accountId";
                    }

                    // 3. Add parameters
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@consumername", initialMasterDetails.ConsumerName);
                    if (canUpdateEmail)
                        parameters.Add("@email", initialMasterDetails.Email);
                    parameters.Add("@mobilenumber", initialMasterDetails.MobileNumber.ToString());
                    parameters.Add("@adds", $"{initialMasterDetails.Address1} {initialMasterDetails.Address2} {initialMasterDetails.Address3}");
                    parameters.Add("@pincode", initialMasterDetails.Postcode.ToString());
                    parameters.Add("@accountId", initialMasterDetails.AccountId);

                    // 4. Execute update
                    object result = await dataLibrary.SQLExecuteNonQueryAsync(query, parameters, true);
                    identity = Convert.ToInt32(result);
                }
            }
            catch (Exception ex)
            {
                // Log the error
                // logger.LogError(ex, "Error updating consumer record.");

                identity = -1; // or any code to indicate failure
            }

            return identity;
        }

        public int UpdateConsumerRJ(InitialMasterSync_RJ initialMasterDetails, int tenantID, int userID)
        {
            int identity = -1;

            try
            {
                bool canUpdateEmail = true;

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
                {
                    // 1. Check if email already exists for another consumer
                    if (!string.IsNullOrEmpty(initialMasterDetails.EmailID))
                    {
                        string checkEmailQuery = @"SELECT COUNT(*) 
                                           FROM consumer 
                                           WHERE email = @email 
                                             AND kno <> @accountId";

                        ParameterCollection checkParams = new ParameterCollection();
                        checkParams.Add("@email", initialMasterDetails.EmailID);
                        checkParams.Add("@accountId", initialMasterDetails.KNO.ToString());

                        int existingEmailCount = Convert.ToInt32(
                            dataLibrary.ExecuteScalar(checkEmailQuery, checkParams)
                        );

                        if (existingEmailCount > 0)
                        {
                            // Email already exists ? do not update email
                            canUpdateEmail = false;
                        }
                    }

                    // 2. Build UPDATE query
                    string query;
                    if (canUpdateEmail)
                    {
                        query = @"UPDATE consumer 
                          SET consumername = @consumername,
                              email = @email,
                              mobile = @mobilenumber,
                              adds = @adds
                          WHERE kno = @accountId";
                    }
                    else
                    {
                        query = @"UPDATE consumer 
                          SET consumername = @consumername,
                              mobile = @mobilenumber,
                              adds = @adds
                          WHERE kno = @accountId";
                    }

                    // 3. Add parameters
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@consumername", initialMasterDetails.Name);
                    if (canUpdateEmail)
                        parameters.Add("@email", initialMasterDetails.EmailID);
                    parameters.Add("@mobilenumber", initialMasterDetails.MobileNo.ToString());
                    parameters.Add("@adds", initialMasterDetails.Address);
                    //parameters.Add("@adds", $"{initialMasterDetails.Address} {initialMasterDetails.Address2} {initialMasterDetails.Address3}");
                    //parameters.Add("@pincode", initialMasterDetails.Postcode.ToString());
                    parameters.Add("@accountId", initialMasterDetails.KNO.ToString());

                    // 4. Execute update
                    identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(query, parameters, true));
                }
            }
            catch (Exception ex)
            {
                // Log the error
                // logger.LogError(ex, "Error updating consumer record.");

                identity = -1; // or any code to indicate failure
            }

            return identity;
        }

        public string Add(Consumer consumerDetails, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO Consumer(KNo, ConsumerName, DOB, Gender, Email, Mobile, Adds, City, District, State, PinCode, CreatedDate, CreatedBy) 
                                VALUES(@KNo, @ConsumerName, @DOB, @Gender, @Email, @Mobile, @Adds, @City, @District, @State, @PinCode, @CreatedDate, @CreatedBy)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@KNo", consumerDetails.KNo);
            parameters.Add("@ConsumerName", consumerDetails.ConsumerName);
            parameters.Add("@DOB", consumerDetails.DOB);
            parameters.Add("@Gender", consumerDetails.Gender);
            parameters.Add("@Email", consumerDetails.EmailId);
            parameters.Add("@Mobile", consumerDetails.Mobile);
            parameters.Add("@Adds", consumerDetails.Address);
            parameters.Add("@City", consumerDetails.City);
            parameters.Add("@District", consumerDetails.District);
            parameters.Add("@State", consumerDetails.State);
            parameters.Add("@PinCode", consumerDetails.PinCode);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            return identity.ToString();
        }

        public string AddFromInstallation(MeterInstallation installationDetails, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO Consumer(KNo, ConsumerName, DOB, Gender, Email, Mobile, Adds, City, District, State, PinCode, CreatedDate, CreatedBy, mobileNumberKyc) 
                                VALUES(@KNo, @ConsumerName, @DOB, @Gender, @Email, @Mobile, @Adds, @City, @District, @State, @PinCode, @CreatedDate, @CreatedBy, @mobileNumberKyc)";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@KNo", installationDetails.ConsumerNumber);
            parameters.Add("@ConsumerName", installationDetails.ConsumerName);

            parameters.Add("@DOB", DBNull.Value);
            parameters.Add("@Gender", DBNull.Value);
            parameters.Add("@Email", DBNull.Value);

            var extensionObj = JObject.Parse(installationDetails.Extension);
            var mobileNumberKyc = extensionObj.Properties()
                .FirstOrDefault(p => string.Equals(p.Name, "mobileNumberKyc", StringComparison.OrdinalIgnoreCase))
                ?.Value?.ToString();

            parameters.Add("@Mobile", mobileNumberKyc?.Replace("+91", "").Trim());
            parameters.Add("@Adds", DBNull.Value);
            parameters.Add("@City", DBNull.Value);
            parameters.Add("@District", DBNull.Value);
            parameters.Add("@State", DBNull.Value);
            parameters.Add("@PinCode", DBNull.Value);

            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add("@mobileNumberKyc", mobileNumberKyc);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            return identity.ToString();
        }
        public string ConsumerCallService(string accountID, string meternumber)
        {
            int identity = -1;
            string sqlQuery = @"";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@accountid", accountID);
            parameters.Add("@meternumber", meternumber);


            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            return identity.ToString();
        }

        public async Task UpdateConsumerAsync(Consumer consumer)
        {
            int id = FetchidfromApplicationId(consumer.KNo);

            if (id == -1)
                throw new Exception($"Consumer not found for ApplicationId: {consumer.KNo}");

            string sqlQuery = @"
               UPDATE public.consumer
               SET 
                    consumername = @consumerName,
                    mobile = @mobile,
                    email = @emailId,
                    adds = @address
               WHERE kno = @kno ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@kno", consumer.KNo);
            parameters.Add("@consumerName", consumer.ConsumerName);
            parameters.Add("@mobile", consumer.Mobile);
            parameters.Add("@emailId", consumer.EmailId);
            parameters.Add("@address", consumer.Address);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
            }
        }

        public async Task<bool> UpdateConsumerAsync(ConsumerParameter consumer)
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    // ?? 1. Check existence
                    string checkQuery = "SELECT COUNT(1) FROM public.consumer WHERE kno = @kno";

                    ParameterCollection checkParams = new ParameterCollection();
                    checkParams.Add("@kno", consumer.Kno);

                    int exists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkQuery, checkParams));

                    if (exists > 0)
                    {
                        // ?? 2. UPDATE
                        string updateQuery = @"
                    UPDATE public.consumer
                    SET 
                        consumername = @consumername,
                        dob = @dob,
                        gender = @gender,
                        email = @email,
                        mobile = @mobile,
                        adds = @adds,
                        city = @city,
                        district = @district,
                        state = @state,
                        pincode = @pincode,
                        source = @source,
                        lastsynctimestamp = NOW(),
                        requiredsync = false
                    WHERE kno = @kno";

                        ParameterCollection updateParams = new ParameterCollection();
                        AddParameters(updateParams, consumer);

                        int rows = (int)dataLibrary.SQLExecuteNonQuery(updateQuery, updateParams, false);

                        return rows > 0;
                    }
                    else
                    {
                        // ?? 3. INSERT
                        string insertQuery = @"
                    INSERT INTO public.consumer
                    (kno, consumername, dob, gender, email, mobile, adds, city, district, state, pincode, source, createddate)
                    VALUES
                    (@kno, @consumername, @dob, @gender, @email, @mobile, @adds, @city, @district, @state, @pincode, @source, @createddate)";

                        ParameterCollection insertParams = new ParameterCollection();
                        AddParameters(insertParams, consumer);
                        insertParams.Add<DateTime>("@createddate", DateTime.Now);

                        int rows = (int)dataLibrary.SQLExecuteNonQuery(insertQuery, insertParams, true);

                        return rows > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }
        public async Task<bool> UpsertAsync(ConsumerParameter consumer)
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                   
                    string checkQuery = "SELECT COUNT(1) FROM public.consumer WHERE kno = @kno";

                    ParameterCollection checkParams = new ParameterCollection();
                    checkParams.Add("@kno", consumer.Kno);

                    int exists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkQuery, checkParams));

                    if (exists > 0)
                    {
                     
                        string updateQuery = @"
                                              UPDATE public.consumer
                        SET 
                            consumername = COALESCE(@consumername, consumername),
                            dob = COALESCE(@dob, dob),
                            gender = COALESCE(@gender, gender),
                            email = COALESCE(@email, email),
                            mobile = COALESCE(@mobile, mobile),
                            adds = COALESCE(@adds, adds),
                            city = COALESCE(@city, city),
                            district = COALESCE(@district, district),
                            state = COALESCE(@state, state),
                            pincode = COALESCE(@pincode, pincode),
                        
                            source = CASE 
                                        WHEN @source IS NULL OR @source = '' THEN source
                                        WHEN source IS NULL OR source = '' THEN @source
                                        ELSE source || ',' || @source
                                     END,
                        
                            lastsynctimestamp = NOW(),
                            requiredsync = false
                        WHERE kno = @kno;";
                        ParameterCollection updateParams = new ParameterCollection();
                        AddParameters(updateParams, consumer);
                        int rows = (int)dataLibrary.SQLExecuteNonQuery(updateQuery, updateParams, false);
                        return rows > 0;
                    }
                    else
                    {
                        //  3. INSERT
                        string insertQuery = @"
                    INSERT INTO public.consumer
                    (kno, consumername, dob, gender, email, mobile, adds, city, district, state, pincode, source, createddate)
                    VALUES
                    (@kno, @consumername, @dob, @gender, @email, @mobile, @adds, @city, @district, @state, @pincode, @source, @createddate)";

                        ParameterCollection insertParams = new ParameterCollection();
                        AddParameters(insertParams, consumer);
                        insertParams.Add<DateTime>("@createddate", DateTime.Now);

                        int rows = (int)dataLibrary.SQLExecuteNonQuery(insertQuery, insertParams, true);
                        return rows > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UpsertAsync(ConsumerknoParameter consumer)
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    // 1. Check existence
                    string checkQuery = "SELECT COUNT(1) FROM public.consumer WHERE kno = @kno";

                    ParameterCollection checkParams = new ParameterCollection();
                    checkParams.Add("@kno", consumer.ConsumerNo);

                    int exists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkQuery, checkParams));

                    if (exists > 0)
                    {
                        string updateQuery = @"UPDATE public.consumer
                                                SET 
                                                    kno = COALESCE(@consumerno, kno),                           
                                                    source = CASE 
                                                                WHEN @source IS NULL OR @source = '' THEN source
                                                                WHEN source IS NULL OR source = '' THEN @source
                                                                ELSE source || ',' || @source
                                                             END
                                                WHERE kno = @kno";
                        ParameterCollection updateParams = new ParameterCollection();
                        updateParams.Add("@consumerno", consumer.Kno);
                        updateParams.Add("@source", consumer.Source);
                        updateParams.Add("@kno", consumer.ConsumerNo); 
                        int rows = (int)dataLibrary.SQLExecuteNonQuery(updateQuery, updateParams, false);                                           
                        //application id =consumer.ConsumerNo
                        //meterno =co
                        //consumerno and accno == consumer.Kno
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in UpsertAsync: {ex.Message}");
                return false;
            }
        }

        private void AddParameters(ParameterCollection parameters, ConsumerParameter consumer)
        {
            parameters.Add("@kno", consumer.Kno);
            parameters.Add("@consumername", (object?)consumer.ConsumerName ?? DBNull.Value);
            parameters.Add("@dob", (object?)consumer.Dob ?? DBNull.Value);
            parameters.Add("@gender", (object?)consumer.Gender ?? DBNull.Value);
            parameters.Add("@email", (object?)consumer.Email ?? DBNull.Value);
            parameters.Add("@mobile", (object?)consumer.Mobile ?? DBNull.Value);
            parameters.Add("@adds", (object?)consumer.Adds ?? DBNull.Value);
            parameters.Add("@city", (object?)consumer.City ?? DBNull.Value);
            parameters.Add("@district", (object?)consumer.District ?? DBNull.Value);
            parameters.Add("@state", (object?)consumer.State ?? DBNull.Value);
            parameters.Add("@pincode", (object?)consumer.Pincode ?? DBNull.Value);
            parameters.Add("@source", (object?)consumer.Source ?? DBNull.Value);
        }
    }
    }