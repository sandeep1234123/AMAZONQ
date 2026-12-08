using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.Integration;
using Providers;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Providers.Repository
{
    public class SapRequestRepository : BaseApplicationRepository, ISapRequestRepository
    {
        public SapRequestRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = @"
        SELECT
            id,
            messageid,
            utilitycode,
            requesttype,
            BPNumber,
            requestpayload::text AS requestpayload,
            responsepayload::text AS responsepayload,
            syncrequired,
            syncattempts,
            lastsync_date,
            status,
            sapsuccess,
            saperrorcode,
            saperrormessage,
            isedited,
            createdby,
            createdon,
            modifiedby,
            modifiedon,
            mtrno,pkgname
        FROM saprequest
    ";

            string selectQueryForCount = "SELECT COUNT(1) FROM saprequest";

            query = isCountRequired ? selectQueryForCount : selectQueryForList;

            string whereClause = "1 = 1";

            #region Filters (Date Range)

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom =
                        Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);

                    whereClause += " AND createdon >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo =
                        Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);

                    whereClause += " AND createdon < @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            #endregion

            #region Search

            if (rangeRequest.Search?.Count > 0)
            {
                // Search by Meter Number
                if (rangeRequest.Search != null &&
                    rangeRequest.Search.TryGetValue("meterNumber", out var meterObj) &&
                    !string.IsNullOrWhiteSpace(meterObj?.ToString()))
                {
                    string meterNo = meterObj.ToString().Trim();

                    whereClause += " AND mtrno ILIKE @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNo}%");
                }

                // Search by BPNumber
                if (rangeRequest.Search.ContainsKey("BPNumber"))
                {
                    string messageId = rangeRequest.Search["BPNumber"].ToString();
                    whereClause += $" AND BPNumber {DataLibraryHelper.CaseInsensitiveLike()} @BPNumber";
                    parameters.Add("@BPNumber", $"%{messageId}%");
                }
            }

            #endregion

            query += $" WHERE {whereClause}";

            #region Pagination

            if (!isCountRequired)
            {
                query = PaginationQuery(
                    query,
                    "createdon",
                    "desc",
                    rangeRequest,
                    parameters);
            }

            #endregion

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dataTable;
        }


        public DataSet Get(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();
            DataTable dtSapRequest = null;

            string query = @"
            SELECT
            id,
            messageid,
            utilitycode,
            requesttype,
            BPNumber,
            requestpayload::text AS requestpayload,
            responsepayload::text AS responsepayload,
            syncrequired,
            syncattempts,
            lastsync_date,
            status,
            sapsuccess,
            saperrorcode,
            saperrormessage,
            isedited,
            createdby,
            createdon,
            modifiedby,
            modifiedon,
            mtrno,
            pkgname
            FROM saprequest
            WHERE mtrno = @MtrNo
            ORDER BY createdon DESC
            ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtSapRequest = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtSapRequest != null)
            {
                dtSapRequest.TableName = "SapRequest";
                dataset.Tables.Add(dtSapRequest);
            }

            return dataset;
        }


        public DataTable GetSapRequestsByAppIds(List<string> BPNumber)
        {
            string query = @"
                SELECT DISTINCT ON (BPNumber)
                id,
                messageid,
                BPNumber,
                requesttype,
                requestpayload::text AS requestpayload
                FROM public.saprequest
                WHERE BPNumber = ANY(@BPNumber)
                ORDER BY BPNumber, createdon DESC;
            ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@BPNumber", BPNumber.ToArray());

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                return dataLibrary.SQLGetDataTable(query, parameters);
            }
        }
        public bool Update(SapRequest sapRequestDetails, int tenantID, int userID)
        {
            string sqlQuery = @"
            UPDATE saprequest
            SET 
            messageid = @MessageId,
            utilitycode = @UtilityCode,
            requesttype = @RequestType,
            requestpayload = CAST(@RequestPayload AS jsonb),
            syncrequired = @SyncRequired,
            status = @Status,
            isedited = @IsEdited,
            pkgname = @PackageName,
            modifiedby = @ModifiedBy,
            modifiedon = @ModifiedOn
            WHERE id = @Id;
            ";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@Id", sapRequestDetails.Id);
            parameters.Add("@MessageId", sapRequestDetails.MessageId);
            parameters.Add("@UtilityCode", sapRequestDetails.UtilityCode);
            parameters.Add("@RequestType", sapRequestDetails.RequestType);
            parameters.Add("@RequestPayload", sapRequestDetails.RequestPayload);
            parameters.Add("@SyncRequired", sapRequestDetails.SyncRequired);
            parameters.Add("@Status", sapRequestDetails.Status);
            parameters.Add("@IsEdited", true);
            parameters.Add("@PackageName", sapRequestDetails.PackageName);
            parameters.Add("@ModifiedBy", userID.ToString());
            parameters.Add("@ModifiedOn", DateTime.Now);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                object result = dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);

                int rowsAffected = result != null ? Convert.ToInt32(result) : 0;

                return rowsAffected > 0;
            }
        }

        public void UpdateSapRequestStatus(string bpNumber, string messageId, string status, bool sapSuccess, string httpStatus, string errorMessage)
        {
            string query = @"
            UPDATE public.saprequest
            SET status = @Status,
                sapsuccess = @SapSuccess,
                saperrorcode = @HttpStatus,
                saperrormessage = @ErrorMessage,
                syncattempts = COALESCE(syncattempts,0) + 1,
                lastsync_date = NOW()
            WHERE bpnumber = @BPNumber
              AND messageid = @MessageId;
            ";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@Status", status);
            parameters.Add("@SapSuccess", sapSuccess);
            parameters.Add("@HttpStatus", httpStatus);
            parameters.Add("@ErrorMessage", errorMessage);
            parameters.Add("@BPNumber", bpNumber);
            parameters.Add("@MessageId", messageId);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(query, parameters);
            }
        }

        public void UpdateMeterInstallationSyncStatus(
    string bpNumber,
    bool isSuccess,
    string remarks,
    string meterNumber = null)
        {
            string query;

            if (isSuccess)
            {
                query = @"
        UPDATE public.meterinstallation
        SET syncrequired = false,
            syncdate = NOW(),
            syncremarks = NULL,
            lastattemptsyncdatetime = NULL
        WHERE bpnumber = @BPNumber;
        ";
            }
            else
            {
                query = @"
        UPDATE public.meterinstallation
        SET lastattemptsyncdatetime = NOW(),
            syncremarks = @Remarks,
            syncdate = NULL,
            syncattemptcount = COALESCE(syncattemptcount,0) + 1
        WHERE bpnumber = @BPNumber;
        ";
            }

            //ParameterCollection parameters = new ParameterCollection();
            //parameters.Add("@BPNumber", bpNumber);
            //parameters.Add("@Remarks", remarks);

            //using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            //{
            //    int rowsAffected = dataLibrary.SQLExecuteNonQuery(query, parameters);

            //    // Insert into MeterStatus if success
            //    if (rowsAffected > 0 && isSuccess && !string.IsNullOrEmpty(meterNumber))
            //    {
            //        string insertQuery = @"
            //INSERT INTO public.meterstatus
            //(mtrno, mtrstatus, rmks, createddate)
            //VALUES(@MeterNo, @MtrStatus, @Remarks, NOW());
            //";

            //        parameters.Add("@MeterNo", meterNumber);
            //        parameters.Add("@MtrStatus", "Provision");
            //        parameters.Add("@Remarks", "Provision");

            //        dataLibrary.SQLExecuteNonQuery(insertQuery, parameters);
            //    }
            //}
        }
        public SapDbConfiguration GetSapConfiguration(string configKey)
        {
            string query = @"
            SELECT configkey, url, requesttype, timeoutinsecs,
            retrycount, retrydelayinsecs, vendorcode, overrunprotectioninmins
            FROM public.sapconfig
            WHERE configkey = @configKey
            LIMIT 1";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@configKey", configKey);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                DataTable dt = dataLibrary.SQLGetDataTable(query, parameters);

                if (dt == null || dt.Rows.Count == 0)
                    return null;

                DataRow row = dt.Rows[0];

                return new SapDbConfiguration
                {
                    ConfigKey = row["configkey"]?.ToString(),
                    Url = row["url"]?.ToString(),
                    RequestType = row["requesttype"]?.ToString(),
                    TimeOutInSecs = Convert.ToInt32(row["timeoutinsecs"]),
                    RetryCount = Convert.ToInt32(row["retrycount"]),
                    RetryDelayInSecs = Convert.ToInt32(row["retrydelayinsecs"]),
                    VendorCode = row["vendorcode"]?.ToString(),
                    OverrunProtectionInMins = Convert.ToInt32(row["overrunprotectioninmins"])
                };
            }
        }

        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = @"
            SELECT 
            id, 
            messageid, 
            utilitycode, 
            requesttype, 
            BPNumber, 
            requestpayload::text AS requestpayload, 
            responsepayload::text AS responsepayload, 
            syncrequired, 
            syncattempts, 
            lastsync_date, 
            status, 
            sapsuccess, 
            saperrorcode, 
            saperrormessage, 
            isedited, 
            createdby, 
            createdon, 
            modifiedby, 
            modifiedon, 
            mtrno,
            pkgname
            FROM saprequest
            WHERE 1 = 1
            ";

            ParameterCollection parameters = new ParameterCollection();

            // by mtrno
            if (rangeRequest.Search != null &&
                rangeRequest.Search.ContainsKey("meterNumber") &&
                !string.IsNullOrWhiteSpace(rangeRequest.Search["meterNumber"]?.ToString()))
            {
                string meterNumber = rangeRequest.Search["meterNumber"].ToString();

                query += $" AND mtrno {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                parameters.Add("@MtrNo", $"%{meterNumber}%");
            }

            // Optional ordering
            query += " ORDER BY createdon DESC";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                return dataLibrary.SQLGetDataTable(query, parameters);
            }
        }


    }
}
