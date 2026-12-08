using Dapper;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Npgsql;
using Providers;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class MCORepository : BaseApplicationRepository, IMCORepository
    {
        private readonly ICommonRepository _commonRepository;

        public MCORepository(AssetStoreContext assetStoreContext, ICommonRepository commonRepository) : base(assetStoreContext)
        {
            _commonRepository=commonRepository;
        }
        public MCOCountResponse GetMCOCounts()
        {
            int initialMasterCount = 0;
            int meterInstallationCount = 0;

            string initialMasterQuery = "SELECT COUNT(1) AS TotalCount FROM initialmastersync";
            string meterInstallationQuery = "SELECT COUNT(1) AS TotalCount FROM meterinstallation";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                // ?? InitialMaster count
                DataTable dtInitialMaster = dataLibrary.SQLGetDataTable(
                    initialMasterQuery,
                    new ParameterCollection()
                );

                if (dtInitialMaster != null && dtInitialMaster.Rows.Count > 0)
                {
                    initialMasterCount = Convert.ToInt32(dtInitialMaster.Rows[0]["TotalCount"]);
                }

                // ?? MeterInstallation count
                DataTable dtMeterInstallation = dataLibrary.SQLGetDataTable(
                    meterInstallationQuery,
                    new ParameterCollection()
                );

                if (dtMeterInstallation != null && dtMeterInstallation.Rows.Count > 0)
                {
                    meterInstallationCount = Convert.ToInt32(dtMeterInstallation.Rows[0]["TotalCount"]);
                }
            }

            return new MCOCountResponse
            {
                InitialMasterCount = initialMasterCount,
                MeterInstallationCount = meterInstallationCount
            };
        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

            List<int> officeHierarchyIds = result.hierarchyIds;
            string networkHierarchy = result.networkHierarchy;

            string query;
            string whereClause = " im.syncrequired = true AND im.syncremarks = 'Meter Installation' ";

            ParameterCollection parameters = new ParameterCollection();

            string baseSelect = @"SELECT accountid,netMetering,ratingofmeter,meterreplacementdate,finalreadkw,finalreadkva,
                                meterBodySealNumber01,meterBoxSealNumber01,meterchambersealNumber, meterManufacturerSealNumber,
                                nicSealNo, meterTpSealNo, meterBodySealNumber02,meterBoxSealNumber02,im.CreatedDate
                                FROM initialmaster im inner join public.meterinstallation mi on im.newmeterserialno=mi.mtrno";

            
            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    whereClause += " AND im.CreatedDate >= @StartDate";
                    parameters.Add("@StartDate",Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]));
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    whereClause += " AND im.CreatedDate < @EndDate";
                    parameters.Add("@EndDate",Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]));
                }
            }

            
            if (rangeRequest.Search?.Count > 0 &&
                rangeRequest.Search.ContainsKey("accountid"))
            {
                whereClause += $" AND accountid {DataLibraryHelper.CaseInsensitiveLike()} @AccountId";
                parameters.Add("@AccountId", $"%{rangeRequest.Search["accountid"]}%");
            }


            if (officeHierarchyIds != null && officeHierarchyIds.Count > 0)
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                    whereClause += " AND ";

                whereClause += " mi.ofclhrchy = ANY (@officeHierarchyIds)";
                parameters.Add("@officeHierarchyIds", officeHierarchyIds);
            }

            if (!string.IsNullOrEmpty(networkHierarchy))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                    whereClause += " AND ";

                whereClause += $" mi.nwdvccode {DataLibraryHelper.CaseInsensitiveLike()} @networkHierarchy";
                parameters.Add("@networkHierarchy", $"%{networkHierarchy}%");
            }



            // ?? COUNT (last 500 only)
            if (isCountRequired)
            {
                query = $@"SELECT COUNT(1) FROM ({baseSelect} WHERE {whereClause} ORDER BY CreatedDate DESC LIMIT 500) t";
            }
            else
            {
                // ?? DATA QUERY (pagination on last 500)
                query = $@"SELECT * FROM ({baseSelect} WHERE {whereClause} ORDER BY CreatedDate DESC LIMIT 500) t";

                query = PaginationQuery(query,"CreatedDate","desc", rangeRequest,parameters);
            }

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["accountid"].ColumnName = "AccountId";
                dataTable.Columns["netMetering"].ColumnName = "NetMetering";
                dataTable.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
                dataTable.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
                dataTable.Columns["finalreadkw"].ColumnName = "FinalReadKW";
                dataTable.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }
        public DataTable GetMCO(RangeRequest rangeRequest,bool isCountRequired,int tenantID,int userID,bool isDebuggingEnabled = false)
        {
            string query;

            string whereClause = "mi.syncrequired = false AND mi.syncattemptcount > 1";

            ParameterCollection parameters = new ParameterCollection();

            string baseSelect = @"
        SELECT
            consumno ,
            mtrno AS  ""meterNumber"",
            lastattemptsyncdatetime,
            syncremarks,         
            CAST(syncrequired AS VARCHAR) AS syncrequired,
            createddate,
           'mcoresync'  AS ""mcoresync""
        FROM meterinstallation mi";

            // Filters
            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    whereClause += " AND mi.createddate >= @StartDate";
                    parameters.Add("@StartDate",
                        Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]));
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    whereClause += " AND mi.createddate < @EndDate";
                    parameters.Add("@EndDate",
                        Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]).AddDays(1));
                }
            }

            // Search
            if (rangeRequest.Search?.Count > 0 &&
                rangeRequest.Search.ContainsKey("meterNumber"))
            {
                whereClause += $" AND mi.mtrno {DataLibraryHelper.CaseInsensitiveLike()} @mtrno";
                parameters.Add("@mtrno",
                    $"%{rangeRequest.Search["meterNumber"]}%");
            }

            if (isCountRequired)
            {
                query = $@"
            SELECT COUNT(1)
            FROM
            (
                {baseSelect}
                WHERE {whereClause}
                ORDER BY mi.createddate DESC
                LIMIT 500
            ) t";
            }
            else
            {
                query = $@"
            SELECT *
            FROM
            (
                {baseSelect}
                WHERE {whereClause}
                ORDER BY mi.createddate DESC
                LIMIT 500
            ) t";

                query = PaginationQuery(
                    query,
                    "createddate",
                    "desc",
                    rangeRequest,
                    parameters);
            }

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["consumno"].ColumnName = "ConsumerNumber";
                dataTable.Columns["meternumber"].ColumnName = "MeterNumber";
                dataTable.Columns["lastattemptsyncdatetime"].ColumnName = "LastAttemptSyncDatetime";
                dataTable.Columns["syncremarks"].ColumnName = "SyncRemarks";
                dataTable.Columns["syncrequired"].ColumnName = "SyncRequired";
                dataTable.Columns["mcoresync"].ColumnName = "mcoresync";
            }

            return dataTable;
        }
        public DataTable GetErrorRecords(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query;

            // ? Added condition: me.ismcoupdated = false
            string whereClause = @"1 = 1 
                           AND im.syncrequired = false 
                           AND im.syncremarks = 'Export CSV Successful'
                           AND me.ismcoupdated = false";

            var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

            List<int> officeHierarchyIds = result.hierarchyIds;
            string networkHierarchy = result.networkHierarchy;

            ParameterCollection parameters = new ParameterCollection();

            string baseSelect = @"SELECT im.accountid,
                                 im.netMetering,
                                 im.ratingofmeter,
                                 im.meterreplacementdate,
                                 im.finalreadkw,
                                 im.finalreadkva,
                                 im.meterBodySealNumber01,
                                 im.meterBoxSealNumber01,
                                 im.meterchambersealNumber,
                                 im.meterManufacturerSealNumber,
                                 im.nicSealNo,
                                 im.meterTpSealNo,
                                 im.meterBodySealNumber02,
                                 im.meterBoxSealNumber02,
                                 me.errorfile,
                                 TO_CHAR(im.CreatedDate, 'MM-DD-YYYY') AS CreatedDate 
                          FROM initialmaster im 
                          INNER JOIN mcoexecldata me 
                          ON me.accountid = im.accountid 
                          inner join public.meterinstallation mi on im.newmeterserialno=mi.mtrno";

            // ?? Date Filters
            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    whereClause += " AND im.CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]));
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    whereClause += " AND im.CreatedDate < @EndDate";
                    parameters.Add("@EndDate", Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]));
                }
            }


            // ?? Search Filter
            if (rangeRequest.Search?.Count > 0 &&
                rangeRequest.Search.ContainsKey("accountid"))
            {
                whereClause += $" AND im.accountid {DataLibraryHelper.CaseInsensitiveLike()} @AccountId";
                parameters.Add("@AccountId", $"%{rangeRequest.Search["accountid"]}%");
            }

            if (officeHierarchyIds != null && officeHierarchyIds.Count > 0)
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                    whereClause += " AND ";

                whereClause += " mi.ofclhrchy = ANY (@officeHierarchyIds)";
                parameters.Add("@officeHierarchyIds", officeHierarchyIds);
            }

            if (!string.IsNullOrEmpty(networkHierarchy))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                    whereClause += " AND ";

                whereClause += $" mi.nwdvccode {DataLibraryHelper.CaseInsensitiveLike()} @networkHierarchy";
                parameters.Add("@networkHierarchy", $"%{networkHierarchy}%");
            }


            // ?? Count Query
            if (isCountRequired)
            {
                query = $@"SELECT COUNT(1) FROM ({baseSelect} WHERE {whereClause}) t";
            }
            else
            {
                query = $@"SELECT * 
                   FROM ({baseSelect} 
                         WHERE {whereClause} 
                         ORDER BY im.CreatedDate DESC) t";

                query = PaginationQuery(query, "CreatedDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["accountid"].ColumnName = "AccountId";
                dataTable.Columns["netMetering"].ColumnName = "NetMetering";
                dataTable.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
                dataTable.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
                dataTable.Columns["finalreadkw"].ColumnName = "FinalReadKW";
                dataTable.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
                dataTable.Columns["errorfile"].ColumnName = "Error";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }
        //public DataTable GetErrorRecords(RangeRequest rangeRequest, bool isCountRequired, int tenantID,int userID, bool isDebuggingEnabled = false)
        //{
        //    string query;


        //    string whereClause = @"1 = 1 AND im.syncrequired = false AND im.syncremarks = 'Export CSV Successful'";

        //    ParameterCollection parameters = new ParameterCollection();

        //    string baseSelect = @"SELECT im.accountid,im.netMetering,im.ratingofmeter,im.meterreplacementdate,im.finalreadkw,
        //                        im.finalreadkva,im.meterBodySealNumber01,im.meterBoxSealNumber01,im.meterchambersealNumber,
        //                        im.meterManufacturerSealNumber,im.nicSealNo,im.meterTpSealNo,im.meterBodySealNumber02,
        //                        im.meterBoxSealNumber02,me.errorfile, TO_CHAR(im.CreatedDate, 'MM-DD-YYYY') AS CreatedDate 
        //                        FROM initialmaster im INNER JOIN mcoexecldata me ON me.accountid = im.accountid";


        //    if (rangeRequest.Filters?.Count > 0)
        //    {
        //        if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
        //        {
        //            whereClause += " AND im.CreatedDate >= @StartDate";
        //            parameters.Add("@StartDate",Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]));
        //        }

        //        if (rangeRequest.Filters.ContainsKey("createdDateTo"))
        //        {
        //            whereClause += " AND im.CreatedDate < @EndDate";
        //            parameters.Add("@EndDate",Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]));
        //        }
        //    }


        //    if (rangeRequest.Search?.Count > 0 &&
        //        rangeRequest.Search.ContainsKey("accountid"))
        //    {
        //        whereClause += $" AND im.accountid {DataLibraryHelper.CaseInsensitiveLike()} @AccountId";
        //        parameters.Add("@AccountId", $"%{rangeRequest.Search["accountid"]}%");
        //    }


        //    if (isCountRequired)
        //    {
        //        query = $@"SELECT COUNT(1) FROM ({baseSelect} WHERE {whereClause}) t";
        //    }
        //    else
        //    {
        //        // ?? DATA QUERY WITH PAGINATION
        //        query = $@"SELECT * FROM ({baseSelect} WHERE {whereClause} ORDER BY im.CreatedDate DESC) t";

        //        query = PaginationQuery(query,"CreatedDate","desc",rangeRequest,parameters);
        //    }

        //    DataTable dataTable;

        //    using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
        //    {
        //        dataTable = dataLibrary.SQLGetDataTable(query, parameters);
        //    }

        //    if (dataTable?.Rows.Count > 0 && !isCountRequired)
        //    {
        //        dataTable.Columns["accountid"].ColumnName = "AccountId";
        //        dataTable.Columns["netMetering"].ColumnName = "NetMetering";
        //        dataTable.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
        //        dataTable.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
        //        dataTable.Columns["finalreadkw"].ColumnName = "FinalReadKW";
        //        dataTable.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
        //        dataTable.Columns["errorfile"].ColumnName = "Error";   // ? expose to grid
        //        dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
        //    }

        //    return dataTable;
        //}

        //        public DataTable GetErrorRecords(
        //    RangeRequest rangeRequest,
        //    bool isCountRequired,
        //    int tenantID,
        //    int userID,
        //    bool isDebuggingEnabled = false)
        //        {
        //            string query;

        //            // ? BASE WHERE CONDITION
        //            string whereClause = @"
        //        1 = 1
        //        AND im.syncrequired = false
        //        AND im.syncremarks = 'Export CSV Successful'";

        //            ParameterCollection parameters = new ParameterCollection();

        //            string baseSelect = @"
        //SELECT 
        //    im.accountid,
        //    im.netMetering,
        //    im.ratingofmeter,
        //    im.meterreplacementdate,
        //    im.finalreadkw,
        //    im.finalreadkva,
        //    im.meterBodySealNumber01,
        //    im.meterBoxSealNumber01,
        //    im.meterchambersealNumber,
        //    im.meterManufacturerSealNumber,
        //    im.nicSealNo,
        //    im.meterTpSealNo,
        //    im.meterBodySealNumber02,
        //    im.meterBoxSealNumber02,
        //    TO_CHAR(im.CreatedDate, 'MM-DD-YYYY') AS CreatedDate
        //FROM initialmaster im
        //INNER JOIN mcoexecldata me
        //    ON me.accountid = im.accountid";

        //            // ?? Filters
        //            if (rangeRequest.Filters?.Count > 0)
        //            {
        //                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
        //                {
        //                    whereClause += " AND im.CreatedDate >= @StartDate";
        //                    parameters.Add(
        //                        "@StartDate",
        //                        Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]));
        //                }

        //                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
        //                {
        //                    whereClause += " AND im.CreatedDate < @EndDate";
        //                    parameters.Add(
        //                        "@EndDate",
        //                        Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]));
        //                }
        //            }

        //            // ?? Search
        //            if (rangeRequest.Search?.Count > 0 &&
        //                rangeRequest.Search.ContainsKey("accountid"))
        //            {
        //                whereClause += $" AND im.accountid {DataLibraryHelper.CaseInsensitiveLike()} @AccountId";
        //                parameters.Add(
        //                    "@AccountId",
        //                    $"%{rangeRequest.Search["accountid"]}%");
        //            }

        //            // ?? COUNT QUERY (ALL RECORDS)
        //            if (isCountRequired)
        //            {
        //                query = $@"
        //SELECT COUNT(1)
        //FROM (
        //    {baseSelect}
        //    WHERE {whereClause}
        //) t";
        //            }
        //            else
        //            {
        //                // ?? DATA QUERY WITH PAGINATION (NO LIMIT 500)
        //                query = $@"
        //SELECT *
        //FROM (
        //    {baseSelect}
        //    WHERE {whereClause}
        //    ORDER BY im.CreatedDate DESC
        //) t";

        //                query = PaginationQuery(
        //                    query,
        //                    "CreatedDate",
        //                    "desc",
        //                    rangeRequest,
        //                    parameters);
        //            }

        //            DataTable dataTable;

        //            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
        //            {
        //                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
        //            }

        //            if (dataTable?.Rows.Count > 0 && !isCountRequired)
        //            {
        //                dataTable.Columns["accountid"].ColumnName = "AccountId";
        //                dataTable.Columns["netMetering"].ColumnName = "NetMetering";
        //                dataTable.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
        //                dataTable.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
        //                dataTable.Columns["finalreadkw"].ColumnName = "FinalReadKW";
        //                dataTable.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
        //                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
        //            }

        //            return dataTable;
        //        }

        public DataTable GetErrorRecordsSM(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query;

            // ? Added condition: me.ismcoupdated = false
            string whereClause = @"1 = 1 
                           AND im.syncrequired = false 
                           AND im.syncremarks = 'Export CSV Successful'
                           AND me.ismcoupdated = false";

            var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

            List<int> officeHierarchyIds = result.hierarchyIds;
            string networkHierarchy = result.networkHierarchy;
            ParameterCollection parameters = new ParameterCollection();

            string baseSelect = @"SELECT im.accountid,
                                 im.netMetering,
                                 im.ratingofmeter,
                                 im.meterreplacementdate,
                                 im.finalreadkw,
                                 im.finalreadkva,
                                 im.meterBodySealNumber,
                                 im.meterBoxSealNumber,
                                 im.meterchambersealNumber,
                                 im.meterManufacturerSealNumber,
                                 im.nicSealNo,
                                 im.meterTpSealNo,
                                 im.meterBodySealNumber02,
                                 im.meterBoxSealNumber02,
                                 me.errorfile,
                                 im.CreatedDate 
                          FROM initialmastersm im 
                          INNER JOIN mcoexecldatasm me
                          ON me.accountid = im.accountid inner join public.meterinstallation mi on im.newmeterserialno=mi.mtrno";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    whereClause += " AND im.CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]));
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    whereClause += " AND im.CreatedDate < @EndDate";
                    parameters.Add("@EndDate", Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]));
                }
            }

            if (rangeRequest.Search?.Count > 0 &&
                rangeRequest.Search.ContainsKey("accountid"))
            {
                whereClause += $" AND im.accountid {DataLibraryHelper.CaseInsensitiveLike()} @AccountId";
                parameters.Add("@AccountId", $"%{rangeRequest.Search["accountid"]}%");
            }

            if (officeHierarchyIds != null && officeHierarchyIds.Count > 0)
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                    whereClause += " AND ";

                whereClause += " mi.ofclhrchy = ANY (@officeHierarchyIds)";
                parameters.Add("@officeHierarchyIds", officeHierarchyIds);
            }

            if (!string.IsNullOrEmpty(networkHierarchy))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                    whereClause += " AND ";

                whereClause += $" mi.nwdvccode {DataLibraryHelper.CaseInsensitiveLike()} @networkHierarchy";
                parameters.Add("@networkHierarchy", $"%{networkHierarchy}%");
            }


            if (isCountRequired)
            {
                query = $@"SELECT COUNT(1) FROM ({baseSelect} WHERE {whereClause}) t";
            }
            else
            {
                query = $@"SELECT * 
                   FROM ({baseSelect} 
                         WHERE {whereClause} 
                         ORDER BY im.CreatedDate DESC) t";

                query = PaginationQuery(query, "CreatedDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["accountid"].ColumnName = "AccountId";
                dataTable.Columns["netMetering"].ColumnName = "NetMetering";
                dataTable.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
                dataTable.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
                dataTable.Columns["finalreadkw"].ColumnName = "FinalReadKW";
                dataTable.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
                dataTable.Columns["errorfile"].ColumnName = "Error";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }
        //public DataTable GetErrorRecordsSM(RangeRequest rangeRequest,bool isCountRequired,int tenantID,int userID,bool isDebuggingEnabled = false)
        //{
        //    string query;
        //    string whereClause = @"1 = 1 AND im.syncrequired = false AND im.syncremarks = 'Export CSV Successful'";

        //    ParameterCollection parameters = new ParameterCollection();

        //    string baseSelect = @"SELECT im.accountid,im.netMetering,im.ratingofmeter,im.meterreplacementdate,im.finalreadkw,
        //                        im.finalreadkva,im.meterBodySealNumber,im.meterBoxSealNumber,im.meterchambersealNumber,
        //                        im.meterManufacturerSealNumber,im.nicSealNo,im.meterTpSealNo,im.meterBodySealNumber02,
        //                        im.meterBoxSealNumber02, me.errorfile, im.CreatedDate FROM initialmastersm im INNER JOIN mcoexecldatasm me
        //                        ON me.accountid = im.accountid";


        //    if (rangeRequest.Filters?.Count > 0)
        //    {
        //        if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
        //        {
        //            whereClause += " AND im.CreatedDate >= @StartDate";
        //            parameters.Add("@StartDate",Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]));
        //        }

        //        if (rangeRequest.Filters.ContainsKey("createdDateTo"))
        //        {
        //            whereClause += " AND im.CreatedDate < @EndDate";
        //            parameters.Add("@EndDate",Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]));
        //        }
        //    }


        //    if (rangeRequest.Search?.Count > 0 &&
        //        rangeRequest.Search.ContainsKey("accountid"))
        //    {
        //        whereClause += $" AND im.accountid {DataLibraryHelper.CaseInsensitiveLike()} @AccountId";
        //        parameters.Add("@AccountId", $"%{rangeRequest.Search["accountid"]}%");
        //    }


        //    if (isCountRequired)
        //    {
        //        query = $@"SELECT COUNT(1) FROM ({baseSelect} WHERE {whereClause}) t";
        //    }
        //    else
        //    {

        //        query = $@"SELECT * FROM ({baseSelect} WHERE {whereClause} ORDER BY im.CreatedDate DESC) t";

        //        query = PaginationQuery(query,"CreatedDate","desc", rangeRequest, parameters);
        //    }

        //    DataTable dataTable;

        //    using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
        //    {
        //        dataTable = dataLibrary.SQLGetDataTable(query, parameters);
        //    }

        //    if (dataTable?.Rows.Count > 0 && !isCountRequired)
        //    {
        //        dataTable.Columns["accountid"].ColumnName = "AccountId";
        //        dataTable.Columns["netMetering"].ColumnName = "NetMetering";
        //        dataTable.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
        //        dataTable.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
        //        dataTable.Columns["finalreadkw"].ColumnName = "FinalReadKW";
        //        dataTable.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
        //        dataTable.Columns["errorfile"].ColumnName = "Error";   // ? expose to grid
        //        dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
        //    }

        //    return dataTable;
        //}

        //        public DataTable GetErrorRecordsSM(
        //    RangeRequest rangeRequest,
        //    bool isCountRequired,
        //    int tenantID,
        //    int userID,
        //    bool isDebuggingEnabled = false)
        //        {
        //            string query;

        //            // ? BASE WHERE CONDITION
        //            string whereClause = @"
        //        1 = 1
        //        AND im.syncrequired = false
        //        AND im.syncremarks = 'Export CSV Successful'";

        //            ParameterCollection parameters = new ParameterCollection();

        //            string baseSelect = @"
        //SELECT 
        //    im.accountid,
        //    im.netMetering,
        //    im.ratingofmeter,
        //    im.meterreplacementdate,
        //    im.finalreadkw,
        //    im.finalreadkva,
        //    im.meterBodySealNumber,
        //    im.meterBoxSealNumber,
        //    im.meterchambersealNumber,
        //    im.meterManufacturerSealNumber,
        //    im.nicSealNo,
        //    im.meterTpSealNo,
        //    im.meterBodySealNumber02,
        //    im.meterBoxSealNumber02,
        //    im.CreatedDate
        //FROM initialmastersm im
        //INNER JOIN mcoexecldatasm me
        //    ON me.accountid = im.accountid";

        //            // ?? Filters
        //            if (rangeRequest.Filters?.Count > 0)
        //            {
        //                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
        //                {
        //                    whereClause += " AND im.CreatedDate >= @StartDate";
        //                    parameters.Add(
        //                        "@StartDate",
        //                        Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]));
        //                }

        //                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
        //                {
        //                    whereClause += " AND im.CreatedDate < @EndDate";
        //                    parameters.Add(
        //                        "@EndDate",
        //                        Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]));
        //                }
        //            }

        //            // ?? Search
        //            if (rangeRequest.Search?.Count > 0 &&
        //                rangeRequest.Search.ContainsKey("accountid"))
        //            {
        //                whereClause += $" AND im.accountid {DataLibraryHelper.CaseInsensitiveLike()} @AccountId";
        //                parameters.Add(
        //                    "@AccountId",
        //                    $"%{rangeRequest.Search["accountid"]}%");
        //            }

        //            // ?? COUNT QUERY (ALL RECORDS – NO LIMIT)
        //            if (isCountRequired)
        //            {
        //                query = $@"
        //SELECT COUNT(1)
        //FROM (
        //    {baseSelect}
        //    WHERE {whereClause}
        //) t";
        //            }
        //            else
        //            {
        //                // ?? DATA QUERY WITH PAGINATION (NO LIMIT 500)
        //                query = $@"
        //SELECT *
        //FROM (
        //    {baseSelect}
        //    WHERE {whereClause}
        //    ORDER BY im.CreatedDate DESC
        //) t";

        //                query = PaginationQuery(
        //                    query,
        //                    "CreatedDate",
        //                    "desc",
        //                    rangeRequest,
        //                    parameters);
        //            }

        //            DataTable dataTable;

        //            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
        //            {
        //                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
        //            }

        //            if (dataTable?.Rows.Count > 0 && !isCountRequired)
        //            {
        //                dataTable.Columns["accountid"].ColumnName = "AccountId";
        //                dataTable.Columns["netMetering"].ColumnName = "NetMetering";
        //                dataTable.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
        //                dataTable.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
        //                dataTable.Columns["finalreadkw"].ColumnName = "FinalReadKW";
        //                dataTable.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
        //                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
        //            }

        //            return dataTable;
        //        }


        public DataTable GetInitialMasterLast24Hours()
        {
            string query = @"SELECT im.accountid, im.netMetering,im.ratingofmeter,im.meterreplacementdate,im.finalreadkw,im.finalreadkva,
                           im.meterBodySealNumber01,im.meterBoxSealNumber01,im.meterchambersealNumber,im.meterManufacturerSealNumber,
                           im.nicSealNo,im.meterTpSealNo,im.meterBodySealNumber02,im.meterBoxSealNumber02,im.CreatedDate FROM initialmaster im
                           WHERE   im.isupdated = true AND im.CreatedDate >= NOW() - INTERVAL '24 HOURS'
                           ORDER BY im.CreatedDate DESC";

            ParameterCollection parameters = new ParameterCollection();

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["accountid"].ColumnName = "AccountId";
                dataTable.Columns["netMetering"].ColumnName = "NetMetering";
                dataTable.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
                dataTable.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
                dataTable.Columns["finalreadkw"].ColumnName = "FinalReadKW";
                dataTable.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }

        public DataTable GetInitialMasterSMLast24Hours()
        {
            string query = @"SELECT im.accountid,im.netMetering,im.ratingofmeter,im.meterreplacementdate,im.finalreadkw,im.finalreadkva,
                           im.meterBodySealNumber,im.meterBoxSealNumber, im.meterchambersealNumber,im.meterManufacturerSealNumber,
                           im.nicSealNo,im.meterTpSealNo,im.meterBodySealNumber02,im.meterBoxSealNumber02,im.CreatedDate FROM 
                           initialmastersm im WHERE   im.isupdated = true AND im.CreatedDate >= NOW() - INTERVAL '24 HOURS'
                           ORDER BY im.CreatedDate DESC";

            ParameterCollection parameters = new ParameterCollection();

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["accountid"].ColumnName = "AccountId";
                dataTable.Columns["netMetering"].ColumnName = "NetMetering";
                dataTable.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
                dataTable.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
                dataTable.Columns["finalreadkw"].ColumnName = "FinalReadKW";
                dataTable.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }

        public DataTable GetSm(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query;

            // ? BASE WHERE CONDITION (ADDED)
            string whereClause = " im.syncrequired = true AND im.syncremarks = 'Meter Installation' ";

            ParameterCollection parameters = new ParameterCollection();
            var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

            List<int> officeHierarchyIds = result.hierarchyIds;
            string networkHierarchy = result.networkHierarchy;


            string baseSelect = @"SELECT accountid,netMetering,ratingOfMeter,meterReplacementDate,finalreadkw,finalreadkva,meterBodySealNumber,
                                meterBoxSealNumber,meterChamberSealNumber,meterManufacturerSealNumber,nicSealNo,meterTpSealNo,
                                meterBodySealNumber02,meterBoxSealNumber02,im.CreatedDate FROM initialmastersm im  
                                inner join public.meterinstallation mi on im.newmeterserialno=mi.mtrno";

            // ?? Filters
            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    whereClause += " AND im.CreatedDate >= @StartDate";
                    parameters.Add("@StartDate",Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]));
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    whereClause += " AND im.CreatedDate < @EndDate";
                    parameters.Add("@EndDate", Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]));
                }
            }

            // ?? Search
            if (rangeRequest.Search?.Count > 0 &&
                rangeRequest.Search.ContainsKey("accountid"))
            {
                whereClause += $" AND accountid {DataLibraryHelper.CaseInsensitiveLike()} @AccountId";
                parameters.Add("@AccountId", $"%{rangeRequest.Search["accountid"]}%");
            }

            if (officeHierarchyIds != null && officeHierarchyIds.Count > 0)
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                    whereClause += " AND ";

                whereClause += " mi.ofclhrchy = ANY (@officeHierarchyIds)";
                parameters.Add("@officeHierarchyIds", officeHierarchyIds);
            }

            if (!string.IsNullOrEmpty(networkHierarchy))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                    whereClause += " AND ";

                whereClause += $" mi.nwdvccode {DataLibraryHelper.CaseInsensitiveLike()} @networkHierarchy";
                parameters.Add("@networkHierarchy", $"%{networkHierarchy}%");
            }

            // ?? COUNT (last 500 only)
            if (isCountRequired)
            {
                query = $@"SELECT COUNT(1) FROM ({baseSelect} WHERE {whereClause} ORDER BY CreatedDate DESC LIMIT 500) t";
            }
            else
            {
                // ?? DATA QUERY (pagination on last 500)
                query = $@"SELECT * FROM ({baseSelect} WHERE {whereClause} ORDER BY CreatedDate DESC LIMIT 500) t";

                query = PaginationQuery(query,"CreatedDate","desc", rangeRequest, parameters);
            }

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["accountid"].ColumnName = "AccountId";
                dataTable.Columns["netMetering"].ColumnName = "NetMetering";
                dataTable.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
                dataTable.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
                dataTable.Columns["finalreadkw"].ColumnName = "FinalReadKW";
                dataTable.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }




        //public async Task InsertAsync(List<MCO_AccID> data)
        //{
        //    string query = @"
        //INSERT INTO mcoexecldata (accountid, createdate, errorfile)
        //VALUES (@accountid, @createdate, @errorfile)";

        //    using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
        //    {
        //        foreach (var item in data)
        //        {
        //            ParameterCollection parameters = new ParameterCollection();

        //            parameters.Add("@accountid", item.AccountID ?? (object)DBNull.Value);
        //            parameters.Add("@createdate", DateTime.Now);

        //            await Task.Run(() =>
        //                dataLibrary.SQLExecuteNonQuery(query, parameters)
        //            );
        //        }
        //    }
        //}

        public async Task InsertAsync(List<MCO_AccID> data)
        {
            string query = @"INSERT INTO mcoexecldata (accountid, createdate, errorfile) VALUES (@accountid, @createdate, @errorfile)";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                foreach (var item in data)
                {
                    ParameterCollection parameters = new ParameterCollection();

                    parameters.Add("@accountid", item.AccountID ?? (object)DBNull.Value);
                    parameters.Add("@createdate", DateTime.Now);
                    parameters.Add("@errorfile", item.ErrorFile ?? (object)DBNull.Value);

                    await Task.Run(() =>
                        dataLibrary.SQLExecuteNonQuery(query, parameters)
                    );
                }
            }
        }

        public async Task InsertAsyncSM(List<MCO_AccID> data)
        {
            string query = @"INSERT INTO mcoexecldataSM (accountid, createdate,errorfile) VALUES (@accountid, @createdate,@errorfile)";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                foreach (var item in data)
                {
                    ParameterCollection parameters = new ParameterCollection();

                    parameters.Add("@accountid", item.AccountID ?? (object)DBNull.Value);
                    parameters.Add("@createdate", DateTime.Now);
                    parameters.Add("@errorfile", item.ErrorFile ?? (object)DBNull.Value);

                    await Task.Run(() =>
                        dataLibrary.SQLExecuteNonQuery(query, parameters)
                    );
                }
            }
        }



        public DataSet Get(string accountid, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();
            DataTable dtMCO = null;

            string query = @"SELECT accountid,netMetering,ratingofmeter,meterreplacementdate,finalreadkw,finalreadkva,
                           meterBodySealNumber01,meterBoxSealNumber01,meterchambersealNumber,meterManufacturerSealNumber,nicSealNo,
                           meterTpSealNo,meterBodySealNumber02,meterBoxSealNumber02,CreatedDate FROM initialmaster WHERE 
                           accountid = @AccountId";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@AccountId", accountid);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtMCO = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtMCO?.Rows.Count > 0)
            {
                dtMCO.TableName = "MCO";

                dtMCO.Columns["accountid"].ColumnName = "AccountId";
                dtMCO.Columns["netMetering"].ColumnName = "NetMetering";
                dtMCO.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
                dtMCO.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
                dtMCO.Columns["finalreadkw"].ColumnName = "FinalReadKW";
                dtMCO.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
                dtMCO.Columns["meterBodySealNumber01"].ColumnName = "MeterBodySealNumber01";
                dtMCO.Columns["meterBoxSealNumber01"].ColumnName = "MeterBoxSealNumber01";
                dtMCO.Columns["meterchambersealNumber"].ColumnName = "MeterChamberSealNumber";
                dtMCO.Columns["meterManufacturerSealNumber"].ColumnName = "MeterManufacturerSealNumber";
                dtMCO.Columns["nicSealNo"].ColumnName = "NicSealNo";
                dtMCO.Columns["meterTpSealNo"].ColumnName = "MeterTpSealNo";
                dtMCO.Columns["meterBodySealNumber02"].ColumnName = "MeterBodySealNumber02";
                dtMCO.Columns["meterBoxSealNumber02"].ColumnName = "MeterBoxSealNumber02";
                dtMCO.Columns["CreatedDate"].ColumnName = "CreatedDate";

                dataset.Tables.Add(dtMCO);
            }

            return dataset;
        }
        public DataSet GetMCOresyncbymeternumber(string mtrno, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();
            DataTable dtMCO = null;

            string query = @"SELECT
            consumno as ConsumerNumber,
            mtrno AS MeterNumber,
            lastattemptsyncdatetime as LastSyncDate,
            syncremarks as SyncRemarks,
            syncrequired as SyncStatus         
        FROM meterinstallation mi  where mtrno=@mtrno";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@mtrno", mtrno);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                dtMCO = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtMCO?.Rows.Count > 0)
            {
                
                dtMCO.Columns["ConsumerNumber"].ColumnName = "ConsumerNumber";
                dtMCO.Columns["MeterNumber"].ColumnName = "MeterNumber";
                dtMCO.Columns["LastSyncDate"].ColumnName = "LastSyncDate";
                dtMCO.Columns["SyncRemarks"].ColumnName = "SyncRemarks";
                dtMCO.Columns["SyncStatus"].ColumnName = "SyncStatus";
             
                dataset.Tables.Add(dtMCO);
            }

            return dataset;
        }
        public DataSet GetErrorFile(string accountid, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();
            DataTable dtMCO = null;

            string query = @"SELECT accountid,netMetering,ratingofmeter,meterreplacementdate,finalreadkw,finalreadkva,meterBodySealNumber,
                           meterBoxSealNumber,meterchambersealNumber,meterManufacturerSealNumber,nicSealNo,meterTpSealNo,meterBodySealNumber02,
                           meterBoxSealNumber02,CreatedDate FROM initialmastersm WHERE accountid = @AccountId";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@AccountId", accountid);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtMCO = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtMCO?.Rows.Count > 0)
            {
                dtMCO.TableName = "MCO";

                dtMCO.Columns["accountid"].ColumnName = "AccountId";
                dtMCO.Columns["netMetering"].ColumnName = "NetMetering";
                dtMCO.Columns["ratingofmeter"].ColumnName = "RatingOfMeter";
                dtMCO.Columns["meterreplacementdate"].ColumnName = "MeterReplacementDate";
                dtMCO.Columns["finalreadkw"].ColumnName = "FinalReadKW";
                dtMCO.Columns["finalreadkva"].ColumnName = "FinalReadKVA";
                dtMCO.Columns["meterBodySealNumber"].ColumnName = "MeterBodySealNumber";
                dtMCO.Columns["meterBoxSealNumber"].ColumnName = "MeterBoxSealNumber";
                dtMCO.Columns["meterchambersealNumber"].ColumnName = "MeterChamberSealNumber";
                dtMCO.Columns["meterManufacturerSealNumber"].ColumnName = "MeterManufacturerSealNumber";
                dtMCO.Columns["nicSealNo"].ColumnName = "NicSealNo";
                dtMCO.Columns["meterTpSealNo"].ColumnName = "MeterTpSealNo";
                dtMCO.Columns["meterBodySealNumber02"].ColumnName = "MeterBodySealNumber02";
                dtMCO.Columns["meterBoxSealNumber02"].ColumnName = "MeterBoxSealNumber02";
                dtMCO.Columns["CreatedDate"].ColumnName = "CreatedDate";

                dataset.Tables.Add(dtMCO);
            }

            return dataset;
        }

        //public DataSet Get(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        //{
        //    DataSet dataset = new DataSet();
        //    DataTable dtMeter = null;

        //    string query = $"SELECT MtrNo, PrjctName, RcvdDate, Mtrstatus, MfrName, MtrngMode, PymntMode, Phase, CTWC, CtRatio, PtRatio, " +
        //        $"PrdctnYr, PrdctnMnth, Wire, Class, MtrConst, CurrRtgMin, CurrRtgMax, VltgRtg, DgtlDigit, MltplctnFctr, FwVer, CommsMode, " +
        //        $"NicSrlNo, NicHwVer, NicFwVer, SimId, MtrIPAdds, DlvryChlnDate, DsptchDate ,CreatedDate, MtrFileId FROM Meter WHERE MtrNo = @MtrNo";

        //    ParameterCollection parameters = new ParameterCollection();
        //    parameters.Add("@MtrNo", meterNumber);

        //    using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
        //    {
        //        dtMeter = dataLibrary.SQLGetDataTable(query, parameters);
        //    }

        //    if (dtMeter?.Rows.Count > 0)
        //    {
        //        dtMeter.TableName = "Meter";
        //        dtMeter.Columns["MtrNo"].ColumnName = "MeterNumber";
        //        dtMeter.Columns["PrjctName"].ColumnName = "ProjectName";
        //        dtMeter.Columns["MfrName"].ColumnName = "ManufactureName";
        //        dtMeter.Columns["CommsMode"].ColumnName = "CommunicationMode";
        //        dtMeter.Columns["Phase"].ColumnName = "Phase";
        //        dtMeter.Columns["Wire"].ColumnName = "Wire";
        //        dtMeter.Columns["Class"].ColumnName = "Class";
        //        dtMeter.Columns["MtrConst"].ColumnName = "MeterConstant";
        //        dtMeter.Columns["CurrRtgMin"].ColumnName = "CurrentRatingMin";
        //        dtMeter.Columns["CurrRtgMax"].ColumnName = "CurrentRatingMax";
        //        dtMeter.Columns["VltgRtg"].ColumnName = "VoltageRating";
        //        dtMeter.Columns["MtrngMode"].ColumnName = "MeteringMode";
        //        dtMeter.Columns["CTWC"].ColumnName = "CTWC";
        //        dtMeter.Columns["CtRatio"].ColumnName = "CtRatio";
        //        dtMeter.Columns["PtRatio"].ColumnName = "PtRatio";
        //        dtMeter.Columns["FwVer"].ColumnName = "FirmwareVersion";
        //        dtMeter.Columns["NicFwVer"].ColumnName = "NicFwVersion";
        //        dtMeter.Columns["NicHwVer"].ColumnName = "NicHwVersion";
        //        dtMeter.Columns["SimId"].ColumnName = "SimId";
        //        dtMeter.Columns["MtrIPAdds"].ColumnName = "MeterIPAddress";
        //        dtMeter.Columns["DgtlDigit"].ColumnName = "DigitalDigit";
        //        dtMeter.Columns["DsptchDate"].ColumnName = "DispatchDate";
        //        dtMeter.Columns["DlvryChlnDate"].ColumnName = "DeliveryChallanDate";
        //        dtMeter.Columns["RcvdDate"].ColumnName = "ReceivedDate";
        //        dtMeter.Columns["NicSrlNo"].ColumnName = "NicSerialNumber";
        //        dtMeter.Columns["MltplctnFctr"].ColumnName = "MultiplicationFactor";
        //        dtMeter.Columns["PymntMode"].ColumnName = "PaymentMode";
        //        dtMeter.Columns["PrdctnYr"].ColumnName = "ProductionYear";
        //        dtMeter.Columns["PrdctnMnth"].ColumnName = "ProductionMonth";
        //        dtMeter.Columns["MtrStatus"].ColumnName = "MeterStatus";
        //        //dtMeter.Columns["IsActive"].ColumnName = "IsActive";
        //        dtMeter.Columns["CreatedDate"].ColumnName = "CreatedDate";
        //        dataset.Tables.Add(dtMeter);
        //        dataset.Tables.Add(GetMeterSeals(meterNumber));

        //        if (!string.IsNullOrWhiteSpace(dtMeter.Rows[0]["MtrFileId"].ToString()))
        //        {
        //            dataset.Tables.Add(GetMeterFiles(dtMeter.Rows[0].ReadInteger("MtrFileId")));
        //        }
        //    }

        //    return dataset;
        //}

        public DataTable GetStatusHistory(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dataTable = null;

            string query = @"SELECT CreatedDate, MtrStatus, Rmks FROM MeterStatus WHERE MtrNo = @MtrNo Order By CreatedDate DESC";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "MeterStatus";
                dataTable.Columns["CreatedDate"].ColumnName = "Date";
                dataTable.Columns["MtrStatus"].ColumnName = "Status";
                dataTable.Columns["Rmks"].ColumnName = "Remarks";
            }

            return dataTable;
        }

        public string GetMeterStatus(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string meterStatus = string.Empty;

            string query = $"SELECT MtrStatus FROM Meter WHERE MtrNo = @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                meterStatus = Convert.ToString(dataLibrary.ExecuteScalar(query, parameters));
            }

            return meterStatus;
        }
        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string accountId = string.Empty;

            // ?? SAFE key handling (no exception)
            if (rangeRequest.Search != null)
            {
                if (rangeRequest.Search.ContainsKey("accountId"))
                    accountId = rangeRequest.Search["accountId"]?.ToString();
                else if (rangeRequest.Search.ContainsKey("meterNumber"))
                    accountId = rangeRequest.Search["meterNumber"]?.ToString();
            }

            string query = @"SELECT accountid,netMetering,ratingofmeter,CreatedDate FROM initialmaster
                           WHERE accountid " + DataLibraryHelper.CaseInsensitiveLike() + " @AccountId";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@AccountId", $"%{accountId}%");

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    query += " AND CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    query += " AND CreatedDate <= @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            query = PaginationQuery(query, "accountid", "asc", rangeRequest, parameters);

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["accountid"].ColumnName = "accountid";
                dataTable.Columns["netMetering"].ColumnName = "netMetering";
                dataTable.Columns["ratingofmeter"].ColumnName = "ratingofmeter";
            }

            return dataTable;
        }
        public DataTable SearchMCOResync(RangeRequest rangeRequest, int tenantID,int userID, bool isDebuggingEnabled = false)
        {
            string meterNumber = string.Empty;

            if (rangeRequest?.Search != null)
            {
                if (rangeRequest.Search.ContainsKey("meterNumber"))
                {
                    meterNumber = Convert.ToString(rangeRequest.Search["meterNumber"]);
                }
            }

            string query = @"
        SELECT
            consumno,
            mtrno AS  ""meterNumber"",
            lastattemptsyncdatetime,
            syncremarks,
            CAST(syncrequired AS VARCHAR) AS syncrequired,
            createddate
      
        FROM meterinstallation mi
        WHERE 1 = 1";

            ParameterCollection parameters = new ParameterCollection();

            // Meter Number Search
            if (!string.IsNullOrWhiteSpace(meterNumber))
            {
                query += " AND mtrno " + DataLibraryHelper.CaseInsensitiveLike() + " @MeterNumber";
                parameters.Add("@MeterNumber", $"%{meterNumber}%");
            }

            // Date Filters
            if (rangeRequest?.Filters != null)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom") &&
                    rangeRequest.Filters["createdDateFrom"] != null)
                {
                    DateTime createdDateFrom =
                        Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);

                    query += " AND createddate >= @CreatedDateFrom";
                    parameters.Add("@CreatedDateFrom", createdDateFrom.Date);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo") &&
                    rangeRequest.Filters["createdDateTo"] != null)
                {
                    DateTime createdDateTo =
                        Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);

                    query += " AND createddate < @CreatedDateTo";
                    parameters.Add("@CreatedDateTo", createdDateTo.Date.AddDays(1));
                }
            }

            query = PaginationQuery(
                query,
                "mtrno",
                "ASC",
                rangeRequest,
                parameters);

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dataTable;
        }
        public DataTable SearchSM(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string accountId = string.Empty;

            // ?? SAFE key handling (no exception)
            if (rangeRequest.Search != null)
            {
                if (rangeRequest.Search.ContainsKey("accountId"))
                    accountId = rangeRequest.Search["accountId"]?.ToString();
                else if (rangeRequest.Search.ContainsKey("meterNumber"))
                    accountId = rangeRequest.Search["meterNumber"]?.ToString();
            }

            string query = @"SELECT accountid, netMetering, ratingofmeter, CreatedDate FROM initialmastersm
                           WHERE accountid " + DataLibraryHelper.CaseInsensitiveLike() + " @AccountId";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@AccountId", $"%{accountId}%");

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    query += " AND CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    query += " AND CreatedDate <= @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            query = PaginationQuery(query, "accountid", "asc", rangeRequest, parameters);

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["accountid"].ColumnName = "accountid";
                dataTable.Columns["netMetering"].ColumnName = "netMetering";
                dataTable.Columns["ratingofmeter"].ColumnName = "ratingofmeter";
            }

            return dataTable;
        }


        //public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        //{
        //    string meterNumber = rangeRequest.Search["meterNumber"];

        //    string query = $@"SELECT MtrNo, Phase, CTWC, Meter.CreatedDate FROM Meter INNER JOIN Project ON Meter.PrjctName = Project.PrjctName  
        //                      WHERE Meter.IsActive = true AND Project.IsActive = true AND MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";

        //    ParameterCollection parameters = new ParameterCollection();
        //    parameters.Add("@MtrNo", $"%{meterNumber}%");

        //    if (rangeRequest.Filters?.Count > 0)
        //    {
        //        if (rangeRequest.Filters.TryGetValue("installation", out var value))
        //        {
        //            if (value != null)
        //            {
        //                List<string> installation = value as List<string>;
        //                query += $" AND MtrStatus in ({string.Join(',', installation.Select(i => $"'{i}'"))})";
        //            }
        //        }

        //        if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
        //        {
        //            DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
        //            query += @$" AND Meter.CreatedDate >= @StartDate";
        //            parameters.Add("@StartDate", createdDateFrom);
        //        }

        //        if (rangeRequest.Filters.ContainsKey("createdDateTo"))
        //        {
        //            DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
        //            query += @$" AND Meter.CreatedDate <= @EndDate";
        //            parameters.Add("@EndDate", createdDateTo);
        //        }
        //    }

        //    query = PaginationQuery(query, "MtrNo", "asc", rangeRequest, parameters);

        //    DataTable dataTable = null;

        //    using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
        //    {
        //        dataTable = dataLibrary.SQLGetDataTable(query, parameters);
        //    }

        //    if (dataTable?.Rows.Count > 0)
        //    {
        //        dataTable.Columns["MtrNo"].ColumnName = "meterNumber";
        //        dataTable.Columns["Phase"].ColumnName = "phase";
        //        dataTable.Columns["CTWC"].ColumnName = "ctwc";
        //    }

        //    return dataTable;
        //}

        public string Add(Meter meter, int tenantID, int userID)
        {
            int identity = -1;

            string meterFileId = AddMeterFiles(meter);

            string sqlQuery = @"INSERT INTO Meter (MtrNo,PrjctName, MfrName, CommsMode, Phase, Wire, Class, MtrConst, CurrRtgMin, CurrRtgMax, VltgRtg, MtrngMode, CTWC, CtRatio, PtRatio, FwVer, NicFwVer, 
                                NicHwVer, SimId, MtrIPAdds, DgtlDigit, DsptchDate, DlvryChlnDate, RcvdDate, NicSrlNo, MltplctnFctr, PymntMode, PrdctnYr, PrdctnMnth, MtrFileId, MtrStatus, Rmks, IsActive, CreatedDate) 
                                VALUES (@MtrNo, @PrjctName, @MfrName, @CommsMode, @Phase, @Wire, @Class, @MtrConst, @CurrRtgMin, @CurrRtgMax, @VltgRtg, @MtrngMode, @CTWC, @CtRatio, @PtRatio, @FwVer, @NicFwVer,
                                @NicHwVer, @SimId, @MtrIPAdds, @DgtlDigit, @DsptchDate, @DlvryChlnDate, @RcvdDate, @NicSrlNo, @MltplctnFctr, @PymntMode, @PrdctnYr, @PrdctnMnth,
                                @MtrFileId, @MtrStatus, @Rmks, @IsActive, @CreatedDate)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meter.MeterNumber);
            parameters.Add("@PrjctName", meter.ProjectName);
            parameters.Add("@MfrName", meter.ManufactureName);
            parameters.Add("@CommsMode", meter.CommunicationMode);
            parameters.Add("@Phase", meter.Phase);
            parameters.Add("@Wire", meter.Wire);
            parameters.Add("@Class", meter.Class);
            parameters.Add("@MtrConst", meter.MeterConstant);
            parameters.Add("@CurrRtgMin", meter.CurrentRatingMin);
            parameters.Add("@CurrRtgMax", meter.CurrentRatingMax);
            parameters.Add("@VltgRtg", meter.VoltageRating);
            parameters.Add("@MtrngMode", meter.MeteringMode);
            parameters.Add("@CTWC", meter.CTWC);
            parameters.Add("@CtRatio", meter.CtRatio);
            parameters.Add("@PtRatio", meter.PtRatio);
            parameters.Add("@FwVer", meter.FirmwareVersion);
            parameters.Add("@NicFwVer", meter.NicFwVersion);
            parameters.Add("@NicHwVer", meter.NicHwVersion);
            parameters.Add("@SimId", meter.SimId);
            parameters.Add("@MtrIPAdds", meter.MeterIPAddress);
            parameters.Add<Int64>("@DgtlDigit", meter.DigitalDigit);
            parameters.Add<DateTime>("@DsptchDate", meter.DispatchDate);
            parameters.Add<DateTime>("@DlvryChlnDate", meter.DeliveryChallanDate);
            parameters.Add<DateTime>("@RcvdDate", meter.ReceivedDate);
            parameters.Add("@NicSrlNo", meter.NicSerialNumber);
            parameters.Add("@MltplctnFctr", meter.MultiplicationFactor);
            parameters.Add("@PymntMode", meter.PaymentMode);
            parameters.Add<int>("@PrdctnYr", meter.ProductionYear);
            parameters.Add<int>("@PrdctnMnth", meter.ProductionMonth);

            parameters.Add("@MtrFileId", meterFileId);
            parameters.Add("@MtrStatus", meter.MeterStatus);
            parameters.Add("@Rmks", meter.Remarks);
            parameters.Add("@IsActive", true);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));

                if (identity > 0)
                {
                    ParameterCollection spParameters = new ParameterCollection();
                    spParameters.Add("@meternumber", meter.MeterNumber);
                    dataLibrary.SQLExecuteStoreProcedure("postmetercreation", spParameters);
                }
            }

            if (identity > 0)
            {
                AddMeterSeals(meter.MeterNumber, meter.MeterSeal, userID);
            }

            return identity.ToString();
        }

        public string AddMeterFiles(Meter meter)
        {
            int? identity = null;
            string files = string.Empty;
            string deliveryChallanNumber = string.Empty;
            string dispatchInstructionNumber = string.Empty;
            string inspectionReport = string.Empty;

            if (!string.IsNullOrWhiteSpace(meter.DeliveryChallanNumber))
            {
                deliveryChallanNumber = meter.DeliveryChallanNumber.ToLower();
            }

            if (!string.IsNullOrWhiteSpace(meter.DispatchInstructionNumber))
            {
                dispatchInstructionNumber = $"-{meter.DispatchInstructionNumber.ToLower()}";
            }

            if (!string.IsNullOrWhiteSpace(meter.InspectionReport))
            {
                inspectionReport = $"-{meter.InspectionReport.ToLower()}";
            }

            files = $"{deliveryChallanNumber}{dispatchInstructionNumber}{inspectionReport}";

            if (!string.IsNullOrWhiteSpace(files))
            {
                string hashValue = CreateHashCode(files);
                identity = GetHashExist(hashValue);

                if (identity.HasValue)
                {
                    string sqlQuery = $@"UPDATE MeterFiles SET DlvryChlnFile = COALESCE(@DlvryChlnFile, DlvryChlnFile), DsptchInstrctnFile = COALESCE(@DsptchInstrctnFile, DsptchInstrctnFile), 
                                   InspctnRptFile = COALESCE(@InspctnRptFile, InspctnRptFile) WHERE id = @Id";

                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@DlvryChlnFile", meter.DeliveryChallanFile?.FileName);
                    parameters.Add("@DsptchInstrctnFile", meter.DispatchInstructionFile?.FileName);
                    parameters.Add("@InspctnRptFile", meter.InspectionReportFile?.FileName);
                    parameters.Add("@Id", identity);

                    using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                    {
                        dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                    }

                    return identity.ToString();
                }
                else
                {

                    string sqlQuery = $@"INSERT INTO MeterFiles(DlvryChlnNo, DsptchInstrctnNo, InspctnRpt, DlvryChlnFile, DsptchInstrctnFile, InspctnRptFile, RowIdentity, CreatedDate)
                                   VALUES(@DlvryChlnNo, @DsptchInstrctnNo, @InspctnRpt, 
                                   COALESCE(NULLIF(@DlvryChlnFile, ''), (SELECT DlvryChlnFile FROM MeterFiles WHERE DlvryChlnNo = '{meter.DeliveryChallanNumber}' LIMIT 1)),
                                   COALESCE(NULLIF(@DsptchInstrctnFile, ''), (SELECT DsptchInstrctnFile FROM MeterFiles WHERE DsptchInstrctnNo = '{meter.DispatchInstructionNumber}' LIMIT 1)),
                                   COALESCE(NULLIF(@InspctnRptFile, ''), (SELECT InspctnRptFile FROM MeterFiles WHERE InspctnRpt = '{meter.InspectionReport}' LIMIT 1)),
                                   @RowIdentity, @CreatedDate)";

                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@DlvryChlnNo", meter.DeliveryChallanNumber);
                    parameters.Add("@DsptchInstrctnNo", meter.DispatchInstructionNumber);
                    parameters.Add("@InspctnRpt", meter.InspectionReport);
                    parameters.Add("@DlvryChlnFile", meter.DeliveryChallanFile?.FileName);
                    parameters.Add("@DsptchInstrctnFile", meter.DispatchInstructionFile?.FileName);
                    parameters.Add("@InspctnRptFile", meter.InspectionReportFile?.FileName);
                    parameters.Add("@RowIdentity", hashValue);
                    parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                    using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                    {
                        identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                    }
                }
            }

            return Convert.ToString(identity);
        }

        //        public bool Update(InitialMaster entity, int tenantID, int userID)
        //        {
        //            bool isUpdated = false;

        //            string sqlQuery = @" UPDATE initialmaster SET
        //            netMetering = @NetMetering,
        //            ratingofmeter = @RatingOfMeter,
        //            meterreplacementdate = @MeterReplacementDate,
        //            finalreadkw = @FinalReadKW,
        //            finalreadkva = @FinalReadKVA,
        //            meterBodySealNumber01 = @MeterBodySealNumber01,
        //            meterBoxSealNumber01 = @MeterBoxSealNumber01,
        //            meterchambersealNumber = @MeterChamberSealNumber,
        //            meterManufacturerSealNumber = @MeterManufacturerSealNumber,
        //            nicSealNo = @NicSealNo,
        //            meterTpSealNo = @MeterTpSealNo,
        //            meterBodySealNumber02 = @MeterBodySealNumber02,
        //            meterBoxSealNumber02 = @MeterBoxSealNumber02,
        //isupdated = true
        //        WHERE accountid = @AccountId;";

        //            ParameterCollection parameters = new ParameterCollection();

        //            parameters.Add("@AccountId", entity.AccountID);
        //            parameters.Add("@NetMetering", entity.NETMetering);
        //            parameters.Add("@RatingOfMeter", entity.RatingOfMeter);
        //            parameters.Add("@MeterReplacementDate", entity.MeterReplacementDate);
        //            parameters.Add("@FinalReadKW", entity.FinalReadKW);
        //            parameters.Add("@FinalReadKVA", entity.FinalReadKVA);
        //            parameters.Add("@MeterBodySealNumber01", entity.MeterBodySealNumber01);
        //            parameters.Add("@MeterBoxSealNumber01", entity.MeterBoxSealNumber01);
        //            parameters.Add("@MeterChamberSealNumber", entity.MeterChamberSealNumber);
        //            parameters.Add("@MeterManufacturerSealNumber", entity.MeterManufacturerSealNumber);
        //            parameters.Add("@NicSealNo", entity.NICSealNo);
        //            parameters.Add("@MeterTpSealNo", entity.NICSealType);
        //            parameters.Add("@MeterBodySealNumber02", entity.MeterBodySealNumber02);
        //            parameters.Add("@MeterBoxSealNumber02", entity.MeterBoxSealNumber02);

        //            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
        //            {
        //                isUpdated = Convert.ToBoolean(
        //                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false)
        //                );
        //            }

        //            return isUpdated;
        //        }

        public bool Update(InitialMaster entity, int tenantID, int userID)
        {
            bool isUpdated = false;

            string sqlQuery = @"
        UPDATE initialmaster SET
            netMetering = @NetMetering,
            ratingofmeter = @RatingOfMeter,
            meterreplacementdate = @MeterReplacementDate,
            finalreadkw = @FinalReadKW,
            finalreadkva = @FinalReadKVA,
            meterBodySealNumber01 = @MeterBodySealNumber01,
            meterBoxSealNumber01 = @MeterBoxSealNumber01,
            meterchambersealNumber = @MeterChamberSealNumber,
            meterManufacturerSealNumber = @MeterManufacturerSealNumber,
            nicSealNo = @NicSealNo,
            meterTpSealNo = @MeterTpSealNo,
            meterBodySealNumber02 = @MeterBodySealNumber02,
            meterBoxSealNumber02 = @MeterBoxSealNumber02,
            isupdated = true
        WHERE accountid = @AccountId;

        UPDATE mcoexecldata
        SET ismcoupdated = true
        WHERE accountid = @AccountId;
    ";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@AccountId", entity.AccountID);
            parameters.Add("@NetMetering", entity.NETMetering);
            parameters.Add("@RatingOfMeter", entity.RatingOfMeter);
            parameters.Add("@MeterReplacementDate", entity.MeterReplacementDate);
            parameters.Add("@FinalReadKW", entity.FinalReadKW);
            parameters.Add("@FinalReadKVA", entity.FinalReadKVA);
            parameters.Add("@MeterBodySealNumber01", entity.MeterBodySealNumber01);
            parameters.Add("@MeterBoxSealNumber01", entity.MeterBoxSealNumber01);
            parameters.Add("@MeterChamberSealNumber", entity.MeterChamberSealNumber);
            parameters.Add("@MeterManufacturerSealNumber", entity.MeterManufacturerSealNumber);
            parameters.Add("@NicSealNo", entity.NICSealNo);
            parameters.Add("@MeterTpSealNo", entity.NICSealType);
            parameters.Add("@MeterBodySealNumber02", entity.MeterBodySealNumber02);
            parameters.Add("@MeterBoxSealNumber02", entity.MeterBoxSealNumber02);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                isUpdated = Convert.ToBoolean(
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false)
                );
            }

            return isUpdated;
        }

        public bool UpdateSM(InitialMasterSM entity, int tenantID, int userID)
        {
            bool isUpdated = false;

            string sqlQuery = @"UPDATE initialmastersm SET
            netMetering = @NetMetering,
            ratingofmeter = @RatingOfMeter,
            meterreplacementdate = @MeterReplacementDate,
            finalreadkw = @FinalReadKW,
            finalreadkva = @FinalReadKVA,
            meterBodySealNumber = @MeterBodySealNumber,
            meterBoxSealNumber = @MeterBoxSealNumber,
            meterchambersealNumber = @MeterChamberSealNumber,
            meterManufacturerSealNumber = @MeterManufacturerSealNumber,
            nicSealNo = @NicSealNo,
            meterTpSealNo = @MeterTpSealNo,
            meterBodySealNumber02 = @MeterBodySealNumber02,
            meterBoxSealNumber02 = @MeterBoxSealNumber02,
            isupdated = true
            WHERE accountid = @AccountId;

            UPDATE mcoexecldatasm
            SET ismcoupdated = true
            WHERE accountid = @AccountId;";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@AccountId", entity.AccountId);
            parameters.Add("@NetMetering", entity.NetMetering);
            parameters.Add("@RatingOfMeter", entity.RatingOfMeter);
            parameters.Add("@MeterReplacementDate", entity.MeterReplacementDate);
            parameters.Add("@FinalReadKW", entity.FinalReadKw);
            parameters.Add("@FinalReadKVA", entity.FinalReadKva);
            parameters.Add("@MeterBodySealNumber", entity.MeterBodySealNumber);
            parameters.Add("@MeterBoxSealNumber", entity.MeterBoxSealNumber);
            parameters.Add("@MeterChamberSealNumber", entity.MeterChamberSealNumber);
            parameters.Add("@MeterManufacturerSealNumber", entity.MeterManufacturerSealNumber);
            parameters.Add("@NicSealNo", entity.NicSealNo);
            parameters.Add("@MeterTpSealNo", entity.MeterTpSealNo);
            parameters.Add("@MeterBodySealNumber02", entity.MeterBodySealNumber02);
            parameters.Add("@MeterBoxSealNumber02", entity.MeterBoxSealNumber02);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                isUpdated = Convert.ToBoolean(
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false)
                );
            }

            return isUpdated;
        }
        public bool BulkUpdateSyncStatus(List<string> accountIds)
        {
            bool isUpdated = false;

            string sqlQuery = @" UPDATE initialmaster SET syncremarks = @SyncRemarks,syncrequired = @SyncRequired,ismcotype = @ismcotype
                             WHERE accountid = @AccountId;";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                foreach (string accountId in accountIds)
                {
                    ParameterCollection parameters = new ParameterCollection();

                    parameters.Add("@AccountId", accountId);
                    parameters.Add("@SyncRemarks", "Export CSV Successful");
                    parameters.Add("@SyncRequired", false);
                    parameters.Add("@ismcotype", true);

                    isUpdated = Convert.ToBoolean(
                        dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false)
                    );
                }
            }

            return isUpdated;
        }
        public bool BulkUpdateSyncStatusSM(List<string> accountIds)
        {
            bool isUpdated = false;

            string sqlQuery = @"UPDATE initialmastersm SET
            syncremarks = @SyncRemarks,
            syncrequired = @SyncRequired,
            ismcotype = @ismcotype
            WHERE accountid = @AccountId;
    ";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                foreach (string accountId in accountIds)
                {
                    ParameterCollection parameters = new ParameterCollection();

                    parameters.Add("@AccountId", accountId);
                    parameters.Add("@SyncRemarks", "Export CSV Successful");
                    parameters.Add("@SyncRequired", false);
                    parameters.Add("@ismcotype", true);

                    isUpdated = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }

            return isUpdated;
        }



        public bool UpdateMCOResync(string meterNumber)
        {
            bool isUpdated = false;

            string sqlQuery = @"
                             UPDATE meterinstallation
                             SET                                
                                 syncrequired = @SyncRequired
                             WHERE mtrno = @MeterNumber;";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                ParameterCollection parameters = new ParameterCollection();

                parameters.Add("@MeterNumber", meterNumber);
                parameters.Add("@SyncRequired", true);

                isUpdated = Convert.ToBoolean(
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false)
                );
            }

            return isUpdated;
        }


        public bool UpdateMeterFile(string meterNumber, string mtrFileId)
        {
            bool identity = false;

            string updateMtrFileQuery = @"UPDATE Meter SET MtrFileId = @MtrFileId WHERE MtrNo = @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters = new ParameterCollection();
            parameters.Add("@MtrFileId", mtrFileId);
            parameters.Add("@MtrNo", meterNumber);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(updateMtrFileQuery, parameters, false));
            }

            return identity;
        }

        public (bool, string) DeleteAssociation(string meterNumber)
        {
            bool result = false;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    DeleteResponse data = JsonSerializer.Deserialize<DeleteResponse>(Convert.ToString(dataLibrary.SQLExecuteStoreProcedure("DeleteMeterAssociation", parameters, true)));
                    result = data.CanDelete;
                    errorMessage = data.Message;
                }
                catch (Exception ex)
                {
                    errorMessage = ex.Message;
                }
            }

            return (result, errorMessage);
        }

        public (bool, string) DeleteMeter(string meterNumber)
        {
            bool result = true;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);

            string sqlQuery = @"DELETE FROM Meter Where MtrNo = @MeterNumber";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                if (!Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false)))
                {
                    result = false;
                    errorMessage = "Bad Request";
                }
            }

            return (result, errorMessage);
        }

        public void AddMeterSeals(string meterNumber, List<MeterSeal> meterSeals, int userID)
        {
            string sqlQuery = @"INSERT INTO MeterSeals(MtrNo,SealNo,SealType,CreatedDate,CreatedBy) 
                VALUES (@MtrNo,@SealNo,@SealType,@CreatedDate,@CreatedBy)";

            foreach (var meterseals in meterSeals)
            {
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@MtrNo", meterNumber);
                parameters.Add("@SealNo", meterseals.SealNumber);
                parameters.Add("@SealType", meterseals.SealType);
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                parameters.Add<int>("@CreatedBy", userID);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                }
            }
        }

        private DataTable GetMeterStatus(string meterNumber)
        {
            DataTable dtMeter = null;

            string query = $"SELECT MtrNo, PrjctName, RcvdDate, mtrstatus FROM Meter WHERE MtrNo = @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtMeter = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtMeter?.Rows.Count > 0)
            {
                dtMeter.TableName = "Meter";
                dtMeter.Columns["MtrNo"].ColumnName = "MeterNumber";
                dtMeter.Columns["PrjctName"].ColumnName = "ProjectName";
                dtMeter.Columns["RcvdDate"].ColumnName = "ReceivedDate";
                dtMeter.Columns["MtrStatus"].ColumnName = "MeterStatus";
            }

            return dtMeter;
        }

        private DataTable GetMeterSeals(string meterNumber)
        {
            DataTable dataTable = null;

            string query = @"SELECT SealNo, SealType, CreatedDate FROM MeterSeals WHERE MtrNo = @MeterNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "MeterSeals";
                dataTable.Columns["SealNo"].ColumnName = "SealNumber";
                dataTable.Columns["SealType"].ColumnName = "SealType";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }

        private DataTable GetMeterFiles(int mtrFileId)
        {
            DataTable dataTable = null;

            string query = @"SELECT DlvryChlnNo, DsptchInstrctnNo, InspctnRpt, DlvryChlnFile, DsptchInstrctnFile, InspctnRptFile, CreatedDate FROM MeterFiles WHERE Id = @MtrFileId ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrFileId", mtrFileId);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "MeterFiles";
                dataTable.Columns["DlvryChlnNo"].ColumnName = "DeliveryChallanNumber";
                dataTable.Columns["DsptchInstrctnNo"].ColumnName = "DispatchInstructionNumber";
                dataTable.Columns["InspctnRpt"].ColumnName = "InspectionReport";
                dataTable.Columns["DlvryChlnFile"].ColumnName = "DeliveryChallanFile";
                dataTable.Columns["DsptchInstrctnFile"].ColumnName = "DispatchInstructionFile";
                dataTable.Columns["InspctnRptFile"].ColumnName = "InspectionReportFile";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }

        private int? GetHashExist(string hashValue)
        {
            int? fileIdentity = null;

            string query = @"SELECT Id FROM MeterFiles WHERE RowIdentity = @RowIdentity ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@RowIdentity", hashValue);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                int rowIdentity = Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters));
                if (rowIdentity > 0)
                {
                    fileIdentity = rowIdentity;
                }
            }

            return fileIdentity;
        }

        private string CreateHashCode(string input)
        {
            // Use input string to calculate MD5 hash
            using (System.Security.Cryptography.MD5 md5 = System.Security.Cryptography.MD5.Create())
            {
                byte[] inputBytes = System.Text.Encoding.ASCII.GetBytes(input);
                byte[] hashBytes = md5.ComputeHash(inputBytes);

                return Convert.ToHexString(hashBytes); // .NET 5 +
            }
        }
    }
}
