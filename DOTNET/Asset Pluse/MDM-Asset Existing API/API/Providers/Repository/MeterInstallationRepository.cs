using AutoMapper;
using BusinessIntelligence.Mapper;
using Dapper;
using DocumentFormat.OpenXml.Spreadsheet;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.Integration;
using Genus.IoT.Essentials.Prepayment;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Npgsql;
using Providers.Repository.Data.DTOs.DB;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.Metrics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Transactions;
using static Dapper.SqlMapper;
using static Providers.Repository.Data.DTOs.Enum.AssetEnum;
using static System.Net.Mime.MediaTypeNames;


namespace Providers.Repository
{
    public class MeterInstallationRepository : BaseApplicationRepository, Providers.Repository.Interfaces.IMeterInstallationRepository
    {
        //private readonly IFileService fileService;
        private readonly IMeterInstallationMapper _mapper;
        private readonly NSCConfiguration sysConfiguration;
        private readonly ILogger<MeterInstallationRepository> logger;
        private readonly ICommonRepository _commonRepository;

        public MeterInstallationRepository(AssetStoreContext assetStoreContext, IMeterInstallationMapper mapper, IOptions<NSCConfiguration> sysConfiguration, ILogger<MeterInstallationRepository> logger, ICommonRepository commonRepository) : base(assetStoreContext)
        {
            _mapper = mapper;
            this.sysConfiguration = sysConfiguration.Value;
            this.logger = logger;
            _commonRepository = commonRepository;
        }
        //TODO:Optimized the performance
        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {

            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();
            var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

            List<int> officeHierarchyIds = result.hierarchyIds;
            string networkHierarchy = result.networkHierarchy;

            string selectQueryForList = @"SELECT mi.ConsumNo, mi.MtrNo, mi.InstlDate, mi.InstlType, mi.IsPrePaid, 
                                          (SELECT ReadingValue FROM MeterReading WHERE MtrNo = mi.MtrNo AND Event = 'Installation' AND Cast(EventDate as DATE) = Cast(mi.InstlDate as DATE) AND ReadingType = 'readingkWh' LIMIT 1 ) AS InitialRdngKWH,
                                          (SELECT ReadingValue FROM MeterReading WHERE MtrNo = mi.MtrNo AND Event = 'Installation' AND Cast(EventDate as DATE) = Cast(mi.InstlDate as DATE) AND ReadingType = 'readingkVAh' LIMIT 1 ) AS InitialRdngKVAH, 
                                          mi.SnctndLoad, omd.MtrNo as OldMtrNo, omd.RFC, mi.InstlRmk,
                                          CASE WHEN mi.syncrequired = TRUE THEN FALSE ELSE TRUE END AS Provision, mi.syncdate, mi.lastattemptsyncdatetime AS lastattemptdate, mi.syncremarks ";


            string selectQueryForCount = "SELECT COUNT(1)";

            query = isCountRequired ? selectQueryForCount : selectQueryForList;


            query += @"FROM MeterInstallation mi
                        INNER JOIN Meter m ON m.MtrNo = mi.MtrNo AND m.IsActive = true
                        LEFT JOIN OldMeterDetails omd ON mi.MtrNo = omd.NewMtrNo AND CAST(mi.InstlDate AS DATE) = CAST(omd.NewMtrInstlDate AS DATE)
                        LEFT JOIN MeterReading mr_kwh ON mr_kwh.MtrNo = mi.MtrNo 
                            AND mr_kwh.Event = 'Installation' 
                            AND mr_kwh.ReadingType = 'readingkWh'
                            AND CAST(mr_kwh.EventDate AS DATE) = CAST(mi.InstlDate AS DATE)
                        LEFT JOIN MeterReading mr_kvah ON mr_kvah.MtrNo = mi.MtrNo 
                            AND mr_kvah.Event = 'Installation' 
                            AND mr_kvah.ReadingType = 'readingkVAh'
                            AND CAST(mr_kvah.EventDate AS DATE) = CAST(mi.InstlDate AS DATE)";

            string whereClause = string.Empty;

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);
                    whereClause += " mi.InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);
                    if (!string.IsNullOrWhiteSpace(whereClause)) whereClause += " AND";
                    whereClause += " mi.InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("consumerNumber", out string consumerNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause)) whereClause += " AND";
                    whereClause += $" mi.ConsumNo {DataLibraryHelper.CaseInsensitiveLike()} @ConsumNo";
                    parameters.Add("@ConsumNo", $"%{consumerNumber}%");
                }

                if (rangeRequest.Search.TryGetValue("meterNumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause)) whereClause += " AND";
                    whereClause += $" mi.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                }

                if (rangeRequest.Search.TryGetValue("instlType", out string instlType))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause)) whereClause += " AND";
                    whereClause += $" mi.InstlType {DataLibraryHelper.CaseInsensitiveLike()} @InstlType";
                    parameters.Add("@InstlType", $"%{instlType}%");
                }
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


            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "mi.InstlDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dataTable.Columns["MtrNo"].ColumnName = "MeterNumber";
                dataTable.Columns["InstlDate"].ColumnName = "InstallationDate";
                dataTable.Columns["InstlType"].ColumnName = "InstallationType";
                dataTable.Columns["IsPrePaid"].ColumnName = "IsPrePaid";
                dataTable.Columns["InitialRdngKWH"]!.ColumnName = "InitialReadingKWH";
                dataTable.Columns["InitialRdngKVAH"]!.ColumnName = "InitialReadingKVAH";
                dataTable.Columns["SnctndLoad"].ColumnName = "SanctionedLoad";
                dataTable.Columns["OldMtrNo"].ColumnName = "OldMeterNumber";
                dataTable.Columns["RFC"].ColumnName = "ReasonForChange";
                dataTable.Columns["InstlRmk"].ColumnName = "InstallationRemark";

                dataTable.Columns["Provision"].ColumnName = "Provision";
                dataTable.Columns["syncdate"].ColumnName = "SyncDate";
                dataTable.Columns["lastattemptdate"].ColumnName = "LastAttemptDate";
                dataTable.Columns["syncremarks"].ColumnName = "SyncRemarks";
            }

            return dataTable;
        }

        //public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        //{

        //    string query = string.Empty;
        //    ParameterCollection parameters = new ParameterCollection();

        //    string selectQueryForList = @"SELECT mi.ConsumNo, mi.MtrNo, mi.InstlDate, mi.IsPrePaid, 
        //                                 (SELECT ReadingValue FROM MeterReading WHERE MtrNo = mi.MtrNo AND Event = 'Installation' AND Cast(EventDate as DATE) = Cast(mi.InstlDate as DATE) AND ReadingType = 'readingkWh' LIMIT 1 ) AS InitialRdngKWH,
        //                                 (SELECT ReadingValue FROM MeterReading WHERE MtrNo = mi.MtrNo AND Event = 'Installation' AND Cast(EventDate as DATE) = Cast(mi.InstlDate as DATE) AND ReadingType = 'readingkVAh' LIMIT 1 ) AS InitialRdngKVAH, 
        //                                 mi.SnctndLoad, omd.MtrNo as OldMtrNo, omd.RFC, mi.InstlRmk";

        //    string selectQueryForCount = "SELECT Count(1) ";

        //    if (isCountRequired)
        //    {
        //        query = selectQueryForCount;
        //    }
        //    else
        //    {
        //        query = selectQueryForList;
        //    }

        //    query += @" FROM MeterInstallation mi INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo LEFT JOIN OldMeterDetails omd ON mi.MtrNo = omd.NewMtrNo AND Cast(mi.InstlDate as DATE) = Cast(omd.NewMtrInstlDate as DATE)";

        //    string whereClause = " Meter.IsActive = true";

        //    if (rangeRequest.Filters?.Count > 0)
        //    {
        //        if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
        //        {
        //            DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

        //            if (!string.IsNullOrWhiteSpace(whereClause))
        //            {
        //                whereClause += " AND";
        //            }

        //            whereClause += @$" mi.InstlDate >= @StartDate";
        //            parameters.Add("@StartDate", installationDateFrom);
        //        }

        //        if (rangeRequest.Filters.ContainsKey("installationDateTo"))
        //        {
        //            DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

        //            if (!string.IsNullOrWhiteSpace(whereClause))
        //            {
        //                whereClause += " AND";
        //            }

        //            whereClause += @$" mi.InstlDate <= @EndDate";
        //            parameters.Add("@EndDate", installationDateTo);
        //        }
        //    }

        //    if (rangeRequest.Search?.Count > 0)
        //    {
        //        if (rangeRequest.Search.TryGetValue("consumerNumber", out string consumerNumber))
        //        {
        //            if (!string.IsNullOrWhiteSpace(whereClause))
        //            {
        //                whereClause += " AND";
        //            }

        //            whereClause += $" mi.ConsumNo {DataLibraryHelper.CaseInsensitiveLike()} @ConsumNo";
        //            parameters.Add("@ConsumNo", $"%{consumerNumber}%");
        //        }

        //        if (rangeRequest.Search.TryGetValue("meterNumber", out string meterNumber))
        //        {
        //            if (!string.IsNullOrWhiteSpace(whereClause))
        //            {
        //                whereClause += " AND";
        //            }

        //            whereClause += $" mi.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
        //            parameters.Add("@MtrNo", $"%{meterNumber}%");
        //        }
        //    }

        //    if (!string.IsNullOrWhiteSpace(whereClause))
        //    {
        //        query += $" WHERE {whereClause}";
        //    }

        //    if (!isCountRequired)
        //    {
        //        query = PaginationQuery(query, "mi.InstlDate", "desc", rangeRequest, parameters);
        //    }

        //    DataTable dataTable = null;

        //    using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
        //    {
        //        dataTable = dataLibrary.SQLGetDataTable(query, parameters);
        //    }

        //    if (dataTable?.Rows.Count > 0 && !isCountRequired)
        //    {
        //        dataTable.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
        //        dataTable.Columns["MtrNo"].ColumnName = "MeterNumber";
        //        // dataTable.Columns["InstlType"].ColumnName = "InstallationType";
        //        dataTable.Columns["InstlDate"].ColumnName = "InstallationDate";
        //        dataTable.Columns["IsPrePaid"].ColumnName = "IsPrePaid";
        //        dataTable.Columns["InitialRdngKWH"]!.ColumnName = "InitialReadingKWH";
        //        dataTable.Columns["InitialRdngKVAH"]!.ColumnName = "InitialReadingKVAH";
        //        dataTable.Columns["SnctndLoad"].ColumnName = "SanctionedLoad";
        //        dataTable.Columns["OldMtrNo"].ColumnName = "OldMeterNumber";
        //        dataTable.Columns["RFC"].ColumnName = "ReasonForchange";
        //        dataTable.Columns["InstlRmk"].ColumnName = "InstallationRemark";
        //    }

        //    return dataTable;
        //}
        public DataSet Get(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();
            //---change in NOP
            string query = @"SELECT mi.ConsumNo, mi.MtrNo, Meter.Phase, Meter.CTWC, mi.InstlType,mi.nop as NatureOfPremises, mi.InstlDate, mi.InstledBy, mi.InstlAdds, mi.InstlRmk, mi.SnctndLoad,mi.snctndloadunit, 
                            mi.TrffCtgry, mi.IsPrePaid, mi.RechgAmt, mi.CreatedDate, omd.MtrNo as OldMtrNo, omd.LastRdngDate, omd.RFC, omd.Remark, mi.Latitude, mi.Longitude, mi.NwDvcCode, mi.Pole,
                            mi.consumername,  SubStationName, split_part(mi.NwDvcCode,'/', 1) AS SubStationCode, FeederName, split_part(mi.NwDvcCode,'/', 2) AS FeederCode, DtName,split_part(mi.NwDvcCode,'/', 3) AS DtCode,
                            mi.CTRatio, mi.PTRatio, mi.ExternalCTRatio, mi.ExternalPTRatio, mi.MF, omd.oldmetermake, omd.oldmeterstatus,
                            LEFT(COALESCE(NULLIF(l1_Name, '') || '/', '') || COALESCE(NULLIF(l2_Name, '') || '/', '') || COALESCE(NULLIF(l3_Name, '') || '/', '') || COALESCE(NULLIF(l4_Name, '') || '/', '') || COALESCE(NULLIF(l5_Name, '') || '/', '') || COALESCE(NULLIF(l6_Name, '') || '/', '') || COALESCE(NULLIF(l7_Name, '') || '/', '') || COALESCE(NULLIF(l8_Name, ''), ''),-1 )  AS OfficeHierarchy,
                            dm.typeofdt as DTType,dm.dtcapacity as DTCapacity,fm.typeoffeeder as FeederType
                            FROM Meterinstallation AS mi INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo
                            LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode and mi.ofclhrchy= ss.ofclhrchy
                            LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id =  fm.pss  and mi.ofclhrchy= fm.ofclhrchy
                            LEFT JOIN DtMaster dm ON split_part(mi.NwDvcCode,'/', 3) = dm.DtCode  and mi.ofclhrchy= dm.ofclhrchy 
							LEFT JOIN FeederDtMapping fdm  ON split_part(mi.NwDvcCode,'/', 2) = fdm.FeederCode  AND split_part(mi.NwDvcCode,'/', 3) = fdm.DtCode
                            LEFT JOIN OldMeterDetails AS omd ON omd.NewMtrNo = mi.MtrNo AND Cast(mi.InstlDate as DATE) = Cast(omd.NewMtrInstlDate as DATE)
                            LEFT JOIN Hierarchy ON Hierarchy.Id = mi.OfclHrchy
                            WHERE mi.MtrNo = @meterNumber";



            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@meterNumber", meterNumber);

            DataTable dtInstallation = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtInstallation = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtInstallation?.Rows.Count > 0)
            {

                dtInstallation.TableName = "MeterInstallation";
                dtInstallation.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dtInstallation.Columns["MtrNo"].ColumnName = "MeterNumber";
                dtInstallation.Columns["Phase"].ColumnName = "Phase";
                dtInstallation.Columns["CTWC"].ColumnName = "CTWC";
                dtInstallation.Columns["InstlType"].ColumnName = "InstallationType";
                dtInstallation.Columns["InstlDate"].ColumnName = "InstallationDate";
                dtInstallation.Columns["InstledBy"].ColumnName = "InstalledBy";
                dtInstallation.Columns["InstlAdds"].ColumnName = "InstallationAddress";
                dtInstallation.Columns["InstlRmk"].ColumnName = "InstallationRemark";
                dtInstallation.Columns["SnctndLoad"].ColumnName = "SanctionedLoad";
                dtInstallation.Columns["SnctndLoadUnit"].ColumnName = "snctndloadunit";
                dtInstallation.Columns["TrffCtgry"].ColumnName = "TariffCategory";
                dtInstallation.Columns["IsPrePaid"].ColumnName = "IsPrePaid";
                dtInstallation.Columns["RechgAmt"].ColumnName = "RechargeAmount";
                dtInstallation.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dtInstallation.Columns["OldMtrNo"].ColumnName = "OldMeterNumber";
                dtInstallation.Columns["LastRdngDate"].ColumnName = "LastReadingDate";
                dtInstallation.Columns["RFC"].ColumnName = "ReasonForchange";
                dtInstallation.Columns["Remark"].ColumnName = "OldMeterRemark";
                dtInstallation.Columns["Latitude"].ColumnName = "Latitude";
                dtInstallation.Columns["Longitude"].ColumnName = "Longitude";
                dtInstallation.Columns["NwDvcCode"].ColumnName = "NetworkDeviceCode";
                dtInstallation.Columns["Pole"].ColumnName = "Pole";
                dtInstallation.Columns["OfficeHierarchy"].ColumnName = "OfficeHierarchy";
                dtInstallation.Columns["DTType"].ColumnName = "DTType";
                dtInstallation.Columns["DTCapacity"].ColumnName = "DTCapacity";
                dtInstallation.Columns["FeederType"].ColumnName = "FeederType";
                //Addition of common parameter
                dtInstallation.Columns["consumername"].ColumnName = "consumername";
                //dtInstallation.Columns["newmetermake"].ColumnName = "newmetermake";
                //dtInstallation.Columns["isoldmeterreadingvisible"].ColumnName = "isoldmeterreadingvisible";
                dtInstallation.Columns["oldmetermake"].ColumnName = "oldmetermake";
                dtInstallation.Columns["oldmeterstatus"].ColumnName = "oldmeterstatus";

                dtInstallation.Columns["SubStationName"].ColumnName = "SubStationName";
                dtInstallation.Columns["SubStationCode"].ColumnName = "SubStationCode";
                dtInstallation.Columns["FeederName"].ColumnName = "FeederName";
                dtInstallation.Columns["FeederCode"].ColumnName = "FeederCode";
                dtInstallation.Columns["DtName"].ColumnName = "DtName";
                dtInstallation.Columns["DtCode"].ColumnName = "DtCode";

                dtInstallation.Columns["CTRatio"].ColumnName = "CTRatio";
                dtInstallation.Columns["PTRatio"].ColumnName = "PTRatio";
                dtInstallation.Columns["ExternalCTRatio"].ColumnName = "ExternalCTRatio";
                dtInstallation.Columns["ExternalPTRatio"].ColumnName = "ExternalPTRatio";
                dtInstallation.Columns["MF"].ColumnName = "MF";

                //---change in NOP
                dtInstallation.Columns["NatureOfPremises"].ColumnName = "NatureOfPremises";
                dataset.Tables.Add(dtInstallation);
                dataset.Tables.Add(GetMeterSealsDetail(meterNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterSeals"));
                dataset.Tables.Add(GetMeterReading(meterNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterReadings"));
                dataset.Tables.Add(GetMeterImagesAndVideo(meterNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterImagesAndVideo"));

                if (!string.IsNullOrEmpty(dtInstallation.Rows[0].ReadString("OldMeterNumber")))
                {
                    dataset.Tables.Add(GetMeterSealsDetail(dtInstallation.Rows[0].ReadString("OldMeterNumber"), dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Replacement", "OldMeterSealsDetail"));
                    dataset.Tables.Add(GetMeterReading(dtInstallation.Rows[0].ReadString("OldMeterNumber"), dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Replacement", "OldMeterReadings"));
                    dataset.Tables.Add(GetMeterImagesAndVideo(dtInstallation.Rows[0].ReadString("OldMeterNumber"), dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Replacement", "OldMeterImagesAndVideo"));
                }
            }

            return dataset;
        }
        public DataSet MSEDCL_Get(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();
            //---change in NOP
            string query = @"SELECT mi.ConsumNo, mi.MtrNo, Meter.Phase, Meter.CTWC, mi.InstlType,mi.nop as NatureOfPremises, mi.InstlDate, mi.InstledBy, mi.InstlAdds, mi.InstlRmk, mi.SnctndLoad, 
                             mi.TrffCtgry, mi.IsPrePaid, mi.RechgAmt, mi.CreatedDate, omd.MtrNo as OldMtrNo, omd.LastRdngDate, omd.RFC, omd.Remark, mi.Latitude, mi.Longitude, mi.NwDvcCode, mi.Pole,
                             LEFT(COALESCE(NULLIF(l1_Name, '') || '/', '') || COALESCE(NULLIF(l2_Name, '') || '/', '') || COALESCE(NULLIF(l3_Name, '') || '/', '') || COALESCE(NULLIF(l4_Name, '') || '/', '') || COALESCE(NULLIF(l5_Name, '') || '/', '') || COALESCE(NULLIF(l6_Name, '') || '/', '') || COALESCE(NULLIF(l7_Name, '') || '/', '') || COALESCE(NULLIF(l8_Name, ''), ''),-1 )  AS OfficeHierarchy                            
                             FROM Meterinstallation AS mi Inner Join Meter ON Meter.MtrNo = mi.MtrNo 
                             LEFT JOIN OldMeterDetails AS omd ON omd.NewMtrNo = mi.MtrNo AND Cast(mi.InstlDate as DATE) = Cast(omd.NewMtrInstlDate as DATE)
                             LEFT JOIN Hierarchy ON Hierarchy.Id = mi.OfclHrchy 
                             WHERE mi.MtrNo = @meterNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@meterNumber", meterNumber);

            DataTable dtInstallation = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtInstallation = dataLibrary.SQLGetDataTable(query, parameters);
            }
            if (dtInstallation?.Rows.Count > 0)
            {
                dtInstallation.TableName = "MeterInstallation";
                dtInstallation.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dtInstallation.Columns["MtrNo"].ColumnName = "MeterNumber";
                dtInstallation.Columns["Phase"].ColumnName = "Phase";
                dtInstallation.Columns["CTWC"].ColumnName = "CTWC";
                dtInstallation.Columns["InstlType"].ColumnName = "InstallationType";
                dtInstallation.Columns["InstlDate"].ColumnName = "InstallationDate";
                dtInstallation.Columns["InstledBy"].ColumnName = "InstalledBy";
                dtInstallation.Columns["InstlAdds"].ColumnName = "InstallationAddress";
                dtInstallation.Columns["InstlRmk"].ColumnName = "InstallationRemark";
                dtInstallation.Columns["SnctndLoad"].ColumnName = "SanctionedLoad";
                dtInstallation.Columns["TrffCtgry"].ColumnName = "TariffCategory";
                dtInstallation.Columns["IsPrePaid"].ColumnName = "IsPrePaid";
                dtInstallation.Columns["RechgAmt"].ColumnName = "RechargeAmount";
                dtInstallation.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dtInstallation.Columns["OldMtrNo"].ColumnName = "OldMeterNumber";
                dtInstallation.Columns["LastRdngDate"].ColumnName = "LastReadingDate";
                dtInstallation.Columns["RFC"].ColumnName = "ReasonForchange";
                dtInstallation.Columns["Remark"].ColumnName = "OldMeterRemark";
                dtInstallation.Columns["Latitude"].ColumnName = "Latitude";
                dtInstallation.Columns["Longitude"].ColumnName = "Longitude";
                dtInstallation.Columns["NwDvcCode"].ColumnName = "NetworkDeviceCode";
                dtInstallation.Columns["Pole"].ColumnName = "Pole";
                dtInstallation.Columns["OfficeHierarchy"].ColumnName = "OfficeHierarchy";
                dtInstallation.Columns["NatureOfPremises"].ColumnName = "NatureOfPremises";
                dataset.Tables.Add(dtInstallation);
                dataset.Tables.Add(GetMeterSealsDetail(meterNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterSeals"));
                dataset.Tables.Add(GetMeterReading(meterNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterReadings"));
                dataset.Tables.Add(GetMeterImagesAndVideo(meterNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterImagesAndVideo"));
                dataset.Tables.Add(GetMeterInstallation_MSEDCL(meterNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "MeterIntallation_MSEDCL"));
                if (!string.IsNullOrEmpty(dtInstallation.Rows[0].ReadString("OldMeterNumber")))
                {
                    dataset.Tables.Add(GetMeterSealsDetail(dtInstallation.Rows[0].ReadString("OldMeterNumber"), dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Replacement", "OldMeterSealsDetail"));
                    dataset.Tables.Add(GetMeterReading(dtInstallation.Rows[0].ReadString("OldMeterNumber"), dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Replacement", "OldMeterReadings"));
                    dataset.Tables.Add(GetMeterImagesAndVideo(dtInstallation.Rows[0].ReadString("OldMeterNumber"), dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Replacement", "OldMeterImagesAndVideo"));
                }
            }
            return dataset;
        }
        public DataSet GetInstallatedMeterDetails(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();

            string query = @"SELECT mi.ConsumNo, mi.MtrNo, Meter.Phase, Meter.CTWC, mi.InstlType,mi.nop as NatureOfPremises, mi.InstlDate, mi.InstledBy, mi.InstlAdds, mi.InstlRmk, mi.SnctndLoad, 
                             mi.TrffCtgry, mi.IsPrePaid, mi.RechgAmt, mi.CreatedDate, mi.Latitude, mi.Longitude, mi.NwDvcCode, 
                             LEFT(COALESCE(NULLIF(l1, '') || '/', '') || COALESCE(NULLIF(l2, '') || '/', '') || COALESCE(NULLIF(l3, '') || '/', '') || COALESCE(NULLIF(l4, '') || '/', '') || COALESCE(NULLIF(l5, '') || '/', '') || COALESCE(NULLIF(l6, '') || '/', '') || COALESCE(NULLIF(l7, '') || '/', '') || COALESCE(NULLIF(l8, ''), ''),-1 )  AS OfficeHierarchy  
                             FROM Meterinstallation AS mi Inner Join Meter ON Meter.MtrNo = mi.MtrNo 
                             LEFT JOIN Hierarchy ON Hierarchy.Id = mi.OfclHrchy WHERE mi.MtrNo = @meterNumber";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@meterNumber", meterNumber);
            DataTable dtInstallation = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtInstallation = dataLibrary.SQLGetDataTable(query, parameters);
            }
            if (dtInstallation?.Rows.Count > 0)
            {
                dtInstallation.TableName = "MeterInstallation";
                dtInstallation.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dtInstallation.Columns["MtrNo"].ColumnName = "MeterNumber";
                dtInstallation.Columns["Phase"].ColumnName = "Phase";
                dtInstallation.Columns["CTWC"].ColumnName = "CTWC";
                dtInstallation.Columns["InstlType"].ColumnName = "InstallationType";
                dtInstallation.Columns["InstlDate"].ColumnName = "InstallationDate";
                dtInstallation.Columns["InstledBy"].ColumnName = "InstalledBy";
                dtInstallation.Columns["InstlAdds"].ColumnName = "InstallationAddress";
                dtInstallation.Columns["InstlRmk"].ColumnName = "InstallationRemark";
                dtInstallation.Columns["SnctndLoad"].ColumnName = "SanctionedLoad";
                dtInstallation.Columns["TrffCtgry"].ColumnName = "TariffCategory";
                dtInstallation.Columns["IsPrePaid"].ColumnName = "IsPrePaid";
                dtInstallation.Columns["RechgAmt"].ColumnName = "RechargeAmount";
                dtInstallation.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dtInstallation.Columns["Latitude"].ColumnName = "Latitude";
                dtInstallation.Columns["Longitude"].ColumnName = "Longitude";
                dtInstallation.Columns["NwDvcCode"].ColumnName = "NetworkDeviceCode";
                dtInstallation.Columns["OfficeHierarchy"].ColumnName = "OfficeHierarchy";
                dtInstallation.Columns["NatureOfPremises"].ColumnName = "NatureOfPremises";
                dataset.Tables.Add(dtInstallation);
                dataset.Tables.Add(GetMeterSealsDetail(meterNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterSeals"));
                dataset.Tables.Add(GetMeterReading(meterNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterReadings"));
                dataset.Tables.Add(GetMeterImagesAndVideo(meterNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterImagesAndVideo"));
            }
            return dataset;
        }
        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            ParameterCollection parameters = new ParameterCollection();

            string query = $@"SELECT DISTINCT ConsumNo, MI.MtrNo, InstlType FROM Meterinstallation MI INNER JOIN Meter ON Meter.MtrNo = MI.MtrNo ";

            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("consumerNumber", out string consumerNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += $" ConsumNo {DataLibraryHelper.CaseInsensitiveLike()} @ConsumNo";
                    parameters.Add("@ConsumNo", $"%{consumerNumber}%");
                }

                if (rangeRequest.Search.TryGetValue("meterNumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" MI.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                }

                if (rangeRequest.Search.TryGetValue("instlType", out string instlType))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" InstlType {DataLibraryHelper.CaseInsensitiveLike()} @InstlType";
                    parameters.Add("@InstlType", $"%{instlType}%");
                }
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            query = PaginationQuery(query, "ConsumNo", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["ConsumNo"].ColumnName = "consumerNumber";
                dataTable.Columns["MtrNo"].ColumnName = "meterNumber";
                dataTable.Columns["InstlType"].ColumnName = "instlType";
            }

            return dataTable;
        }
        public DataTable SelectConsumer(string consumerNumber)
        {
            string query = $@"SELECT KNo FROM Consumer WHERE KNo {DataLibraryHelper.CaseInsensitiveLike()} @KNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@KNo", $"%{consumerNumber}%");

            DataTable dataTable = null;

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
        public DataTable GetInstallatedMetersByConsumerNumber(string consumerNumber)
        {
            DataTable dtInstallation = null;
            //---change in NOP --default
            string query = @"SELECT mi.ConsumNo, mi.MtrNo, mi.InstlType,mi.nop as NatureOfPremises,Meter.Phase, Meter.CTWC, mi.InstlDate, mi.InstlAdds, mi.SnctndLoad,
                            (SELECT ReadingValue FROM MeterReading WHERE MtrNo = mi.MtrNo AND Event = 'Installation' AND Cast(EventDate as DATE) = 
                            Cast(mi.InstlDate as DATE) AND ReadingType = 'readingkWh' LIMIT 1 ) AS InitialReadingkWh,
                            'kWh' as ReadingType, mi.IsPrePaid, mi.RechgAmt FROM Meterinstallation 
                            AS mi Inner Join Meter ON Meter.MtrNo = mi.MtrNo WHERE mi.ConsumNo = @ConsumNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ConsumNo", consumerNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtInstallation = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtInstallation?.Rows.Count > 0)
            {//---change in NOP --default
                dtInstallation.TableName = "MeterInstallation";
                dtInstallation.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dtInstallation.Columns["MtrNo"].ColumnName = "MeterNumber";
                dtInstallation.Columns["Phase"].ColumnName = "Phase";
                dtInstallation.Columns["CTWC"].ColumnName = "CTWC";
                dtInstallation.Columns["InstlType"].ColumnName = "ConnectionType";
                dtInstallation.Columns["InstlDate"].ColumnName = "InstallationDate";
                dtInstallation.Columns["InstlAdds"].ColumnName = "InstallationAddress";
                dtInstallation.Columns["SnctndLoad"].ColumnName = "SanctionLoad";
                dtInstallation.Columns["InitialReadingkWh"].ColumnName = "InitialReadingkWh";
                dtInstallation.Columns["ReadingType"].ColumnName = "ReadingType";
                dtInstallation.Columns["IsPrePaid"].ColumnName = "IsPrePaid";
                dtInstallation.Columns["RechgAmt"].ColumnName = "Recharges";
                //---change in NOP
                dtInstallation.Columns["NatureOfPremises"].ColumnName = "NatureOfPremises";
            }

            return dtInstallation;
        }
        public DataTable GetInstallatedMeters(List<string> meterNumbers)
        {
            DataTable dtInstallation = null;
            //---change in NOP -- default
            string query = @$"SELECT mi.ConsumNo, mi.MtrNo, mi.InstlType,mi.nop as NatureOfPremises,Meter.Phase, Meter.CTWC, mi.InstlDate, mi.InstlAdds, mi.SnctndLoad,
                            (SELECT ReadingValue FROM MeterReading WHERE MtrNo = mi.MtrNo AND Event = 'Installation' AND Cast(EventDate as DATE) = 
                            Cast(mi.InstlDate as DATE) AND ReadingType = 'readingkWh' LIMIT 1 ) AS InitialReadingkWh,
                            'kWh' as ReadingType, mi.IsPrePaid, mi.RechgAmt FROM Meterinstallation 
                            AS mi Inner Join Meter ON Meter.MtrNo = mi.MtrNo WHERE mi.MtrNo in ({string.Join(",", meterNumbers.Select(x => $"'{x}'"))})";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtInstallation = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dtInstallation?.Rows.Count > 0)
            {//---change in NOP--default
                dtInstallation.TableName = "MeterInstallation";
                dtInstallation.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dtInstallation.Columns["MtrNo"].ColumnName = "MeterNumber";
                dtInstallation.Columns["Phase"].ColumnName = "Phase";
                dtInstallation.Columns["CTWC"].ColumnName = "CTWC";
                dtInstallation.Columns["InstlType"].ColumnName = "ConnectionType";
                dtInstallation.Columns["InstlDate"].ColumnName = "InstallationDate";
                dtInstallation.Columns["InstlAdds"].ColumnName = "InstallationAddress";
                dtInstallation.Columns["SnctndLoad"].ColumnName = "SanctionLoad";
                dtInstallation.Columns["InitialReadingkWh"].ColumnName = "InitialReadingkWh";
                dtInstallation.Columns["ReadingType"].ColumnName = "ReadingType";
                dtInstallation.Columns["IsPrePaid"].ColumnName = "IsPrePaid";
                dtInstallation.Columns["RechgAmt"].ColumnName = "Recharges";
                //---change in NOP
                dtInstallation.Columns["NatureOfPremises"].ColumnName = "NatureOfPremises";
            }

            return dtInstallation;
        }


        public string Add(MeterInstallation installationDetails, string updateStatus, int? officeHierarchyId, int? netHierarchyId, int tenantID, int userID)
        {
            int identity = -1;
            string errorMessage = "";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.ExecuteInTransaction((helper, transaction) =>
                {
                    string checkQuery = "SELECT createdby FROM meterinstallation WHERE MtrNo = @MtrNo";

                    ParameterCollection checkParams = new ParameterCollection();
                    checkParams.Add("@MtrNo", installationDetails.MeterNumber);

                    object createdByResult = helper.ExecuteScalar(checkQuery, checkParams, transaction);

                    bool isUpdateRequired = false;

                    if (createdByResult != null && createdByResult != DBNull.Value)
                    {
                        if (Convert.ToString(createdByResult) == "-1")
                        {
                            isUpdateRequired = true;
                        }
                    }

                    string sqlQuery = "";


                    if (isUpdateRequired)
                    {
                        sqlQuery = @"UPDATE MeterInstallation SET 
                        ConsumNo=@ConsumNo,
                        InstlType=@InstlType,
                        InstlDate=@InstlDate,
                        InstledBy=@InstledBy,
                        InstlAdds=@InstlAdds,
                        InstlRmk=@InstlRmk,
                        SnctndLoad=@SnctndLoad,
                        TrffCtgry=@TrffCtgry,
                        IsPrePaid=@IsPrePaid,
                        RechgAmt=@RechgAmt,
                        Latitude=@Latitude,
                        Longitude=@Longitude,
                        NwDvcCode=@NwDvcCode,
                        Pole=@Pole,
                        OfclHrchy=@OfclHrchy,
                        nop=@nop,
                        consumername=@consumername,
                        mf=@mf,
                        ctratio=@ctratio,
                        ptratio=@ptratio,
                        externalctratio=@externalctratio,
                        externalptratio=@externalptratio,
                        extension=@extension,
                        meteringmode=@meteringmode,
                        nethrchy=@nethrchy,
                        CreatedDate=@CreatedDate,
                        CreatedBy=@CreatedBy
                        WHERE MtrNo=@MtrNo";
                    }
                    else
                    {
                        sqlQuery = @"INSERT INTO MeterInstallation(ConsumNo, MtrNo, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, SnctndLoad, TrffCtgry,
                                IsPrePaid, RechgAmt, Latitude, Longitude, NwDvcCode, Pole, OfclHrchy, nop, CreatedDate, CreatedBy,consumername,mf
                                ,ctratio, ptratio, externalctratio, externalptratio, extension,meteringmode,nethrchy
                                ) 
                                VALUES(@ConsumNo, @MtrNo, @InstlType, @InstlDate, @InstledBy, @InstlAdds,
                                @InstlRmk, @SnctndLoad, @TrffCtgry, @IsPrePaid, @RechgAmt, @Latitude, @Longitude, @NwDvcCode, @Pole, @OfclHrchy, @nop, @CreatedDate, @CreatedBy,@consumername,@mf
                                ,@ctratio, @ptratio, @externalctratio, @externalptratio, @extension, @meteringmode,@nethrchy
                                )";
                    }
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@ConsumNo", installationDetails.ConsumerNumber);
                    parameters.Add("@MtrNo", installationDetails.MeterNumber);
                    parameters.Add("@InstlType", installationDetails.InstallationType);
                    parameters.Add<DateTime>("@InstlDate", installationDetails.InstallationDate);
                    parameters.Add("@InstledBy", installationDetails.InstalledBy);
                    parameters.Add("@InstlAdds", installationDetails.InstallationAddress);
                    parameters.Add("@InstlRmk", installationDetails.InstallationRemark);
                    parameters.Add<Decimal>("@SnctndLoad", installationDetails.SanctionedLoad);
                    parameters.Add("@TrffCtgry", installationDetails.TariffCategory);
                    parameters.Add<bool>("@IsPrePaid", installationDetails.IsPrePaid);
                    parameters.Add<Decimal>("@RechgAmt", installationDetails.RechargeAmount);
                    parameters.Add<Decimal>("@Latitude", installationDetails.Latitude);
                    parameters.Add<Decimal>("@Longitude", installationDetails.Longitude);
                    parameters.Add("@NwDvcCode", installationDetails.NetworkDeviceCode);
                    parameters.Add("@Pole", installationDetails.Pole);
                    parameters.Add<int>("@OfclHrchy", officeHierarchyId);
                    parameters.Add<int>("@nethrchy", netHierarchyId);
                    parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                    parameters.Add<int>("@CreatedBy", userID);
                    parameters.Add("@nop", installationDetails.NatureOfPremises);
                    //parameters.Add<DateTime>("@readingdate", installationDetails.Readingdate);
                    parameters.Add("@mf", installationDetails.MF);
                    parameters.Add("@consumername", installationDetails.ConsumerName);
                    parameters.Add("@ctratio", installationDetails.CTRatio);
                    parameters.Add("@ptratio", installationDetails.PTRatio);
                    parameters.Add("@externalctratio", installationDetails.ExternalCTRatio);
                    parameters.Add("@externalptratio", installationDetails.ExternalPTRatio);
                    parameters.Add("@extension", installationDetails.Extension);
                    parameters.Add("@meteringmode", installationDetails.MeteringMode);

                    identity = Convert.ToInt32(helper.SQLExecuteNonQueryTranscation(sqlQuery, parameters, true, transaction));

                    //Part of same transaction
                    if (identity > 0)
                    {
                        PostInstallationOperation(installationDetails, updateStatus, tenantID, userID, helper, transaction);
                    }

                });
                //add record in service_connection and MI_history 
                var response = AddMeterInstallationAsync(installationDetails, "ADD", dataLibrary);

                //stop calling the following in case of check meter, pole meter, sub meter
                if ((installationDetails.MeterRole != MeterRole.CheckMeter)
                    || (installationDetails.MeterRole != MeterRole.PoleMeter)
                    || (installationDetails.MeterRole != MeterRole.SubMeter)
                    )
                {
                    try
                    {
                        // 3. MCO or SM Logic if required
                        var extensionObj = JObject.Parse(installationDetails.Extension);
                        var sourceValue = extensionObj.Properties()
                            .FirstOrDefault(p => string.Equals(p.Name, "source", StringComparison.OrdinalIgnoreCase))
                            ?.Value?.ToString();

                        var isSMtoSM = extensionObj.Properties()
                            .FirstOrDefault(p => string.Equals(p.Name, "IsSMtoSM", StringComparison.OrdinalIgnoreCase))
                            ?.Value?.ToString();

                        if (_mapper.IsAllowedAMISPCode(sysConfiguration.AMISPCode))
                        {
                            if (!string.IsNullOrEmpty(sourceValue) && sourceValue == "NSC")
                            {
                                try
                                {
                                    var payload = _mapper.Map(installationDetails);
                                    SendMeterInstallation(payload); // You may handle exceptions here too if critical
                                }
                                catch (Exception ex)
                                {
                                    SaveNSCFailedLogs(installationDetails, sourceValue, ex.ToString());
                                }

                            }
                            else if (!string.IsNullOrEmpty(sourceValue) && string.Equals(sourceValue, "STS", StringComparison.OrdinalIgnoreCase))
                            {
                            }
                            else if (isSMtoSM?.Equals("true", StringComparison.OrdinalIgnoreCase) == true)
                            {
                                errorMessage = UpdateInitialMasterOperationSM(installationDetails.MeterNumber);
                            }
                            else
                            {
                                errorMessage = UpdateInitialMasterOperation(installationDetails.MeterNumber);
                            }
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }

            return identity.ToString();
        }

        public void SaveNSCFailedLogs(MeterInstallation installationDetails, string source, string exceptionMessage)
        {
            string sqlQuery = @" INSERT INTO nsc_cases_failed_logs ( meterno, appid, source, exception, createddate )  VALUES ( @meterno, @appid, @source, @exception, @createddate );";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@meterno", installationDetails.MeterNumber);
            parameters.Add("@appid", installationDetails.ConsumerNumber);
            parameters.Add("@source", source);
            parameters.Add("@exception", exceptionMessage);
            parameters.Add<DateTime>("@createddate", DateTime.Now);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }
        }
        public void PostInstallationOperation(MeterInstallation installationDetails, string updateStatus, int tenantID, int userID, DataLibraryHelper lib, NpgsqlTransaction transaction)
        {
            // 1. Update MeterStatus, Meter, and AllocatedMeters in a single SQL batch
            string sqlQuery = @"
                                    INSERT INTO MeterStatus(MtrNo, MtrStatus, Rmks, CreatedDate, CreatedBy) 
                                    VALUES (@MtrNo, @MtrStatus, @MtrStatus, @CreatedDate, @CreatedBy);
                                    
                                    UPDATE Meter 
                                    SET MtrStatus = @MtrStatus, Rmks = @MtrStatus , meter_condition_id=@meter_condition_id
                                    WHERE MtrNo = @MtrNo;
                                    
                                    UPDATE AllocatedMeters 
                                    SET CmpnyName = 'Utility', 
                                        WrkType = (SELECT WrkType FROM Vendor WHERE CmpnyName = 'Utility'), 
                                        AllocateDate = @CreatedDate 
                                    WHERE MtrNo = @MtrNo;
                                  ";
            var parameters = new ParameterCollection();
            parameters.Add("@MtrNo", installationDetails.MeterNumber);
            parameters.Add("@MtrStatus", updateStatus);
            parameters.Add("@CreatedDate", DateTime.Now);
            parameters.Add("@CreatedBy", userID);
            parameters.Add("@meter_condition_id", (short)MeterCondition.Active);// Installed and in use

            lib.SQLExecuteNonQueryTranscation(sqlQuery, parameters, false, transaction);

            // 2. Seals, Images, Video, Readings
            AddMeterSealsT(installationDetails.MeterNumber, installationDetails.MeterSealNumbers, "Installation", installationDetails.InstallationDate, lib, transaction);
            AddMeterImagesT(installationDetails.MeterNumber, installationDetails.MeterImages, "Installation", installationDetails.InstallationDate, lib, transaction);

            if (installationDetails.MeterVideo != null)
            {
                var video = new Dictionary<string, UploadedFile> { { "Video", installationDetails.MeterVideo } };
                AddMeterImagesT(installationDetails.MeterNumber, video, "Installation", installationDetails.InstallationDate, lib, transaction);
            }

            AddMeterReadingsT(installationDetails.MeterNumber, installationDetails.MeterInitialReadings, "Installation", installationDetails.InstallationDate, lib, transaction);

            // 3. Handle Old Meter Details
            if (installationDetails.IsOldMeterDetails && !string.IsNullOrEmpty(installationDetails.OldMeterNumber))
            {
                try
                {
                    var extensionObj = JObject.Parse(installationDetails.Extension ?? "{}");
                    var isSMtoSM = extensionObj.Properties()
                        .FirstOrDefault(p => string.Equals(p.Name, "IsSMtoSM", StringComparison.OrdinalIgnoreCase))
                        ?.Value?.ToString();

                    if (!string.IsNullOrEmpty(isSMtoSM) && isSMtoSM.Equals("true", StringComparison.OrdinalIgnoreCase))
                    {
                        var info = RfcCodeLookup.GetByCode(installationDetails.ReasonForChange);
                        string eventName = info?.OldMeterStatusEvent ?? string.Empty;

                        if (info != null)
                        {
                            installationDetails.OldMeterStatus = info.MeterStatus;
                        }

                        AddOldSMtoSMReplacementDetailsT(installationDetails, eventName, tenantID, userID, lib, transaction);
                    }
                    else
                    {
                        AddOldMeterDetailsT(installationDetails, userID, lib, transaction);
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception("Failed:" + ex?.Message, ex);
                }
            }
        }

        private void AddOldSMtoSMReplacementDetailsT(
    MeterInstallation meterInstallation,
    string replacementStatus,
    int tenantID,
    int userID,
    DataLibraryHelper lib,
    NpgsqlTransaction transaction)
        {
            if (meterInstallation.IsOldMeterDetails && !string.IsNullOrEmpty(meterInstallation.OldMeterNumber))
            {

                string query = @"
              INSERT INTO OldMeterDetails (ConsumNo, MtrNo, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, SnctndLoad, 
                  trffctgry, IsPrePaid, RechgAmt, ReplcDate, LastRdngDate, RFC, Remark, NewMtrNo, NewMtrInstlDate, CreatedDate, CreatedBy, nop, oldmeterstatus, OfclHrchy, nwdvccode, latitude, longitude, oldmetermake,
                  pole,wardno,grampanchyaat,consumername,meteringmode,mf,
                  ctratio,ptratio,externalctratio,externalptratio,extension,connload,loadcode,snctndloadunit,external_ct_ratio,external_pt_ratio,ct_ratio, pt_ratio)
              SELECT ConsumNo, MtrNo, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, SnctndLoad, trffctgry, IsPrePaid, RechgAmt, 
                  @ReplcDate, @LastRdngDate, @RFC, @Remark, @NewMtrNo, @NewMtrInstlDate, @CreatedDate, @CreatedBy, nop, @oldmeterstatus, OfclHrchy, nwdvccode, latitude, longitude, @oldMeterMake,
                  pole,wardno,grampanchyaat,consumername,meteringmode,mf,
                  ctratio,ptratio,externalctratio,externalptratio,extension,connload,loadcode,snctndloadunit,external_ct_ratio,external_pt_ratio,ct_ratio, pt_ratio
              FROM MeterInstallation WHERE MtrNo = @MtrNo;
              
              DELETE FROM MeterInstallation WHERE mtrno = @mtrno; ";

                var parameters = new ParameterCollection();
                parameters.Add("@MtrNo", meterInstallation.OldMeterNumber);
                parameters.Add("@ReplcDate", meterInstallation.InstallationDate);
                parameters.Add("@LastRdngDate", meterInstallation.LastReadingDate);
                parameters.Add("@RFC", meterInstallation.ReasonForChange);
                parameters.Add("@Remark", meterInstallation.OldMeterRemarks);
                parameters.Add("@NewMtrNo", meterInstallation.MeterNumber);
                parameters.Add("@oldmeterstatus", meterInstallation.OldMeterStatus);
                parameters.Add<DateTime>("@NewMtrInstlDate", meterInstallation.InstallationDate);
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                parameters.Add<int>("@CreatedBy", userID);
                parameters.Add("@oldMeterMake", meterInstallation.OldMeterMake);

                int identity = Convert.ToInt32(lib.SQLExecuteNonQueryTranscation(query, parameters, false, transaction));

                if (identity > 0)
                {
                    PostReplacementOperationT(meterInstallation, replacementStatus, tenantID, userID, lib, transaction);
                }
            }
        }

        private void PostReplacementOperationT(
    MeterInstallation meterInstallation,
    string replacementStatus,
    int tenantID,
    int userID,
    DataLibraryHelper lib,
    NpgsqlTransaction transaction)
        {
            string sqlQuery = @"
        INSERT INTO MeterStatus(MtrNo, MtrStatus, Rmks, CreatedDate, CreatedBy) 
        VALUES (@MtrNo, @MtrStatus, @MtrStatus, @CreatedDate, @CreatedBy);

        UPDATE Meter SET MtrStatus = @MtrStatus, Rmks = @Rmks 
        WHERE MtrNo = @MtrNo ";

            var parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterInstallation.OldMeterNumber);
            parameters.Add("@MtrStatus", replacementStatus);
            parameters.Add("@Rmks", replacementStatus);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            lib.SQLExecuteNonQueryTranscation(sqlQuery, parameters, false, transaction);

            // Add readings, images, seals
            AddMeterSealsT(meterInstallation.OldMeterNumber, meterInstallation.OldMeterSealNumbers, "Replacement", meterInstallation.InstallationDate, lib, transaction);
            AddMeterImagesT(meterInstallation.OldMeterNumber, meterInstallation.OldMeterImages, "Replacement", meterInstallation.InstallationDate, lib, transaction);
            AddMeterReadingsT(meterInstallation.OldMeterNumber, meterInstallation.OldMeterReadings, "Replacement", meterInstallation.InstallationDate, lib, transaction);

            if (meterInstallation.OldMeterVideo != null)
            {
                var video = new Dictionary<string, UploadedFile> { { "Video", meterInstallation.OldMeterVideo } };
                AddMeterImagesT(meterInstallation.OldMeterNumber, video, "Replacement", meterInstallation.InstallationDate, lib, transaction);
            }
        }


        private void AddMeterImagesT(string meterNumber, Dictionary<string, UploadedFile> uploadedImages, string eventType, DateTime? eventDate, DataLibraryHelper lib, NpgsqlTransaction transaction)
        {
            if (uploadedImages == null || uploadedImages.Count == 0) return;

            string sqlQuery = @"INSERT INTO MeterImage(MtrNo, MtrImg, ImgType, Event, EventDate, CreatedDate) 
                        VALUES(@MtrNo, @MtrImg, @ImgType, @Event, @EventDate, @CreatedDate)";

            foreach (var image in uploadedImages)
            {
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@MtrNo", meterNumber);
                parameters.Add("@MtrImg", image.Value?.FileName);
                parameters.Add("@ImgType", image.Key);
                parameters.Add("@Event", eventType);
                parameters.Add<DateTime>("@EventDate", eventDate);
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                lib.SQLExecuteNonQueryTranscation(sqlQuery, parameters, true, transaction);
            }
        }

        private void AddMeterSealsT(string meterNumber, List<MeterSealDetails> meterSeals, string eventType, DateTime? eventDate, DataLibraryHelper lib, NpgsqlTransaction transaction)
        {
            if (meterSeals == null || !meterSeals.IsNotNullAndDBNull()) return;

            string sqlQuery = @"INSERT INTO MeterSealDetails (MtrNo, Sealtype, SealName, SealValue, Event, EventDate, CreatedDate) 
                        VALUES(@MtrNo, @Sealtype, @SealName, @SealValue, @Event, @EventDate, @CreatedDate)";

            foreach (var seal in meterSeals)
            {
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@MtrNo", meterNumber);
                parameters.Add("@SealType", seal.SealType);
                parameters.Add("@SealName", seal.SealName);
                //parameters.Add("@SealValue", seal.SealValue);
                parameters.Add("@SealValue", seal.SealValue?.Trim().Replace(" ", ""));
                parameters.Add("@Event", eventType);
                parameters.Add<DateTime>("@EventDate", eventDate);
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                lib.SQLExecuteNonQueryTranscation(sqlQuery, parameters, true, transaction);
            }
        }

        private void AddMeterReadingsT(string meterNumber, List<MeterReading> meterReadings, string eventType, DateTime? eventDate, DataLibraryHelper lib, NpgsqlTransaction transaction)
        {
            if (meterReadings == null) return;

            string sqlQuery = @"INSERT INTO MeterReading (MtrNo, ReadingType, ReadingValue, unit, Event, EventDate, CreatedDate) 
                        VALUES(@MtrNo, @ReadingType, @ReadingValue, @unit, @Event, @EventDate, @CreatedDate)";

            foreach (var reading in meterReadings)
            {
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@MtrNo", meterNumber);
                parameters.Add("@ReadingType", reading.ReadingType);
                parameters.Add<Decimal>("@ReadingValue", reading.ReadingValue);
                parameters.Add("@unit", null);
                parameters.Add("@Event", eventType);
                parameters.Add<DateTime>("@EventDate", eventDate);
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                lib.SQLExecuteNonQueryTranscation(sqlQuery, parameters, true, transaction);
            }
        }

        private void AddOldMeterDetailsT(MeterInstallation meterInstallation, int userID, DataLibraryHelper lib, NpgsqlTransaction transaction)
        {
            string sqlQuery = @"
                               INSERT INTO OldMeterDetails (
                                   ConsumNo, MtrNo, ReplcDate, LastRdngDate, RFC, Remark, 
                                   NewMtrNo, NewMtrInstlDate, CreatedDate, CreatedBy, oldmetermake, oldmeterstatus
                               )
                               VALUES (
                                   @ConsumNo, @MtrNo, @ReplcDate, @LastRdngDate, @Rfc, @Remark, 
                                   @NewMtrNo, @NewMtrInstlDate, @CreatedDate, @CreatedBy, @oldmetermake, @oldmeterstatus
                               ) ";

            var parameters = new ParameterCollection();
            parameters.Add("@ConsumNo", meterInstallation.ConsumerNumber);
            parameters.Add("@MtrNo", meterInstallation.OldMeterNumber);
            parameters.Add("@ReplcDate", meterInstallation.InstallationDate);
            parameters.Add("@LastRdngDate", meterInstallation.LastReadingDate);
            parameters.Add("@Rfc", meterInstallation.ReasonForChange);
            parameters.Add("@Remark", meterInstallation.OldMeterRemarks);
            parameters.Add("@NewMtrNo", meterInstallation.MeterNumber);
            parameters.Add<DateTime>("@NewMtrInstlDate", meterInstallation.InstallationDate);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add("@oldmetermake", meterInstallation.OldMeterMake);
            parameters.Add("@oldmeterstatus", meterInstallation.OldMeterStatus);

            int identity = Convert.ToInt32(lib.SQLExecuteNonQueryTranscation(sqlQuery, parameters, true, transaction));

            if (identity > 0)
            {
                AddMeterSealsT(meterInstallation.OldMeterNumber, meterInstallation.OldMeterSealNumbers, "Replacement", meterInstallation.InstallationDate, lib, transaction);
                AddMeterImagesT(meterInstallation.OldMeterNumber, meterInstallation.OldMeterImages, "Replacement", meterInstallation.InstallationDate, lib, transaction);

                if (meterInstallation.IsOLDMeterReadingVisible == true)
                {
                    AddMeterReadingsT(meterInstallation.OldMeterNumber, meterInstallation.OldMeterReadings, "Replacement", meterInstallation.InstallationDate, lib, transaction);
                }

                if (meterInstallation.OldMeterVideo != null)
                {
                    var video = new Dictionary<string, UploadedFile> { { "Video", meterInstallation.OldMeterVideo } };
                    AddMeterImagesT(meterInstallation.OldMeterNumber, video, "Replacement", meterInstallation.InstallationDate, lib, transaction);
                }
            }
        }

        private void AddMeterReadings(string meterNumber, List<MeterReading> meterReadings, string eventType, DateTime? eventDate)
        {
            if (meterReadings != null)
            {
                string sqlQuery = @"INSERT INTO MeterReading (MtrNo, ReadingType, ReadingValue, unit, Event, EventDate, CreatedDate) 
                                    VALUES(@MtrNo, @ReadingType, @ReadingValue, @unit, @Event, @EventDate, @CreatedDate)";

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var reading in meterReadings)
                    {
                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@MtrNo", meterNumber);
                        parameters.Add("@ReadingType", reading.ReadingType);
                        parameters.Add<Decimal>("@ReadingValue", reading.ReadingValue);
                        parameters.Add("@unit", null);
                        parameters.Add("@Event", eventType);
                        parameters.Add<DateTime>("@EventDate", eventDate);
                        parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                        dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                    }
                }
            }
        }
        private void AddMeterSeals(string meterNumber, List<MeterSealDetails> meterSeals, string eventType, DateTime? eventDate)
        {
            string sqlQuery = @"INSERT INTO MeterSealDetails (MtrNo, Sealtype, SealName, SealValue, Event, EventDate, CreatedDate) 
                                VALUES(@MtrNo, @Sealtype, @SealName, @SealValue, @Event, @EventDate, @CreatedDate)";

            if (meterSeals != null)
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var meterseals in meterSeals)
                    {
                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@MtrNo", meterNumber);
                        parameters.Add("@SealType", meterseals.SealType);
                        parameters.Add("@SealName", meterseals.SealName);
                        parameters.Add("@SealValue", meterseals.SealValue);
                        parameters.Add("@Event", eventType);
                        parameters.Add<DateTime>("@EventDate", eventDate);
                        parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                        if (meterSeals != null && meterSeals.IsNotNullAndDBNull())
                        {
                            dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                        }

                    }
                }
            }
        }
        private void AddMeterImages(string meterNumber, Dictionary<string, UploadedFile> uploadedImages, string eventType, DateTime? eventDate)
        {
            string sqlQuery = @"INSERT INTO MeterImage(MtrNo, MtrImg, ImgType, Event, EventDate, CreatedDate) VALUES(@MtrNo, @MtrImg, @ImgType, @Event, @EventDate, @CreatedDate)";

            if (uploadedImages != null && uploadedImages.Count > 0)
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var images in uploadedImages)
                    {
                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@MtrNo", meterNumber);
                        parameters.Add("@MtrImg", images.Value?.FileName);
                        parameters.Add("@ImgType", images.Key);
                        parameters.Add("@Event", eventType);
                        parameters.Add<DateTime>("@EventDate", eventDate);
                        parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                        dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                    }
                }
            }
        }
        private DataTable GetMeterSealsDetail(string meterNumber, DateTime eventDate, string eventType, string table)
        {
            DataTable dataTable = null;

            string query = @"SELECT SealType, SealName, SealValue FROM MeterSealDetails WHERE SealValue is not null AND MtrNo = @MeterNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@EventDate as DATE)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);
            parameters.Add("@Event", eventType);
            parameters.Add<DateTime>("@EventDate", eventDate);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = table;
                dataTable.Columns["SealType"].ColumnName = "SealType";
                dataTable.Columns["SealName"].ColumnName = "SealName";
                dataTable.Columns["SealValue"].ColumnName = "SealValue";
            }

            return dataTable;
        }


        private void AddOldMeterDetails(MeterInstallation meterInstallation, int userID)
        {
            int identity = -1;

            string sqlQuery = @"INSERT INTO OldMeterDetails (ConsumNo, MtrNo, ReplcDate, LastRdngDate, RFC, Remark, NewMtrNo, NewMtrInstlDate, CreatedDate, CreatedBy, oldmetermake, oldmeterstatus)
                                    VALUES(@ConsumNo, @MtrNo, @ReplcDate, @LastRdngDate, @Rfc, @Remark, @NewMtrNo, @NewMtrInstlDate,  @CreatedDate, @CreatedBy, @oldmetermake, @oldmeterstatus)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ConsumNo", meterInstallation.ConsumerNumber);
            parameters.Add("@MtrNo", meterInstallation.OldMeterNumber);
            parameters.Add("@ReplcDate", meterInstallation.InstallationDate);
            parameters.Add("@LastRdngDate", meterInstallation.LastReadingDate);
            parameters.Add("@Rfc", meterInstallation.ReasonForChange);
            parameters.Add("@Remark", meterInstallation.OldMeterRemarks);
            parameters.Add("@NewMtrNo", meterInstallation.MeterNumber);
            //parameters.Add("@source", meterInstallation.Source);
            parameters.Add<DateTime>("@NewMtrInstlDate", meterInstallation.InstallationDate);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add("@oldmetermake", meterInstallation.OldMeterMake);
            parameters.Add("@oldmeterstatus", meterInstallation.OldMeterStatus);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
            }

            if (identity > 0)
            {

                AddMeterSeals(meterInstallation.OldMeterNumber, meterInstallation.OldMeterSealNumbers, "Replacement", meterInstallation.InstallationDate);
                AddMeterImages(meterInstallation.OldMeterNumber, meterInstallation.OldMeterImages, "Replacement", meterInstallation.InstallationDate);
                if (meterInstallation.IsOLDMeterReadingVisible == true)
                {
                    AddMeterReadings(meterInstallation.OldMeterNumber, meterInstallation.OldMeterReadings, "Replacement", meterInstallation.InstallationDate);
                }
                Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
                video.Add("Video", meterInstallation.OldMeterVideo);
                AddMeterImages(meterInstallation.OldMeterNumber, video, "Replacement", meterInstallation.InstallationDate);
            }
        }

        #region Mapper
        //NSC: Calling mapper class 
        public void SendMeterInstallation(MeterInstallationPayload payload)
        {
            _mapper.SendMeterInstallation(payload);
        }

        public void RetryFailedRecords(string changeType, string targetUrl, string authType, string authValue, Func<string, HttpRequestMessage> requestBuilder = null, int? syncCount = 3)
        {
            _mapper.RetryFailedRecords(changeType, targetUrl, authType, authValue, requestBuilder, syncCount);
        }
        #endregion
        #region NSCFailedCases
        public DataTable GetNSCFailedMeters()
        {
            string query = @"
        SELECT meterno
        FROM nsc_cases_failed_logs
        WHERE status = 'Error'
        ORDER BY createddate
        LIMIT 5";

            ParameterCollection parameters = new ParameterCollection();

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                return dataLibrary.SQLGetDataTable(query, parameters);
            }
        }
        public NSCCommunicationResponse GenerateNSCCommunicationLog(string meterNumber)
        {
            string query = @" SELECT * FROM fn_generate_nsc_communicationlog(@meternumber)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@meternumber", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                DataTable dt = dataLibrary.SQLGetDataTable(query, parameters);

                if (dt != null && dt.Rows.Count > 0)
                {
                    return new NSCCommunicationResponse
                    {
                        Status = Convert.ToString(dt.Rows[0]["status"]),
                        Message = Convert.ToString(dt.Rows[0]["message"]),
                        AppId = Convert.ToString(dt.Rows[0]["appid"])
                    };
                }

                return new NSCCommunicationResponse
                {
                    Status = "FAILED",
                    Message = "No response returned from function.",
                    AppId = string.Empty
                };
            }
        }
        public void UpdateNSCFailedLog(string appId, string status, string message)
        {
            string query = @"
                             UPDATE nsc_cases_failed_logs
                             SET
                                 status = @status,
                                 messageerror = @message,
                                 updatedon = NOW()
                             WHERE appid = @appid";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@status", status);
            parameters.Add("@message", message);
            parameters.Add("@appid", appId);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(query, parameters, false);
            }
        }
        public void UpdateNSCFailedLogByMeter(string meterNumber, string status, string message)
        {
            string query = @"
                        UPDATE nsc_cases_failed_logs
                        SET
                            status = @status,
                            messageerror = @message,
                            updatedon = NOW()
                        WHERE meterno = @meterno";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@status", status);
            parameters.Add("@message", message);
            parameters.Add("@meterno", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(query, parameters, false);
            }
        }

        #endregion

        public string UpdateInitialMasterOperation(string MeterNumber)
        {
            string operationStatus = ""; // Initialize operationStatus with an empty string

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@meternumber", MeterNumber);
            //parameters.Add("@operationstatus", operationStatus); // Pass operationStatus as a parameter

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    var result = dataLibrary.SQLExecuteStoreProcedure("public.proc_postsyncwithmco", parameters, true);
                    SuccessResponse data = JsonSerializer.Deserialize<SuccessResponse>(Convert.ToString(result));
                    operationStatus = data.Message;
                }
                catch (Exception ex)
                {
                    operationStatus = ex.Message;
                }
            }
            return operationStatus;
        }
        public string UpdateInitialMasterOperationSM(string MeterNumber)
        {
            string operationStatus = ""; // Initialize operationStatus with an empty string

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@meternumber", MeterNumber);
            //parameters.Add("@operationstatus", operationStatus); // Pass operationStatus as a parameter

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    var result = dataLibrary.SQLExecuteStoreProcedure("public.proc_postsyncwithmcosm", parameters, true);
                    SuccessResponse data = JsonSerializer.Deserialize<SuccessResponse>(Convert.ToString(result));
                    operationStatus = data.Message;
                }
                catch (Exception ex)
                {
                    operationStatus = ex.Message;
                }
            }
            return operationStatus;
        }
        public string MSEDCL_Add(MeterInstallation_MSEDCL installationDetails_MSEDCL, string updateStatus, int? officeHierarchyId, int? netHierarchyId, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO public.meterinstallation_msedcl( mtrno, bu, geographicalareatype, meterinstallationtype, feeder_dtc_meter_flag, add_replace_flag, ctpt_flag, meter_type_id, mf, digits, install_by, initial_reading_date, scheme_code, scheme_name,
                                meter_phase_id, meter_amp, lab_no, testing_date, received_date, created_by, created_date, updated_by, updated_date, from_bu, to_bu, from_town_id, to_town_id, meter_ct_ratio, meter_pt_ratio, import_export, meter_at_ehvside, meter_install_from, 
                                unit_of_measurement, check_meter_flag, within_guarantee, reusable_meter, source, remarks, material_code, emf, oldmetermake,connected_ct_ratio, connected_pt_ratio, reading_at_disconn_imp, reading_at_disconn_exp, assessment_imp, assessment_exp, consumption_at_disconn_imp, 
                                consumption_at_disconn_exp, replaced_by_reference, meter_status_at_disconn, old_connected_ct_ratio, old_connected_pt_ratio, old_calculated_mf, ct_replaced_by, ct_replaced_date, createdby, createddate, updatedby, updateddate, status, dtc_capacity)
	                            VALUES (@mtrno, @bu, @geographicalareatype, @meterinstallationtype, @feeder_dtc_meter_flag, @add_replace_flag, @ctpt_flag, @meter_type_id, @mf, @digits, @install_by, @initial_reading_date, @scheme_code, @scheme_name, @meter_phase_id, 
                                @meter_amp, @lab_no, @testing_date, @received_date, @created_by, @created_date, @updated_by, @updated_date, @from_bu, @to_bu, @from_town_id, @to_town_id, @meter_ct_ratio, @meter_pt_ratio, @import_export, @meter_at_ehvside, @meter_install_from, 
                                @unit_of_measurement, @check_meter_flag, @within_guarantee, @reusable_meter, @source, @remarks, @material_code, @emf, @oldmetermake, @connected_ct_ratio, @connected_pt_ratio, @reading_at_disconn_imp, @reading_at_disconn_exp, @assessment_imp, @assessment_exp, 
                                @consumption_at_disconn_imp, @consumption_at_disconn_exp, @replaced_by_reference, @meter_status_at_disconn, @old_connected_ct_ratio, @old_connected_pt_ratio, @old_calculated_mf, 
                                @ct_replaced_by, @ct_replaced_date, @createdby, @createddate, @updatedby, @updateddate, @status, @dtc_capacity) ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@mtrno", installationDetails_MSEDCL.MeterNumber);
            parameters.Add("@bu", installationDetails_MSEDCL.BU);
            parameters.Add("@geographicalareatype", installationDetails_MSEDCL.GeographicalAreaType);
            parameters.Add("@meterinstallationtype", installationDetails_MSEDCL.MeterInstallationType);
            parameters.Add("@feeder_dtc_meter_flag", installationDetails_MSEDCL.Feeder_dtc_meter_flag);
            parameters.Add("@add_replace_flag", installationDetails_MSEDCL.Add_replace_flag);
            parameters.Add("@ctpt_flag", installationDetails_MSEDCL.Ctpt_flag);
            parameters.Add("@meter_type_id", installationDetails_MSEDCL.Meter_type_id);
            parameters.Add("@mf", installationDetails_MSEDCL.MF);
            parameters.Add("@digits", installationDetails_MSEDCL.Digits);
            parameters.Add("@install_by", installationDetails_MSEDCL.Install_by);
            parameters.Add("@initial_reading_date", installationDetails_MSEDCL.Initial_reading_date);
            parameters.Add("@scheme_code", installationDetails_MSEDCL.Scheme_code);
            parameters.Add("@scheme_name", installationDetails_MSEDCL.Scheme_name);
            parameters.Add("@meter_phase_id", installationDetails_MSEDCL.Meter_phase_id);
            parameters.Add("@meter_amp", installationDetails_MSEDCL.Meter_amp);
            parameters.Add("@lab_no", installationDetails_MSEDCL.Lab_no);
            parameters.Add("@testing_date", installationDetails_MSEDCL.Testing_date);
            parameters.Add("@received_date", installationDetails_MSEDCL.Received_date);
            parameters.Add("@created_by", installationDetails_MSEDCL.Created_by);
            parameters.Add("@created_date", installationDetails_MSEDCL.Created_date);
            parameters.Add("@updated_by", installationDetails_MSEDCL.Updated_by);
            parameters.Add("@updated_date", installationDetails_MSEDCL.Updated_date);
            parameters.Add("@from_bu", installationDetails_MSEDCL.From_bu);
            parameters.Add("@to_bu", installationDetails_MSEDCL.To_bu);
            parameters.Add("@from_town_id", installationDetails_MSEDCL.From_town_id);
            parameters.Add("@to_town_id", installationDetails_MSEDCL.To_town_id);
            parameters.Add("@meter_ct_ratio", installationDetails_MSEDCL.Meter_ct_ratio);
            parameters.Add("@meter_pt_ratio", installationDetails_MSEDCL.Meter_pt_ratio);
            parameters.Add("@import_export", installationDetails_MSEDCL.Import_export);
            parameters.Add("@meter_at_ehvside", installationDetails_MSEDCL.Meter_at_ehvside);
            parameters.Add("@meter_install_from", installationDetails_MSEDCL.Meter_install_from);
            parameters.Add("@unit_of_measurement", installationDetails_MSEDCL.Unit_of_measurement);
            parameters.Add("@check_meter_flag", installationDetails_MSEDCL.Check_meter_flag);
            parameters.Add("@within_guarantee", installationDetails_MSEDCL.Within_guarantee);
            parameters.Add("@reusable_meter", installationDetails_MSEDCL.Reusable_meter);
            parameters.Add("@source", installationDetails_MSEDCL.Source);
            parameters.Add("@remarks", installationDetails_MSEDCL.Remarks);
            parameters.Add("@material_code", installationDetails_MSEDCL.Material_code);
            parameters.Add("@emf", installationDetails_MSEDCL.Emf);
            parameters.Add("@oldmetermake", installationDetails_MSEDCL.Oldmetermake);
            parameters.Add("@connected_ct_ratio", installationDetails_MSEDCL.Connected_ct_ratio);
            parameters.Add("@connected_pt_ratio", installationDetails_MSEDCL.Connected_pt_ratio);
            parameters.Add("@reading_at_disconn_imp", installationDetails_MSEDCL.Reading_at_disconn_Imp);
            parameters.Add("@reading_at_disconn_exp", installationDetails_MSEDCL.Reading_at_disconn_Exp);
            parameters.Add("@assessment_imp", installationDetails_MSEDCL.Assessment_Imp);
            parameters.Add("@assessment_exp", installationDetails_MSEDCL.Assessment_Exp);
            parameters.Add("@consumption_at_disconn_imp", installationDetails_MSEDCL.Consumption_at_disconn_Imp);
            parameters.Add("@consumption_at_disconn_exp", installationDetails_MSEDCL.Consumption_at_disconn_Exp);
            parameters.Add("@replaced_by_reference", installationDetails_MSEDCL.Replaced_by_reference);
            parameters.Add("@meter_status_at_disconn", installationDetails_MSEDCL.Meter_status_at_disconn);
            parameters.Add("@old_connected_ct_ratio", installationDetails_MSEDCL.Old_connected_ct_ratio);
            parameters.Add("@old_connected_pt_ratio", installationDetails_MSEDCL.Old_connected_pt_ratio);
            parameters.Add("@old_calculated_mf", installationDetails_MSEDCL.Old_calculated_mf);
            parameters.Add("@ct_replaced_by", installationDetails_MSEDCL.Ct_replaced_by);
            parameters.Add("@ct_replaced_date", installationDetails_MSEDCL.Ct_replaced_date);
            parameters.Add("@createdby", userID);
            parameters.Add("@createddate", DateTime.Now);
            parameters.Add("@updatedby", userID);
            parameters.Add("@updateddate", DateTime.Now);
            parameters.Add("@status", "RECEIVED");
            parameters.Add("@dtc_capacity", installationDetails_MSEDCL.DTC_CAPACITY);


            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }
            if (identity > 0)
            {
                AddCommonMeterInstallation(installationDetails_MSEDCL, updateStatus, officeHierarchyId, netHierarchyId, tenantID, userID);
            }
            if (identity > 0)
            {
                MSEDCL_PostInstallationOpration(installationDetails_MSEDCL, updateStatus, tenantID, userID);
                if (installationDetails_MSEDCL.InstallationType == "DT Meter")
                {
                    UpdateDTMaster_MSEDCL(installationDetails_MSEDCL, officeHierarchyId);
                }
            }
            if (identity > 0)
            {
                try
                {
                    if (installationDetails_MSEDCL.InstallationType == "Feeder Meter")
                    {
                        MSEDCL_M_Feeder(installationDetails_MSEDCL, tenantID, userID);
                    }
                    else if (installationDetails_MSEDCL.InstallationType == "DT Meter")
                    {
                        MSEDCL_M_DT(installationDetails_MSEDCL, tenantID, userID);
                    }
                }
                catch (Exception)
                {

                }
            }

            return identity.ToString();
        }

        /// <summary>
        /// update for MeterInstallation 
        /// </summary>
        /// <param name="installationDetails"></param>
        /// <param name="tenantID"></param>
        /// <param name="userID"></param>
        /// <returns></returns>
        public object UpdateObject(MeterInstallation installationDetails, int tenantID, int userID)
        {
            bool result = true;



            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                var param = new ParameterCollection();
                param.Add("@p_data", JsonSerializer.Serialize(installationDetails, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = true
                }));
                return dataLibrary.ExecuteScalarWithoutTransaction("select public.process_meter_installation_details(cast(@p_data as jsonb))", param);
            }

            return null;
        }

        public void MSEDCL_PostInstallationOpration(MeterInstallation_MSEDCL installationDetails, string updateStatus, int tenantID, int userID)
        {
            string sqlQuery = @"INSERT INTO MeterStatus(MtrNo, MtrStatus, Rmks, CreatedDate, CreatedBy) 
                                Values (@MtrNo, @MtrStatus , @MtrStatus, @CreatedDate, @CreatedBy);
                                UPDATE Meter SET MtrStatus = @MtrStatus, Rmks = @MtrStatus WHERE mtrno = @mtrno;
                                UPDATE AllocatedMeters SET CmpnyName = 'Utility' , WrkType = (SELECT WrkType FROM Vendor Where CmpnyName = 'Utility'), 
                                AllocateDate = @CreatedDate WHERE MtrNo = @MtrNo;";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", installationDetails.MeterNumber);
            parameters.Add("@MtrStatus", updateStatus);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }

            AddMeterSeals(installationDetails.MeterNumber, installationDetails.MeterSealNumbers, "Installation", installationDetails.InstallationDate);
            AddMeterImages(installationDetails.MeterNumber, installationDetails.MeterImages, "Installation", installationDetails.InstallationDate);
            Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
            video.Add("Video", installationDetails.MeterVideo);
            AddMeterImages(installationDetails.MeterNumber, video, "Installation", installationDetails.InstallationDate);
            AddMeterReadings(installationDetails.MeterNumber, installationDetails.MeterInitialReadings, "Installation", installationDetails.InstallationDate);
            if (installationDetails.IsOldMeterDetails && !string.IsNullOrEmpty(installationDetails.OldMeterNumber))
            {
                MSEDCL_AddOldMeterDetails(installationDetails, userID);

            }
        }
        public string MSEDCL_M_Feeder(MeterInstallation_MSEDCL installationDetails_MSEDCL, int tenantID, int userID)
        {
            int identity = -1;  
            string newRequestID = null;
            ParameterCollection parameters1 = new ParameterCollection();
            // Retrieve the current maximum requestid from the database
            string maxRequestIDQuery = "SELECT MAX(request_id) FROM public.feeder_MSEDCL";
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                object result = dataLibrary.ExecuteScalar(maxRequestIDQuery, parameters1);
                if (result != null && result != DBNull.Value)
                {
                    string maxRequestID = result.ToString();
                    if (!string.IsNullOrEmpty(maxRequestID) && maxRequestID.StartsWith("REQ"))
                    {
                        // Extract the numerical part and increment it
                        int numericPart = int.Parse(maxRequestID.Substring(3));
                        numericPart++;
                        newRequestID = "REQ" + numericPart.ToString();
                    }
                }
            }
            // If no requestid found or maxRequestID was null, start with REQ1
            if (string.IsNullOrEmpty(newRequestID))
            {
                newRequestID = "REQ1";
            }

            string sqlQuery = @"INSERT INTO public.feeder_msedcl(
                             bu, substation_code, feeder_code, feeder_name, feeder_type, feeder_commissioning_date, feeder_voltage_level, feeder_merc_flag, feeder_status_flag,createdby,createddate)
                            VALUES(@bu,@substation_code,@feeder_code,@feeder_name,@feeder_type,@feeder_commissioning_date,@feeder_voltage_level,@feeder_merc_flag,@feeder_status_flag,@createdby,@createddate) ";
            ParameterCollection parameters = new ParameterCollection();

            //parameters.Add("@request_id", newRequestID);
            parameters.Add("@bu", installationDetails_MSEDCL.BU);
            string[] ndwcode = installationDetails_MSEDCL.NetworkDeviceCode.Split(new[] { '/' });
            parameters.Add("@substation_code", ndwcode[0]);
            parameters.Add("@feeder_code", ndwcode[1]);
            parameters.Add("@feeder_name", installationDetails_MSEDCL.Feeder_name);
            parameters.Add("@feeder_type", installationDetails_MSEDCL.Feeder_type);
            parameters.Add("@feeder_commissioning_date", installationDetails_MSEDCL.Feeder_commissioning_date);
            parameters.Add("@feeder_voltage_level", installationDetails_MSEDCL.Feeder_voltage_level);
            parameters.Add("@feeder_merc_flag", installationDetails_MSEDCL.Feeder_merc_flag);
            parameters.Add("@feeder_status_flag", "N");
            parameters.Add("@createdby", userID.ToString());
            parameters.Add("@createddate", DateTime.Now);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }
            return identity.ToString();
        }
        public string MSEDCL_M_DT(MeterInstallation_MSEDCL installationDetails_MSEDCL, int tenantID, int userID)
        {
            int identity = -1;
            string newRequestID = null;
            ParameterCollection parameters1 = new ParameterCollection();
            // Retrieve the current maximum requestid from the database
            string maxRequestIDQuery = "SELECT MAX(request_id) FROM public.dt_msedcl";
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                object result = dataLibrary.ExecuteScalar(maxRequestIDQuery, parameters1);
                if (result != null && result != DBNull.Value)
                {
                    string maxRequestID = result.ToString();
                    if (!string.IsNullOrEmpty(maxRequestID) && maxRequestID.StartsWith("REQ"))
                    {
                        // Extract the numerical part and increment it
                        int numericPart = int.Parse(maxRequestID.Substring(3));
                        numericPart++;
                        newRequestID = "REQ" + numericPart.ToString();
                    }
                }
            }
            // If no requestid found or maxRequestID was null, start with REQ1
            if (string.IsNullOrEmpty(newRequestID))
            {
                newRequestID = "REQ1";
            }

            string sqlQuery = @"INSERT INTO public.dt_msedcl(bu, substation_code, feeder_code, dtc_code, dtc_name, dtc_commissioning_date, dtc_capacity, dtc_phase, dtc_type, dtc_census_villlage_code, dtc_lat, dtc_long, status_flag,createdby,createddate)
	                            VALUES (@bu, @substation_code, @feeder_code, @dtc_code, @dtc_name, @dtc_commissioning_date, @dtc_capacity, @dtc_phase, @dtc_type, @dtc_census_villlage_code, @dtc_lat, @dtc_long, @status_flag,@createdby,@createddate) ";
            ParameterCollection parameters = new ParameterCollection();

            //parameters.Add("@request_id", newRequestID);
            parameters.Add("@bu", installationDetails_MSEDCL.BU);
            string[] ndwcode = installationDetails_MSEDCL.NetworkDeviceCode.Split(new[] { '/' });
            parameters.Add("@substation_code", ndwcode[0]);
            parameters.Add("@feeder_code", ndwcode[1]);
            parameters.Add("@dtc_code", ndwcode[2]);
            parameters.Add("@dtc_name", installationDetails_MSEDCL.DTC_NAME);
            parameters.Add("@dtc_commissioning_date", installationDetails_MSEDCL.DTC_COMMISSIONING_DATE);
            parameters.Add("@dtc_phase", installationDetails_MSEDCL.DTC_PHASE);
            parameters.Add("@dtc_type", installationDetails_MSEDCL.DTC_TYPE);
            parameters.Add("@dtc_census_villlage_code", installationDetails_MSEDCL.DTC_CENSUS_VILLLAGE_CODE);
            parameters.Add("@dtc_capacity", installationDetails_MSEDCL.DTC_CAPACITY);
            parameters.Add<Decimal>("@dtc_lat", installationDetails_MSEDCL.Latitude);
            parameters.Add<Decimal>("@dtc_long", installationDetails_MSEDCL.Longitude);
            parameters.Add("@status_flag", "N");
            parameters.Add("@createdby", "1");
            parameters.Add("@createddate", DateTime.Now);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }
            return identity.ToString();
        }
        public void AddCommonMeterInstallation(MeterInstallation_MSEDCL installationDetails_MSEDCL, string updateStatus, int? officeHierarchyId, int? netHierarchyId, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO meterinstallation 
                     (consumno,mtrno, instldate, instltype,latitude, longitude, nwdvccode, ofclhrchy,nethrchy, nop, createdby,createddate,consumername, instledby,instlrmk,mf ,ctratio, ptratio, externalctratio, externalptratio) 
                     VALUES (@consumerNumber, @meterNumber, @installationDate, @instltype, @latitude, @longitude, @networkDeviceCode, @officeHierarchy,@nethrchy, @nop,  @createdBy,@createdDate,@consumername, @instledby,@instlrmk,@mf ,@ctratio, @ptratio, @externalctratio, @externalptratio)";

            ParameterCollection Parameters = new ParameterCollection();

            Parameters.Add("@consumerNumber", installationDetails_MSEDCL.ConsumerNumber);
            Parameters.Add("@meterNumber", installationDetails_MSEDCL.MeterNumber);
            Parameters.Add("@installationDate", installationDetails_MSEDCL.InstallationDate);
            Parameters.Add("@instltype", installationDetails_MSEDCL.InstallationType);
            Parameters.Add("@latitude", installationDetails_MSEDCL.Latitude);
            Parameters.Add("@longitude", installationDetails_MSEDCL.Longitude);
            Parameters.Add("@networkDeviceCode", installationDetails_MSEDCL.NetworkDeviceCode);
            Parameters.Add("@officeHierarchy", officeHierarchyId);
            Parameters.Add("@nethrchy", netHierarchyId);
            Parameters.Add("@nop", installationDetails_MSEDCL.NatureOfPremises);
            Parameters.Add("@createdby", userID);
            Parameters.Add("@createddate", DateTime.Now);
            Parameters.Add("@instledby", installationDetails_MSEDCL.Install_by);
            Parameters.Add("@instlrmk", installationDetails_MSEDCL.Remarks);
            Parameters.Add("@consumername", installationDetails_MSEDCL.ConsumerName);
            Parameters.Add("@mf", installationDetails_MSEDCL.MF);
            Parameters.Add("@ctratio", installationDetails_MSEDCL.Meter_ct_ratio);
            Parameters.Add("@ptratio", installationDetails_MSEDCL.Meter_pt_ratio);
            Parameters.Add("@externalctratio", installationDetails_MSEDCL.Connected_ct_ratio);
            Parameters.Add("@externalptratio", installationDetails_MSEDCL.Connected_pt_ratio);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, Parameters, true));
                //add record in service_connection and MI_history 
                var response = AddMeterInstallationAsync(new MeterInstallation
                {
                    ConsumerNumber = installationDetails_MSEDCL.ConsumerNumber,
                    ConsumerUAN = installationDetails_MSEDCL.ConsumerUAN,
                    MeterNumber = installationDetails_MSEDCL.MeterNumber,
                    MeterRole = installationDetails_MSEDCL.MeterRole,
                    MeterRoleId = installationDetails_MSEDCL.MeterRoleId,
                    IsInserted = installationDetails_MSEDCL.IsInserted,
                    ReasonForChange = installationDetails_MSEDCL.ReasonForChange,
                    InstallationType = installationDetails_MSEDCL.InstallationType,
                    OldMeterNumber = installationDetails_MSEDCL.OldMeterNumber,
                    MF = Convert.ToDecimal(installationDetails_MSEDCL.MF),
                    CTRatio = installationDetails_MSEDCL.Meter_ct_ratio,
                    PTRatio = installationDetails_MSEDCL.Meter_pt_ratio,
                    Extension = JsonSerializer.Serialize(installationDetails_MSEDCL.Extension)
                }, "ADD", dataLibrary);
            }

        }


        //TODO: for oldmeterdetails
        private void AddOldSMtoSMReplacementDetails(MeterInstallation meterInstallation, string replacementStatus, int tenantID, int userID)
        {
            if (meterInstallation.IsOldMeterDetails && !string.IsNullOrEmpty(meterInstallation.OldMeterNumber))
            {
                int identity = -1;

                string query = @"INSERT INTO OldMeterDetails (ConsumNo, MtrNo, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, SnctndLoad, 
                                 trffctgry, IsPrePaid, RechgAmt, ReplcDate, LastRdngDate, RFC, Remark, NewMtrNo, NewMtrInstlDate, CreatedDate, CreatedBy,nop,oldmeterstatus,OfclHrchy,nwdvccode,latitude, longitude)
                                 SELECT ConsumNo, MtrNo, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, SnctndLoad, trffctgry, IsPrePaid, RechgAmt, 
                                 @ReplcDate, @LastRdngDate, @RFC, @Remark, @NewMtrNo, @NewMtrInstlDate, @CreatedDate, @CreatedBy, nop ,@oldmeterstatus,OfclHrchy,nwdvccode,latitude, longitude
                                 FROM MeterInstallation WHERE MtrNo = @MtrNo;
                                 DELETE FROM MeterInstallation WHERE mtrno = @mtrno";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@MtrNo", meterInstallation.OldMeterNumber);
                parameters.Add("@ReplcDate", meterInstallation.InstallationDate);
                parameters.Add("@LastRdngDate", meterInstallation.LastReadingDate);
                parameters.Add("@Rfc", meterInstallation.ReasonForChange);
                parameters.Add("@Remark", meterInstallation.OldMeterRemarks);
                parameters.Add("@NewMtrNo", meterInstallation.MeterNumber);
                //oldmeterstatus added for SM to SM as per RFC
                parameters.Add("@oldmeterstatus", meterInstallation.OldMeterStatus);
                parameters.Add<DateTime>("@NewMtrInstlDate", meterInstallation.InstallationDate);
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                parameters.Add<int>("@CreatedBy", userID);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(query, parameters, true));
                }

                if (identity > 0)
                {
                    PostReplacementOperation(meterInstallation, replacementStatus, tenantID, userID);
                }
            }
        }
        public void PostReplacementOperation(MeterInstallation meterInstallation, string replacementStatus, int tenantID, int userID)
        {
            string sqlQuery = @"INSERT INTO MeterStatus(MtrNo, MtrStatus, Rmks, CreatedDate, CreatedBy) Values (@MtrNo, @MtrStatus, @MtrStatus, @CreatedDate, @CreatedBy);
                                UPDATE Meter SET MtrStatus = @MtrStatus, Rmks = @Rmks WHERE mtrno = @mtrno;";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterInstallation.OldMeterNumber);
            parameters.Add("@MtrStatus", replacementStatus);
            parameters.Add("@Rmks", replacementStatus);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }

            AddMeterSeals(meterInstallation.OldMeterNumber, meterInstallation.OldMeterSealNumbers, "Replacement", meterInstallation.InstallationDate);
            AddMeterImages(meterInstallation.OldMeterNumber, meterInstallation.OldMeterImages, "Replacement", meterInstallation.InstallationDate);
            AddMeterReadings(meterInstallation.OldMeterNumber, meterInstallation.OldMeterReadings, "Replacement", meterInstallation.InstallationDate);
            Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
            video.Add("Video", meterInstallation.OldMeterVideo);
            AddMeterImages(meterInstallation.OldMeterNumber, video, "Replacement", meterInstallation.InstallationDate);
        }
        private void MSEDCL_AddOldMeterDetails(MeterInstallation_MSEDCL meterInstallation, int userID)
        {
            int identity = -1;

            string sqlQuery = @"INSERT INTO OldMeterDetails (ConsumNo, MtrNo, ReplcDate, LastRdngDate, RFC, Remark, NewMtrNo, NewMtrInstlDate, CreatedDate, CreatedBy, oldmetermake, oldmeterstatus)
                                    VALUES(@ConsumNo, @MtrNo, @ReplcDate, @LastRdngDate, @Rfc, @Remark, @NewMtrNo, @NewMtrInstlDate, @CreatedDate, @CreatedBy, @oldmetermake, @oldmeterstatus)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ConsumNo", meterInstallation.ConsumerNumber);
            parameters.Add("@MtrNo", meterInstallation.OldMeterNumber);
            parameters.Add("@ReplcDate", meterInstallation.InstallationDate);
            parameters.Add("@LastRdngDate", meterInstallation.LastReadingDate);
            parameters.Add("@Rfc", meterInstallation.ReasonForChange);
            parameters.Add("@Remark", meterInstallation.OldMeterRemarks);
            parameters.Add("@NewMtrNo", meterInstallation.MeterNumber);
            parameters.Add<DateTime>("@NewMtrInstlDate", meterInstallation.InstallationDate);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add("@oldmetermake", meterInstallation.Oldmetermake);
            parameters.Add("@oldmeterstatus", meterInstallation.OldMeterStatus);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            if (identity > 0)
            {
                AddMeterSeals(meterInstallation.OldMeterNumber, meterInstallation.OldMeterSealNumbers, "Replacement", meterInstallation.InstallationDate);
                AddMeterImages(meterInstallation.OldMeterNumber, meterInstallation.OldMeterImages, "Replacement", meterInstallation.InstallationDate);
                if (meterInstallation.IsOLDMeterReadingVisible == true)
                {
                    AddMeterReadings(meterInstallation.OldMeterNumber, meterInstallation.OldMeterReadings, "Replacement", meterInstallation.InstallationDate);
                }
                Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
                video.Add("Video", meterInstallation.OldMeterVideo);
                AddMeterImages(meterInstallation.OldMeterNumber, video, "Replacement", meterInstallation.InstallationDate);
            }
        }
        private void UpdateOldMeterDetails(MeterInstallation meterInstallation, int userID)
        {
            int identity = -1;

            string sqlQuery = @"UPDATE OldMeterDetails SET LastRdngDate = @LastRdngDate,  RFC = @Rfc, Remark = @Remark,oldmetermake=@oldmetermake, oldmeterstatus=@oldmeterstatus WHERE MtrNo = @MtrNo AND 
                                ConsumNo = @ConsumNo AND Newmtrno = @NewMtrNo AND NewMtrInstlDate = @NewMtrInstlDate;
                                DELETE FROM MeterReading WHERE MtrNo = @MtrNo AND Event = @Event AND Cast(EventDate as DATE) = Cast(@NewMtrInstlDate as DATE);
                                DELETE FROM MeterSealDetails WHERE MtrNo = @MtrNo AND Event = @Event AND Cast(EventDate as DATE) = Cast(@NewMtrInstlDate as DATE);
                                DELETE FROM MeterImage WHERE MtrNo = @MtrNo AND Event = @Event AND Cast(EventDate as DATE) = Cast(@NewMtrInstlDate as DATE)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ConsumNo", meterInstallation.ConsumerNumber);
            parameters.Add("@MtrNo", meterInstallation.OldMeterNumber);
            parameters.Add("@LastRdngDate", meterInstallation.LastReadingDate);
            parameters.Add("@Rfc", meterInstallation.ReasonForChange);
            parameters.Add("@Remark", meterInstallation.OldMeterRemarks);
            parameters.Add("@NewMtrNo", meterInstallation.MeterNumber);
            parameters.Add<DateTime>("@NewMtrInstlDate", meterInstallation.InstallationDate);
            parameters.Add("@Event", "Replacement");
            parameters.Add("@oldmetermake", meterInstallation.OldMeterMake);
            parameters.Add("@oldmeterstatus", meterInstallation.OldMeterStatus);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
            }

            if (identity > 0)
            {
                AddMeterSeals(meterInstallation.OldMeterNumber, meterInstallation.OldMeterSealNumbers, "Replacement", meterInstallation.InstallationDate);
                AddMeterImages(meterInstallation.OldMeterNumber, meterInstallation.OldMeterImages, "Replacement", meterInstallation.InstallationDate);
                AddMeterReadings(meterInstallation.OldMeterNumber, meterInstallation.OldMeterReadings, "Replacement", meterInstallation.InstallationDate);
                Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
                video.Add("Video", meterInstallation.OldMeterVideo);
                AddMeterImages(meterInstallation.OldMeterNumber, video, "Replacement", meterInstallation.InstallationDate);
            }
        }






        private DataTable GetMeterInstallation_MSEDCL(string meterNumber, DateTime eventDate, string eventType, string table)
        {
            DataTable dataTable = null;

            string query = @"SELECT BU, MeterInstallationType, GeographicalAreaType, Add_Replace_Flag, CTPT_Flag, Meter_Type_Id, 
                             Scheme_Code, Scheme_Name, Meter_AMP, Meter_CT_Ratio, Meter_PT_Ratio, Connected_CT_Ratio, Connected_PT_Ratio From meterinstallation_msedcl Where MtrNo = @MeterNumber ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = table;
                dataTable.Columns["BU"].ColumnName = "BU";
                dataTable.Columns["MeterInstallationType"].ColumnName = "MeterInstallationType";
                dataTable.Columns["GeographicalAreaType"].ColumnName = "GeographicalAreaType";
                dataTable.Columns["Add_Replace_Flag"].ColumnName = "Add_Replace_Flag";
                dataTable.Columns["CTPT_Flag"].ColumnName = "CTPT_Flag";
                dataTable.Columns["Meter_Type_Id"].ColumnName = "Meter_Type_Id";
                dataTable.Columns["Scheme_Code"].ColumnName = "Scheme_Code";
                dataTable.Columns["Scheme_Name"].ColumnName = "Scheme_Name";
                dataTable.Columns["Meter_AMP"].ColumnName = "Meter_AMP";
                dataTable.Columns["Meter_CT_Ratio"].ColumnName = "Meter_CT_Ratio";
                dataTable.Columns["Meter_PT_Ratio"].ColumnName = "Meter_PT_Ratio";
                dataTable.Columns["Connected_CT_Ratio"].ColumnName = "Connected_CT_Ratio";
                dataTable.Columns["Connected_PT_Ratio"].ColumnName = "Connected_PT_Ratio";
            }

            return dataTable;
        }
        private DataTable GetMeterReading(string meterNumber, DateTime eventDate, string eventType, string table)
        {
            DataTable dataTable = null;

            string query = @"SELECT ReadingType, ReadingValue FROM MeterReading WHERE ReadingValue is not null AND MtrNo = @MeterNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@EventDate as DATE)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);
            parameters.Add("@Event", eventType);
            parameters.Add<DateTime>("@EventDate", eventDate);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = table;
                dataTable.Columns["ReadingType"].ColumnName = "ReadingType";
                dataTable.Columns["ReadingValue"].ColumnName = "ReadingValue";
            }

            return dataTable;
        }
        private DataTable GetMeterImagesAndVideo(string meterNumber, DateTime eventDate, string eventType, string table)
        {
            DataTable dataTable = null;

            string query = @"SELECT MtrImg, ImgType, FilePath FROM MeterImage INNER JOIN File ON File.FileName = MtrImg  WHERE MtrImg is not null AND 
                             MtrNo = @MeterNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@EventDate as DATE) AND (File.FileType = @Image OR File.FileType = @Video)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);
            parameters.Add("@Event", eventType);
            parameters.Add<DateTime>("@EventDate", eventDate);

            if (eventType == "Installation")
            {
                parameters.Add("@Image", "installationmeterimage");
                parameters.Add("@Video", "installationmetervideo");
            }
            else
            {
                parameters.Add("@Image", "oldmeterimage");
                parameters.Add("@Video", "oldmetervideo");
            }

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = table;
                dataTable.Columns["MtrImg"].ColumnName = "FileName";
                dataTable.Columns["ImgType"].ColumnName = "FileType";
                dataTable.Columns["FilePath"].ColumnName = "FilePath";
            }

            return dataTable;
        }
        public string DTCmaster(DTCmaster_msedcl dtcmaster, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = string.Empty;
            string description_error = string.Empty;
            ParameterCollection parameters = new ParameterCollection();
            if (dtcmaster.STATUS_FLAG.ToLower() == "n")
            {
                sqlQuery = @"INSERT INTO public.dt_msedcl(request_id, bu,substation_code, feeder_code, dtc_code, dtc_name, dtc_commissioning_date, dtc_capacity, dtc_phase, dtc_type, dtc_census_villlage_code, dtc_lat, dtc_long, status_flag, createdby, createddate)
                  VALUES(@request_id,@bu,@substation_code,@feeder_code,@dtc_code,@dtc_name,@dtc_commissioning_date,@dtc_capacity,@dtc_phase,@dtc_type,@dtc_census_villlage_code, @dtc_lat,@dtc_long,@status_flag,@createdby,@createddate) ";
                parameters.Add("@createdby", userID);
                parameters.Add("@createddate", DateTime.Now);


            }
            else if (dtcmaster.STATUS_FLAG.ToLower() == "u")
            {
                sqlQuery = @"UPDATE dt_msedcl SET bu = @bu, substation_code = @substation_code,feeder_code = @feeder_code, dtc_name = @dtc_name, dtc_commissioning_date = @dtc_commissioning_date, dtc_capacity = @dtc_capacity, dtc_phase = @dtc_phase, dtc_type = @dtc_type, dtc_census_villlage_code = @dtc_census_villlage_code, 
                     dtc_lat = @dtc_lat, dtc_long = @dtc_long, status_flag = @status_flag, updatedby = @updatedby, updateddate = @updateddate WHERE dtc_code = @dtc_code ";
                parameters.Add("@updatedby", userID);
                parameters.Add("@updateddate", DateTime.Now);

            }
            else if (dtcmaster.STATUS_FLAG.ToLower() == "d")
            {
                //Note: Check the data from MerterInstallation column name: nwdvccode eg.nwdvccode= 'substation_code/feeder_code/dtc_code'
                //and then update status_flag='D' in table dt_msedcl 
                // Query MeterInstallation table to check if nwdvccode exists
                string meterInstallationQuery = "SELECT COUNT(*) FROM meterinstallation WHERE split_part(nwdvccode::text, '/'::text, 3) = @nwdvccode";
                var meterInstallationParameters = new ParameterCollection();
                meterInstallationParameters.Add("@nwdvccode", dtcmaster.DTC_CODE);
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    int count = Convert.ToInt32(dataLibrary.ExecuteScalar(meterInstallationQuery, meterInstallationParameters));
                    if (count == 0)
                    {
                        // Update status_flag='D' in table dt_msedcl
                        sqlQuery = @"UPDATE dt_msedcl SET status_flag = 'D', updatedby = @updatedby, updateddate = @updateddate WHERE dtc_code = @dtc_code";
                        parameters.Add("@updatedby", userID);
                        parameters.Add("@updateddate", DateTime.Now);
                    }
                    else
                    {
                        description_error = "Details:{Corresponding MeterInstallation record found for deletion}";
                        return "ID Count: " + count.ToString() + ", DTC Code: " + dtcmaster.DTC_CODE.ToString() + " " + description_error;
                    }
                }
            }
            parameters.Add("@request_id", dtcmaster.REQUEST_ID);
            parameters.Add("@bu", dtcmaster.BU);
            parameters.Add("@substation_code", dtcmaster.SUBSTATION_CODE);
            parameters.Add("@feeder_code", dtcmaster.FEEDER_CODE);
            parameters.Add("@dtc_code", dtcmaster.DTC_CODE);
            parameters.Add("@dtc_name", dtcmaster.DTC_NAME);
            DateTime dtcCommissioningDate = DateTime.ParseExact(dtcmaster.DTC_COMMISSIONING_DATE, "dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            parameters.Add("@dtc_commissioning_date", dtcCommissioningDate);

            if (dtcmaster.DTC_CAPACITY == null)
            {
                parameters.Add("@dtc_capacity", "63 KVA");
            }
            else
            {
                parameters.Add("@dtc_capacity", dtcmaster.DTC_CAPACITY);
            }
            if (dtcmaster.DTC_PHASE == null)
            {
                parameters.Add("@dtc_phase", "Three Phase");
            }
            else
            {
                parameters.Add("@dtc_phase", dtcmaster.DTC_PHASE);
            }
            parameters.Add("@dtc_type", dtcmaster.DTC_TYPE);
            parameters.Add("@dtc_census_villlage_code", dtcmaster.DTC_CENSUS_VILLLAGE_CODE);
            parameters.Add("@dtc_lat", dtcmaster.DTC_LAT);
            parameters.Add("@dtc_long", dtcmaster.DTC_LONG);
            parameters.Add("@status_flag", dtcmaster.STATUS_FLAG);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                if (identity > 0)
                {
                    if (dtcmaster.STATUS_FLAG.ToLower() == "n")
                    {
                        // *********** DT Logic in Case of "N" ******************

                        try
                        {
                            //using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                            {
                                bool proceed = true; // Control flag to manage execution flow

                                // 1. Check if dtc_code already exists in dtmaster or is mapped in feederdtmapping
                                string checkDTQuery = @"
                                    SELECT COUNT(*) 
                                    FROM public.dtmaster dt 
                                    JOIN public.feederdtmapping fm ON dt.dtcode = fm.dtcode 
                                    WHERE fm.feedercode = @feeder_code AND fm.dtcode = @dtc_code";

                                var dtCheckParams = new ParameterCollection();
                                dtCheckParams.Add("@feeder_code", dtcmaster.FEEDER_CODE);
                                dtCheckParams.Add("@dtc_code", dtcmaster.DTC_CODE);

                                int dtExists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkDTQuery, dtCheckParams));

                                if (dtExists > 0)
                                {
                                    Console.WriteLine("DT already exists or is mapped in feederdtmapping. Operation ignored.");
                                    proceed = false;
                                }

                                // 2. Check if the corresponding substation exists
                                int substationId = 0;
                                if (proceed)
                                {
                                    string checkSubstationQuery = "SELECT id FROM public.substation WHERE substationcode = @substation_code";
                                    var substationParams = new ParameterCollection();
                                    substationParams.Add("@substation_code", dtcmaster.SUBSTATION_CODE);

                                    object substationIdObj = dataLibrary.ExecuteScalar(checkSubstationQuery, substationParams);

                                    if (substationIdObj == null)
                                    {
                                        Console.WriteLine("Substation not found. DT operation ignored.");
                                        proceed = false;
                                    }
                                    else
                                    {
                                        substationId = Convert.ToInt32(substationIdObj);
                                    }
                                }

                                // 3. Insert into dtmaster
                                if (proceed)
                                {
                                    string insertDTQuery = @"
                                     INSERT INTO public.dtmaster (dtname, dtcode, dtcapacity, installedon, latitude, longitude, 
                                                                 typeofdt, ofclhrchy, adtnlname1)
                                     SELECT @dt_name, @dt_code, @dt_capacity, @installed_on, @latitude, @longitude, 
                                            @dt_type, h.id, @bu
                                     FROM public.hierarchy h
                                     WHERE h.l8 = @bu";

                                    var insertDTParams = new ParameterCollection();
                                    insertDTParams.Add("@dt_name", dtcmaster.DTC_NAME);
                                    insertDTParams.Add("@dt_code", dtcmaster.DTC_CODE);
                                    insertDTParams.Add("@dt_capacity", Convert.ToInt32(dtcmaster.DTC_CAPACITY));
                                    insertDTParams.Add("@installed_on", DateTime.ParseExact(dtcmaster.DTC_COMMISSIONING_DATE, "dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture));
                                    insertDTParams.Add("@latitude", dtcmaster.DTC_LAT);
                                    insertDTParams.Add("@longitude", dtcmaster.DTC_LONG);
                                    insertDTParams.Add("@dt_type", dtcmaster.DTC_TYPE);
                                    insertDTParams.Add("@bu", dtcmaster.BU);
                                    //insertDTParams.Add("@socket_id", null);

                                    dataLibrary.SQLExecuteNonQuery(insertDTQuery, insertDTParams);

                                    // 4. Insert mapping into feederdtmapping
                                    string insertMappingQuery = @"
                                         INSERT INTO public.feederdtmapping (feedercode, dtcode, dateofassociation)
                                         VALUES (@feeder_code, @dt_code, @date_of_association)";

                                    var mappingParams = new ParameterCollection();
                                    mappingParams.Add("@feeder_code", dtcmaster.FEEDER_CODE);
                                    mappingParams.Add("@dt_code", dtcmaster.DTC_CODE);
                                    mappingParams.Add("@date_of_association", DateTime.UtcNow);

                                    dataLibrary.SQLExecuteNonQuery(insertMappingQuery, mappingParams);

                                    Console.WriteLine("DT and Feeder mapping successfully inserted.");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Error: " + ex.Message);
                        }

                        // *********** End DT Logic in Case of "N" ******************
                    }
                    else if (dtcmaster.STATUS_FLAG.ToLower() == "u")
                    {
                        try
                        {
                            // 1. Check if dt_code and feeder_code exist in feederdtmapping
                            string checkFeederDTMappingQuery = @"
                            SELECT COUNT(*) 
                            FROM public.feederdtmapping 
                            WHERE feedercode = @feeder_code AND dtcode = @dt_code";

                            var feederDTParams = new ParameterCollection();
                            feederDTParams.Add("@feeder_code", dtcmaster.FEEDER_CODE);
                            feederDTParams.Add("@dt_code", dtcmaster.DTC_CODE);

                            int dtMappingExists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkFeederDTMappingQuery, feederDTParams));

                            if (dtMappingExists > 0) // Only update if the DT is linked with the feeder
                            {
                                // 2. Update DT Name in dtmaster table
                                string updateDTQuery = @"
                                        UPDATE public.dtmaster 
                                        SET dtname = @dt_name, 
                                            dtcapacity = @dt_capacity, 
                                            installedon = @installed_on, 
                                            latitude = @latitude, 
                                            longitude = @longitude, 
                                            typeofdt = @dt_type,
                                            adtnlname1 = @bu,
                                            ofclhrchy = (SELECT h.id FROM public.hierarchy h WHERE h.l8 = @bu)
                                        WHERE dtcode = @dt_code";

                                var updateDTParams = new ParameterCollection();
                                updateDTParams.Add("@dt_name", dtcmaster.DTC_NAME);
                                updateDTParams.Add("@dt_code", dtcmaster.DTC_CODE);
                                updateDTParams.Add("@dt_capacity", Convert.ToInt32(dtcmaster.DTC_CAPACITY));
                                updateDTParams.Add("@installed_on", DateTime.ParseExact(dtcmaster.DTC_COMMISSIONING_DATE, "dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture));
                                updateDTParams.Add("@latitude", dtcmaster.DTC_LAT);
                                updateDTParams.Add("@longitude", dtcmaster.DTC_LONG);
                                updateDTParams.Add("@dt_type", dtcmaster.DTC_TYPE);
                                updateDTParams.Add("@bu", dtcmaster.BU);

                                dataLibrary.SQLExecuteNonQuery(updateDTQuery, updateDTParams);
                                Console.WriteLine("DT name updated successfully in dtmaster.");

                                // 3. Retrieve mtrno list where dt_code matches
                                string getMeterNoQuery = @"
                                          SELECT mi.mtrno 
                                          FROM public.meterinstallation mi 
                                          WHERE SPLIT_PART(mi.nwdvccode, '/', 3) = @dtccode 
                                            AND mi.instltype = 'DT Meter'";

                                var meterParams = new ParameterCollection();
                                meterParams.Add("@dtccode", dtcmaster.DTC_CODE);

                                DataTable meterNoList = (DataTable)dataLibrary.SQLGetDataTable(getMeterNoQuery, meterParams);

                                if (meterNoList != null && meterNoList.Rows.Count > 0)
                                {
                                    foreach (DataRow row in meterNoList.Rows)
                                    {
                                        string mtrNo = row["mtrno"].ToString();

                                        // 4. Update nwdvccode in meterinstallation
                                        string updateNWDVCCodeQuery = @"
                                               UPDATE public.meterinstallation 
                                               SET nwdvccode = @new_nwdvccode,
                                                   ofclhrchy = (SELECT h.id FROM public.hierarchy h WHERE h.l8 = @bu)
                                               WHERE mtrno = @mtrno";

                                        var updateNWDVCCodeParams = new ParameterCollection();
                                        updateNWDVCCodeParams.Add("@new_nwdvccode", dtcmaster.SUBSTATION_CODE + "/" + dtcmaster.FEEDER_CODE + "/" + dtcmaster.DTC_CODE);
                                        updateNWDVCCodeParams.Add("@mtrno", mtrNo);
                                        updateNWDVCCodeParams.Add("@bu", dtcmaster.BU);

                                        dataLibrary.SQLExecuteNonQuery(updateNWDVCCodeQuery, updateNWDVCCodeParams);
                                        Console.WriteLine($"nwdvccode updated successfully for Meter No: {mtrNo}");

                                        // 5. Check if the meter exists in meterinstallation_msedcl
                                        string checkMeterMSEDCLQuery = @"
                                              SELECT id FROM public.meterinstallation_msedcl 
                                              WHERE mtrno = @mtrno";

                                        var meterMSEDCLParams = new ParameterCollection();
                                        meterMSEDCLParams.Add("@mtrno", mtrNo);

                                        object meterMSEDCLIdObj = dataLibrary.ExecuteScalar(checkMeterMSEDCLQuery, meterMSEDCLParams);

                                        if (meterMSEDCLIdObj != null) // If meter exists, update BU
                                        {
                                            string updateMeterMSEDCLQuery = @"
                                              UPDATE public.meterinstallation_msedcl
                                              SET bu = @bu
                                              WHERE mtrno = @mtrno";

                                            var updateMeterMSEDCLParams = new ParameterCollection();
                                            updateMeterMSEDCLParams.Add("@bu", dtcmaster.BU);
                                            updateMeterMSEDCLParams.Add("@mtrno", mtrNo);

                                            dataLibrary.SQLExecuteNonQuery(updateMeterMSEDCLQuery, updateMeterMSEDCLParams);
                                            Console.WriteLine($"BU field updated successfully in meterinstallation_msedcl for Meter No: {mtrNo}");
                                        }
                                        else
                                        {
                                            Console.WriteLine($"Meter {mtrNo} not found in meterinstallation_msedcl. Update ignored.");
                                        }
                                    }
                                }
                                else
                                {
                                    Console.WriteLine("No meters found for the given dt_code. Update ignored.");
                                }
                            }
                            else
                            {
                                Console.WriteLine("DT not found or not linked with the given feeder. Update ignored.");
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Error updating DT: " + ex.Message);
                        }
                    }

                }
            }
            return "ID: " + identity.ToString() + ", DTC Code: " + dtcmaster.DTC_CODE.ToString() + " " + description_error;
        }
        public string Feedermaster(FeederMaster_msedcl feedermaster, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = string.Empty;
            string description_error = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            if (feedermaster.FEEDER_STATUS_FLAG.ToLower() == "n")
            {
                sqlQuery = @"INSERT INTO public.feeder_msedcl(request_id,
                        bu, substation_code, feeder_code, feeder_name, feeder_type, feeder_commissioning_date, feeder_voltage_level, feeder_merc_flag, feeder_status_flag, createdby, createddate)
                        VALUES (@request_id,@bu,@substation_code,@feeder_code,@feeder_name,@feeder_type,@feeder_commissioning_date,@feeder_voltage_level,@feeder_merc_flag,@feeder_status_flag,@createdby,@createddate )";

                parameters.Add("@createdby", userID);
                parameters.Add("@createddate", DateTime.Now);



            }
            else if (feedermaster.FEEDER_STATUS_FLAG.ToLower() == "u")
            {
                sqlQuery = @"UPDATE feeder_msedcl SET bu = @bu, substation_code = @substation_code, feeder_name = @feeder_name, feeder_type = @feeder_type, feeder_commissioning_date = @feeder_commissioning_date, feeder_voltage_level = @feeder_voltage_level, 
                     feeder_merc_flag = @feeder_merc_flag, feeder_status_flag = @feeder_status_flag, updatedby = @updatedby, updateddate = @updateddate WHERE feeder_code = @feeder_code and substation_code= @substation_code ";

                parameters.Add("@updatedby", userID);
                parameters.Add("@updateddate", DateTime.Now);


            }
            else if (feedermaster.FEEDER_STATUS_FLAG.ToLower() == "d")
            {
                // Check if there are dependent records in dt_msedcl for this feeder_code
                // Query MeterInstallation table to check if nwdvccode exists
                string meterInstallationQuery = "SELECT COUNT(*) FROM meterinstallation WHERE split_part(nwdvccode::text, '/'::text, 2) = @nwdvccode1 and split_part(nwdvccode::text, '/'::text, 1) = @nwdvccode2 ";
                var meterInstallationParameters = new ParameterCollection();
                meterInstallationParameters.Add("@nwdvccode1", feedermaster.FEEDER_CODE);
                meterInstallationParameters.Add("@nwdvccode2", feedermaster.SUBSTATION_CODE);
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    int count = Convert.ToInt32(dataLibrary.ExecuteScalar(meterInstallationQuery, meterInstallationParameters));

                    if (count == 0)
                    {
                        sqlQuery = @"UPDATE feeder_msedcl SET feeder_status_flag = 'D', updatedby = @updatedby, updateddate = @updateddate WHERE feeder_code = @feeder_code and substation_code= @substation_code ";
                        parameters.Add("@updatedby", userID);
                        parameters.Add("@updateddate", DateTime.Now);
                    }
                    else
                    {
                        description_error = "Details: Corresponding records found in database for deletion";
                        return "ID Count: " + count.ToString() + ", Feeder Code: " + feedermaster.FEEDER_CODE.ToString() + " " + description_error;
                    }
                }
            }
            parameters.Add("@request_id", feedermaster.REQUEST_ID);
            parameters.Add("@bu", feedermaster.BU);
            parameters.Add("@substation_code", feedermaster.SUBSTATION_CODE);
            parameters.Add("@feeder_code", feedermaster.FEEDER_CODE);
            parameters.Add("@feeder_name", feedermaster.FEEDER_NAME);
            parameters.Add("@feeder_type", feedermaster.FEEDER_TYPE);
            DateTime feederCommissioningDate = DateTime.ParseExact(feedermaster.FEEDER_COMMISSIONING_DATE, "dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            parameters.Add("@feeder_commissioning_date", feederCommissioningDate);
            parameters.Add("@feeder_voltage_level", feedermaster.FEEDER_VOLTAGE_LEVEL);
            parameters.Add("@feeder_merc_flag", feedermaster.FEEDER_MERC_FLAG);
            parameters.Add("@feeder_status_flag", feedermaster.FEEDER_STATUS_FLAG);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));

                if (identity > 0)
                {
                    if (feedermaster.FEEDER_STATUS_FLAG.ToLower() == "n")
                    {

                        // *********** Feeder Logic in Case of "N" ******************
                        try
                        {
                            //using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                            {
                                // 1. Check if feeder_code exists in the feedermaster table
                                string checkFeederQuery = @"
                                                            SELECT COUNT(*) 
                                                            FROM public.feedermaster f
                                                            JOIN public.substation s ON f.pss = s.id
                                                            WHERE f.feedercode = @feeder_code AND s.substationcode = @substation_code";
                                var feederParameters = new ParameterCollection();
                                feederParameters.Add("@feeder_code", feedermaster.FEEDER_CODE);
                                feederParameters.Add("@substation_code", feedermaster.SUBSTATION_CODE);

                                int feederExists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkFeederQuery, feederParameters));

                                if (feederExists == 0) // If feeder_code does NOT exist, proceed
                                {
                                    // 2. Check if the corresponding substation exists
                                    string checkSubstationQuery = "SELECT id FROM public.substation WHERE substationcode = @substation_code";
                                    var substationParameters = new ParameterCollection();
                                    substationParameters.Add("@substation_code", feedermaster.SUBSTATION_CODE);

                                    object substationIdObj = dataLibrary.ExecuteScalar(checkSubstationQuery, substationParameters);

                                    if (substationIdObj != null) // If substation exists, insert into feedermaster table
                                    {
                                        int substationId = Convert.ToInt32(substationIdObj);

                                        string insertFeederQuery = @"
                                                            INSERT INTO public.feedermaster (feedername, feedercode, voltagelevel, installedon, typeoffeeder, 
                                                                                             isfeedermeterfaulty, dateofmeterfaulty, energytype, latitude, longitude, 
                                                                                             feedercapacity, ofclhrchy, pss, adtnlname1)
                                                            SELECT @feeder_name, @feeder_code, @voltage_level, @commissioning_date, @feeder_type, 
                                                                   @is_meter_faulty, @date_of_meter_faulty, @energy_type, @latitude, @longitude, 
                                                                   @feeder_capacity, h.id, @pss, @bu 
                                                            FROM public.hierarchy h
                                                            WHERE h.l8 = @bu";

                                        var insertParameters = new ParameterCollection();
                                        insertParameters.Add("@feeder_name", feedermaster.FEEDER_NAME);
                                        insertParameters.Add("@feeder_code", feedermaster.FEEDER_CODE);
                                        insertParameters.Add("@voltage_level", feedermaster.FEEDER_VOLTAGE_LEVEL);
                                        insertParameters.Add("@commissioning_date", DateTime.ParseExact(feedermaster.FEEDER_COMMISSIONING_DATE, "dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture));
                                        insertParameters.Add("@feeder_type", feedermaster.FEEDER_TYPE);
                                        insertParameters.Add("@is_meter_faulty", false);
                                        insertParameters.Add("@date_of_meter_faulty", DBNull.Value);
                                        insertParameters.Add("@energy_type", null);
                                        insertParameters.Add("@latitude", null);
                                        insertParameters.Add("@longitude", null);
                                        insertParameters.Add("@feeder_capacity", 0.0);
                                        insertParameters.Add("@bu", feedermaster.BU);
                                        insertParameters.Add("@pss", substationId);

                                        dataLibrary.SQLExecuteNonQuery(insertFeederQuery, insertParameters);
                                    }
                                    else
                                    {
                                        // Substation not found, ignore operation
                                        Console.WriteLine("Substation not found. Feeder operation ignored.");
                                    }
                                }
                                else
                                {
                                    // Feeder already exists, ignore operation
                                    Console.WriteLine("Feeder already exists. Operation ignored.");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Error: " + ex.Message);
                        }
                        // *********** End Feeder Logic in Case of "N" ******************
                    }
                    else if (feedermaster.FEEDER_STATUS_FLAG.ToLower() == "u")
                    {
                        // *********** Feeder Logic in Case of "U" ******************
                        try
                        {
                            //using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                            {
                                // 1. Check if feeder_code exists in feedermaster and is linked with substation
                                string checkFeederQuery = @"
                                   SELECT COUNT(*) 
                                   FROM public.feedermaster f
                                   JOIN public.substation s ON f.pss = s.id
                                   WHERE f.feedercode = @feeder_code AND s.substationcode = @substation_code";

                                var feederParams = new ParameterCollection();
                                feederParams.Add("@feeder_code", feedermaster.FEEDER_CODE);
                                feederParams.Add("@substation_code", feedermaster.SUBSTATION_CODE);

                                int feederExists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkFeederQuery, feederParams));

                                if (feederExists > 0) // Only update if the feeder exists and is linked to a substation
                                {
                                    // 2. Check if BU (l8) exists in hierarchy table
                                    string checkHierarchyQuery = @"SELECT id FROM public.hierarchy WHERE l8 = @bu";
                                    var hierarchyParams = new ParameterCollection();
                                    hierarchyParams.Add("@bu", feedermaster.BU);

                                    object hierarchyIdObj = dataLibrary.ExecuteScalar(checkHierarchyQuery, hierarchyParams);

                                    if (hierarchyIdObj != null) // If valid BU, proceed with update
                                    {
                                        int hierarchyId = Convert.ToInt32(hierarchyIdObj);

                                        string updateFeederQuery = @"
                                                UPDATE public.feedermaster 
                                                SET feedername = @feeder_name, 
                                                    voltagelevel = @voltage_level, 
                                                    installedon = @commissioning_date, 
                                                    typeoffeeder = @feeder_type, 
                                                    isfeedermeterfaulty = @is_meter_faulty, 
                                                    dateofmeterfaulty = @date_of_meter_faulty, 
                                                    energytype = @energy_type, 
                                                    latitude = @latitude, 
                                                    longitude = @longitude, 
                                                    feedercapacity = @feeder_capacity, 
                                                    adtnlname1=@bu,
                                                    ofclhrchy = (SELECT h.id FROM public.hierarchy h WHERE h.l8 = @bu) 
                                                WHERE feedercode = @feeder_code 
                                                AND pss IN (
                                                    SELECT f.pss 
                                                    FROM public.feedermaster f
                                                    JOIN public.substation s ON f.pss = s.id
                                                    WHERE f.feedercode = @feeder_code 
                                                    AND s.substationcode = @substation_code
                                                )";

                                        var updateParams = new ParameterCollection();
                                        updateParams.Add("@feeder_name", feedermaster.FEEDER_NAME);
                                        updateParams.Add("@feeder_code", feedermaster.FEEDER_CODE);
                                        updateParams.Add("@voltage_level", feedermaster.FEEDER_VOLTAGE_LEVEL);
                                        updateParams.Add("@commissioning_date", DateTime.ParseExact(feedermaster.FEEDER_COMMISSIONING_DATE, "dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture));
                                        updateParams.Add("@feeder_type", feedermaster.FEEDER_TYPE);
                                        updateParams.Add("@is_meter_faulty", false);
                                        updateParams.Add("@date_of_meter_faulty", DBNull.Value);
                                        updateParams.Add("@energy_type", null);
                                        updateParams.Add("@latitude", null);
                                        updateParams.Add("@longitude", null);
                                        updateParams.Add("@feeder_capacity", null);
                                        updateParams.Add("@bu", feedermaster.BU);
                                        updateParams.Add("@substation_code", feedermaster.SUBSTATION_CODE);


                                        dataLibrary.SQLExecuteNonQuery(updateFeederQuery, updateParams);
                                        Console.WriteLine("Feeder updated successfully.");
                                        // 4. Retrieve meter numbers
                                        string getMeterNoQuery = @"
                                               SELECT mi.mtrno 
                                               FROM public.meterinstallation mi 
                                               WHERE SPLIT_PART(mi.nwdvccode, '/', 2) = @feedercode 
                                               AND SPLIT_PART(mi.nwdvccode, '/', 1) = @substation_code
                                               AND mi.instltype = 'Feeder Meter'";

                                        var meterParams = new ParameterCollection();
                                        meterParams.Add("@feedercode", feedermaster.FEEDER_CODE);
                                        meterParams.Add("@substation_code", feedermaster.SUBSTATION_CODE);
                                        DataTable meterNoList = dataLibrary.SQLGetDataTable(getMeterNoQuery, meterParams);
                                        if (meterNoList != null && meterNoList.Rows.Count > 0)
                                        {
                                            foreach (DataRow row in meterNoList.Rows)
                                            {
                                                string mtrNo = row["mtrno"].ToString();
                                                string newNWDVCCode = $"{feedermaster.SUBSTATION_CODE}/{feedermaster.FEEDER_CODE}";

                                                // 5. Update nwdvccode in meterinstallation
                                                string updateNWDVCCodeQuery = @"
                                                             UPDATE public.meterinstallation 
                                                             SET nwdvccode = @new_nwdvccode,
                                                                 ofclhrchy = (SELECT h.id FROM public.hierarchy h WHERE h.l8 = @bu)
                                                             WHERE mtrno = @mtrno";

                                                var updateNWDVCCodeParams = new ParameterCollection();
                                                updateNWDVCCodeParams.Add("@new_nwdvccode", newNWDVCCode);
                                                updateNWDVCCodeParams.Add("@mtrno", mtrNo);
                                                updateNWDVCCodeParams.Add("@bu", feedermaster.BU);

                                                dataLibrary.SQLExecuteNonQuery(updateNWDVCCodeQuery, updateNWDVCCodeParams);
                                                Console.WriteLine($"nwdvccode updated successfully for Meter No: {mtrNo}");

                                                // 6. Check if the meter exists in meterinstallation_msedcl
                                                string checkMeterMSEDCLQuery = @"
                                                       SELECT id FROM public.meterinstallation_msedcl 
                                                       WHERE mtrno = @mtrno";

                                                var meterMSEDCLParams = new ParameterCollection();
                                                meterMSEDCLParams.Add("@mtrno", mtrNo);
                                                object meterMSEDCLIdObj = dataLibrary.ExecuteScalar(checkMeterMSEDCLQuery, meterMSEDCLParams);

                                                if (meterMSEDCLIdObj != null)
                                                {
                                                    // 7. Update BU in meterinstallation_msedcl
                                                    string updateMeterMSEDCLQuery = @"
                                                           UPDATE public.meterinstallation_msedcl
                                                           SET bu = @bu
                                                           WHERE mtrno = @mtrno";

                                                    var updateMeterMSEDCLParams = new ParameterCollection();
                                                    updateMeterMSEDCLParams.Add("@bu", feedermaster.BU);
                                                    updateMeterMSEDCLParams.Add("@mtrno", mtrNo);

                                                    dataLibrary.SQLExecuteNonQuery(updateMeterMSEDCLQuery, updateMeterMSEDCLParams);
                                                    Console.WriteLine($"BU field updated successfully in meterinstallation_msedcl for Meter No: {mtrNo}");
                                                }
                                                else
                                                {
                                                    Console.WriteLine($"Meter {mtrNo} not found in meterinstallation_msedcl. Update ignored.");
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        Console.WriteLine("BU not found in hierarchy. Update ignored.");
                                    }
                                }
                                else
                                {
                                    Console.WriteLine("Feeder not found or not linked with the given substation. Update ignored.");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Error updating feeder: " + ex.Message);
                        }
                        // End*********** Feeder Logic in Case of "U" ******************
                    }

                }
            }
            return "ID: " + identity.ToString() + ", Feeder Code: " + feedermaster.FEEDER_CODE.ToString() + " " + description_error;
        }
        public string Substationmaster(SubstationMaster_msedcl substationmaster, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = string.Empty;
            string description_error = string.Empty;
            ParameterCollection parameters = new ParameterCollection();
            if (substationmaster.STATUS_FLAG.ToLower() == "n")
            {
                sqlQuery = @"INSERT INTO public.substation_msedcl(request_id,
                        bu, substation_code, substation_name, commissioning_date, substation_lat, substation_long, substation_rating, installed_capacity, status_flag, createdby, createddate)
                        VALUES(@request_id,@bu,@substation_code,@substation_name,@commissioning_date,@substation_lat,@substation_long,@substation_rating,@installed_capacity,@status_flag,@createdby,@createddate)";

                parameters.Add("@createdby", userID);
                parameters.Add("@createddate", DateTime.Now);



            }
            else if (substationmaster.STATUS_FLAG.ToLower() == "u")
            {
                sqlQuery = @"UPDATE substation_msedcl SET bu = @bu, substation_name = @substation_name, commissioning_date = @commissioning_date, substation_lat = @substation_lat, substation_long = @substation_long,
                     substation_rating = @substation_rating, installed_capacity = @installed_capacity, status_flag = @status_flag, updatedby = @updatedby, updateddate = @updateddate WHERE substation_code = @substation_code";

                parameters.Add("@updatedby", userID);
                parameters.Add("@updateddate", DateTime.Now);



            }
            else if (substationmaster.STATUS_FLAG.ToLower() == "d")
            {
                // Check if there are dependent records in dt_msedcl for this substation_code
                string meterInstallationQuery = "SELECT COUNT(*) FROM meterinstallation WHERE split_part(nwdvccode::text, '/'::text, 1) = @nwdvccode";
                var meterInstallationParameters = new ParameterCollection();
                meterInstallationParameters.Add("@nwdvccode", substationmaster.SUBSTATION_CODE);
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    int count = Convert.ToInt32(dataLibrary.ExecuteScalar(meterInstallationQuery, meterInstallationParameters));

                    if (count == 0)
                    {
                        sqlQuery = @"UPDATE substation_msedcl SET status_flag = 'D', updatedby = @updatedby, updateddate = @updateddate WHERE substation_code = @substation_code";
                        parameters.Add("@updatedby", userID);
                        parameters.Add("@updateddate", DateTime.Now);
                    }
                    else
                    {
                        description_error = "Details: Corresponding records found in database for deletion";
                        return "ID Count: " + count.ToString() + ", Substation Code: " + substationmaster.SUBSTATION_CODE.ToString() + " " + description_error;
                    }
                }
            }
            parameters.Add("@request_id", substationmaster.REQUEST_ID);
            parameters.Add("@bu", substationmaster.BU);
            parameters.Add("@substation_code", substationmaster.SUBSTATION_CODE);
            parameters.Add("@substation_name", substationmaster.SUBSTATION_NAME);
            DateTime commissioningDate = DateTime.ParseExact(substationmaster.COMMISSIONING_DATE, "dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            parameters.Add("@commissioning_date", commissioningDate);
            parameters.Add<Decimal>("@substation_lat", substationmaster.SUBSTATION_LAT);
            parameters.Add<Decimal>("@substation_long", substationmaster.SUBSTATION_LONG);
            parameters.Add("@substation_rating", substationmaster.SUBSTATION_RATING);
            parameters.Add<Decimal>("@installed_capacity", substationmaster.INSTALLED_CAPACITY);
            parameters.Add("@status_flag", substationmaster.STATUS_FLAG);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                if (identity > 0)
                {
                    if (substationmaster.STATUS_FLAG.ToLower() == "n")
                    {
                        // *********** Substation Logic in Case of "N" ******************
                        try
                        {
                            //using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                            {
                                // 1. Check if substation_code exists in the Substation table
                                string checkSubstationQuery = @"SELECT COUNT(*) FROM public.substation WHERE substationcode = @substation_code";
                                var substationParameters = new ParameterCollection();
                                substationParameters.Add("@substation_code", substationmaster.SUBSTATION_CODE);

                                int substationExists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkSubstationQuery, substationParameters));

                                if (substationExists == 0) // If substation_code does NOT exist, proceed
                                {
                                    // 2. Check if BU (l8) exists in the hierarchy table
                                    string checkHierarchyQuery = @"SELECT COUNT(*) FROM public.hierarchy WHERE l8 = @bu";
                                    var hierarchyParameters = new ParameterCollection();
                                    hierarchyParameters.Add("@bu", substationmaster.BU);

                                    int hierarchyExists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkHierarchyQuery, hierarchyParameters));

                                    if (hierarchyExists > 0) // If l8 exists, insert into substation table
                                    {
                                        string insertSubstationQuery = @"
                                          INSERT INTO public.substation (substationname, substationcode, latitude, longitude, ofclhrchy, cmsngdate, rating, instldcpcty)
                                          SELECT @substation_name, @substation_code, @substation_lat, @substation_long, h.id, @commissioning_date, @substation_rating, @installed_capacity
                                          FROM public.hierarchy h
                                          WHERE h.l8 = @bu";

                                        var insertParameters = new ParameterCollection();
                                        insertParameters.Add("@substation_name", substationmaster.SUBSTATION_NAME);
                                        insertParameters.Add("@substation_code", substationmaster.SUBSTATION_CODE);
                                        insertParameters.Add("@substation_lat", substationmaster.SUBSTATION_LAT);
                                        insertParameters.Add("@substation_long", substationmaster.SUBSTATION_LONG);
                                        insertParameters.Add("@commissioning_date", substationmaster.COMMISSIONING_DATE);
                                        insertParameters.Add("@substation_rating", substationmaster.SUBSTATION_RATING);
                                        insertParameters.Add("@installed_capacity", substationmaster.INSTALLED_CAPACITY);
                                        insertParameters.Add("@bu", substationmaster.BU);

                                        dataLibrary.SQLExecuteNonQuery(insertSubstationQuery, insertParameters);
                                    }
                                    else
                                    {
                                        // Hierarchy not found, ignore operation
                                        Console.WriteLine("BU not found in hierarchy. Operation ignored.");
                                    }
                                }
                                else
                                {
                                    // Substation already exists, ignore operation
                                    Console.WriteLine("Substation already exists. Operation ignored.");
                                }
                            }
                        }
                        catch (Exception)
                        {
                        }
                        // END*********** Substation Logic in Case of "N" ******************

                    }
                    else if (substationmaster.STATUS_FLAG.ToLower() == "u")
                    {
                        //*********** Substation Logic in Case of "U" ******************
                        try
                        {
                            //using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                            {
                                // 1. Check if substation_code exists in the substation table
                                string checkSubstationQuery = @"SELECT COUNT(*) FROM public.substation WHERE substationcode = @substation_code";
                                var substationParams = new ParameterCollection();
                                substationParams.Add("@substation_code", substationmaster.SUBSTATION_CODE);

                                int substationExists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkSubstationQuery, substationParams));

                                if (substationExists > 0) // Only update if the substation exists
                                {
                                    // 2. Check if BU (l8) exists in hierarchy table
                                    string checkHierarchyQuery = @"SELECT id FROM public.hierarchy WHERE l8 = @bu";
                                    var hierarchyParams = new ParameterCollection();
                                    hierarchyParams.Add("@bu", substationmaster.BU);

                                    object hierarchyIdObj = dataLibrary.ExecuteScalar(checkHierarchyQuery, hierarchyParams);

                                    if (hierarchyIdObj != null) // If valid BU, proceed with update
                                    {
                                        int hierarchyId = Convert.ToInt32(hierarchyIdObj);

                                        string updateSubstationQuery = @"
                                        UPDATE public.substation 
                                        SET substationname = @substation_name, 
                                            ofclhrchy = @hierarchy_id
                                        WHERE substationcode = @substation_code";

                                        var updateParams = new ParameterCollection();
                                        updateParams.Add("@substation_name", substationmaster.SUBSTATION_NAME);
                                        updateParams.Add("@substation_code", substationmaster.SUBSTATION_CODE);
                                        updateParams.Add("@hierarchy_id", hierarchyId);

                                        dataLibrary.SQLExecuteNonQuery(updateSubstationQuery, updateParams);
                                        Console.WriteLine("Substation updated successfully.");
                                    }
                                    else
                                    {
                                        Console.WriteLine("BU not found in hierarchy. Update ignored.");
                                    }
                                }
                                else
                                {
                                    Console.WriteLine("Substation not found. Update ignored.");
                                }

                            }

                        }
                        catch (Exception)
                        {
                        }
                        //End*********** Substation Logic in Case of "U" ******************
                    }
                }
            }

            return "ID: " + identity.ToString() + ", Substation Code: " + substationmaster.SUBSTATION_CODE.ToString() + " " + description_error;
        }
        public string MI(MI installationDetails, string updateStatus, int? officeHierarchyId, int? netHierarchyId, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO MeterInstallation(consumno,consumername, mtrno,instldate,instladds,instltype,instledby,instlrmk,meteringmode,isprepaid,nop,ofclhrchy,nethrchy,nwdvccode,pole,latitude,longitude,mf,ctratio,ptratio,externalctratio,externalptratio,extension,createdby)
                VALUES(@consumno,@consumername,@mtrno,@instldate,@instladds,@instltype,@instledby,@instlrmk,@meteringmode,@isprepaid,@nop,@ofclhrchy,@nethrchy,@nwdvccode,@pole,@latitude,@longitude,@mf,@ctratio,@ptratio,@externalctratio,@externalptratio,@extension,@createdby)";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@consumno", installationDetails.ConsumerNumber);
            parameters.Add("@consumername", installationDetails.ConsumerName);
            parameters.Add("@mtrno", installationDetails.NewMeterSerialNumber);
            parameters.Add("@instldate", installationDetails.InstallationDate);
            parameters.Add("@instladds", installationDetails.InstallationAddress);
            parameters.Add("@instltype", installationDetails.InstallationType);
            parameters.Add("@instledby", installationDetails.InstalledBy);
            parameters.Add("@instlrmk", installationDetails.InstallationRemark);
            parameters.Add("@meteringmode", installationDetails.MeteringMode);
            parameters.Add("@isprepaid", installationDetails.PaymentMode.ToLower() == "prepaid" ? true : false);
            parameters.Add("@nop", installationDetails.NatureOfPremises);
            parameters.Add("@ofclhrchy", officeHierarchyId);
            parameters.Add("@nethrchy", netHierarchyId);
            parameters.Add("@nwdvccode", installationDetails.NetworkHierarchy);
            parameters.Add("@pole", installationDetails.Pole);
            parameters.Add<Decimal>("@latitude", installationDetails.Latitude);
            parameters.Add<Decimal>("@longitude", installationDetails.Longitude);
            parameters.Add<Int64>("@mf", installationDetails.NewMeterMF);
            parameters.Add("@ctratio", installationDetails.MeterCTRatio);
            parameters.Add("@ptratio", installationDetails.MeterPTRatio);
            parameters.Add("@externalctratio", installationDetails.ExternalCTRatio);
            parameters.Add("@externalptratio", installationDetails.ExternalPTRatio);
            parameters.Add("@createdby", userID);
            // Serialize the dictionary to a JSON string
            string extensionJson = JsonSerializer.Serialize(installationDetails.Extension);
            parameters.Add("@extension", extensionJson);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }
            if (identity > 0)
            {
                PostInstallationMI(installationDetails, updateStatus, tenantID, userID);
            }
            return identity.ToString();
        }
        public void PostInstallationMI(MI installationDetails, string updateStatus, int tenantID, int userID)
        {
            string sqlQuery = @"INSERT INTO MeterStatus(MtrNo, MtrStatus, Rmks, CreatedDate, CreatedBy) 
                        Values (@MtrNo, @MtrStatus , @MtrStatus, @CreatedDate, @CreatedBy);
                        UPDATE Meter SET MtrStatus = @MtrStatus, Rmks = @MtrStatus WHERE mtrno = @mtrno;
                        UPDATE AllocatedMeters SET CmpnyName = 'Utility', WrkType = (SELECT WrkType FROM Vendor Where CmpnyName = 'Utility'), 
                        AllocateDate = @CreatedDate WHERE MtrNo = @MtrNo ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", installationDetails.NewMeterSerialNumber);
            parameters.Add("@MtrStatus", updateStatus);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }
            AddMeterSeals(installationDetails.NewMeterSerialNumber, installationDetails.NewMeterSeals, "Installation", installationDetails.InstallationDate);
            AddMIImages(installationDetails.NewMeterSerialNumber, installationDetails.NewMeterPhotos, "Installation", installationDetails.InstallationDate);
            //Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
            //video.Add("Video", installationDetails.MeterVideo);
            //AddMeterImages(installationDetails.NewMeterSerialNumber, video, "Installation", installationDetails.InstallationDate);
            AddMeterReadings(installationDetails.NewMeterSerialNumber, installationDetails.NewMeterReadings, "Installation", installationDetails.InstallationDate);
            if (installationDetails.IsOldMeterAvailable && !string.IsNullOrEmpty(installationDetails.OldMeterSerialNumber))
            {
                AddOldMeterDetails(installationDetails, userID);
            }
        }


        public DataTable GetDTInstallatedMeters(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

            List<int> officeHierarchyIds = result.hierarchyIds;
            string networkHierarchy = result.networkHierarchy;

            string selectQueryForList = @"Select SubStationName, FeederName, DtName, split_part(mi.NwDvcCode,'/', 3) AS DTCode,DM.typeofdt as DTType, TRUNC(DtCapacity)::int::text || ' kVA' as DtCapacity, mi.Latitude, mi.Longitude,
                                        mi.MtrNo, mi.Instldate, mi.Ctratio, mi.PtRatio, mi.ExternalCtRatio, mi.ExternalPtRatio, mi.Mf";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM MeterInstallation mi INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo 
                        LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode and mi.ofclhrchy = ss.ofclhrchy
                        LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id =  fm.pss and mi.ofclhrchy = fm.ofclhrchy 
                        LEFT JOIN DtMaster dm ON split_part(mi.NwDvcCode,'/', 3) = dm.DtCode and mi.ofclhrchy = dm.ofclhrchy ";

            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("InstlType"))
                {
                    string InstlType = Convert.ToString(rangeRequest.Filters["InstlType"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlType = @InstlType";
                    parameters.Add("@InstlType", InstlType);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("substationname", out string substationname))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" SubStationName {DataLibraryHelper.CaseInsensitiveLike()} @SubStationName";
                    parameters.Add("@SubStationName", $"%{substationname}%");
                }

                if (rangeRequest.Search.TryGetValue("substationcode", out string substationcode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@SubStationCode", $"%{substationcode}%");
                }

                if (rangeRequest.Search.TryGetValue("feedername", out string feedername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" FeederName {DataLibraryHelper.CaseInsensitiveLike()} @FeederName";
                    parameters.Add("@FeederName", $"%{feedername}%");
                }

                if (rangeRequest.Search.TryGetValue("feedercode", out string feedercode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@FeederCode", $"%{feedercode}%");
                }

                if (rangeRequest.Search.TryGetValue("dtname", out string dtname))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" DtName {DataLibraryHelper.CaseInsensitiveLike()} @DtName";
                    parameters.Add("@DtName", $"%{dtname}%");
                }

                if (rangeRequest.Search.TryGetValue("dtcode", out string dtcode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 3) {DataLibraryHelper.CaseInsensitiveLike()} @DTCode";
                    parameters.Add("@DTCode", $"%{dtcode}%");
                }

                if (rangeRequest.Search.TryGetValue("meternumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" mi.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                }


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

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "mi.InstlDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["SubStationName"].ColumnName = "SubstationName";
                dataTable.Columns["FeederName"].ColumnName = "FeederName";
                dataTable.Columns["DtName"].ColumnName = "DTName";
                dataTable.Columns["DTCode"].ColumnName = "DTCode";
                dataTable.Columns["DTType"].ColumnName = "DTType";
                dataTable.Columns["DtCapacity"].ColumnName = "DtCapacity";
                dataTable.Columns["Latitude"].ColumnName = "Latitude";
                dataTable.Columns["Longitude"].ColumnName = "Longitude";
                dataTable.Columns["MtrNo"].ColumnName = "MeterNumber";
                dataTable.Columns["InstlDate"].ColumnName = "InstallationDate";
                dataTable.Columns["Ctratio"].ColumnName = "Meter CT";
                dataTable.Columns["PtRatio"].ColumnName = "Meter PT";
                dataTable.Columns["ExternalCtRatio"].ColumnName = "External CT";
                dataTable.Columns["ExternalPtRatio"].ColumnName = "External PT";
                dataTable.Columns["MF"].ColumnName = "MF";
            }

            return dataTable;
        }

        public DataTable GetFeederInstallatedMeters(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

            List<int> officeHierarchyIds = result.hierarchyIds;
            string networkHierarchy = result.networkHierarchy;

            string selectQueryForList = @"Select SubStationName, FeederName,fm.typeoffeeder as FeederType, split_part(mi.NwDvcCode,'/', 2) AS FeederCode, fm.VoltageLevel, mi.Latitude, mi.Longitude,
                                        mi.MtrNo, mi.Instldate, mi.Ctratio, mi.PtRatio, mi.ExternalCtRatio, mi.ExternalPtRatio, mi.Mf";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM MeterInstallation mi INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo 
                        LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode  and mi.ofclhrchy = ss.ofclhrchy  
                        LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id = fm.pss  and mi.ofclhrchy = fm.ofclhrchy  ";


            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("InstlType"))
                {
                    string InstlType = Convert.ToString(rangeRequest.Filters["InstlType"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlType = @InstlType";
                    parameters.Add("@InstlType", InstlType);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("substationname", out string substationname))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" SubStationName {DataLibraryHelper.CaseInsensitiveLike()} @SubStationName";
                    parameters.Add("@SubStationName", $"%{substationname}%");
                }

                if (rangeRequest.Search.TryGetValue("substationcode", out string substationcode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@SubStationCode", $"%{substationcode}%");
                }

                if (rangeRequest.Search.TryGetValue("feedername", out string feedername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" FeederName {DataLibraryHelper.CaseInsensitiveLike()} @FeederName";
                    parameters.Add("@FeederName", $"%{feedername}%");
                }

                if (rangeRequest.Search.TryGetValue("feedercode", out string feedercode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@FeederCode", $"%{feedercode}%");
                }

                if (rangeRequest.Search.TryGetValue("meternumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" mi.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                }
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

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "mi.InstlDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["SubStationName"].ColumnName = "SubstationName";
                dataTable.Columns["FeederName"].ColumnName = "FeederName";
                dataTable.Columns["FeederType"].ColumnName = "FeederType";
                dataTable.Columns["FeederCode"].ColumnName = "FeederCode";
                dataTable.Columns["VoltageLevel"].ColumnName = "VoltageLevelkV";
                dataTable.Columns["Latitude"].ColumnName = "Latitude";
                dataTable.Columns["Longitude"].ColumnName = "Longitude";
                dataTable.Columns["MtrNo"].ColumnName = "MeterNumber";
                dataTable.Columns["InstlDate"].ColumnName = "InstallationDate";
                dataTable.Columns["Ctratio"].ColumnName = "Meter CT";
                dataTable.Columns["PtRatio"].ColumnName = "Meter PT";
                dataTable.Columns["ExternalCtRatio"].ColumnName = "External CT";
                dataTable.Columns["ExternalPtRatio"].ColumnName = "External PT";
                dataTable.Columns["MF"].ColumnName = "MF";
            }

            return dataTable;
        }

        public DataTable GetHTCTInstallatedMeters(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

            List<int> officeHierarchyIds = result.hierarchyIds;
            string networkHierarchy = result.networkHierarchy;

            string selectQueryForList = @"Select SubStationName, FeederName, ConsumerName, Consumno, Snctndload, mi.Latitude, mi.Longitude,
                                        mi.MtrNo, mi.Instldate, mi.Ctratio, mi.PtRatio, mi.ExternalCtRatio, mi.ExternalPtRatio, mi.Mf";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM MeterInstallation mi INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo 
                        LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode and mi.ofclhrchy = ss.ofclhrchy 
                        LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id = fm.pss and mi.ofclhrchy = fm.ofclhrchy ";

            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("InstlType"))
                {
                    string InstlType = Convert.ToString(rangeRequest.Filters["InstlType"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlType = @InstlType";
                    parameters.Add("@InstlType", InstlType);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("substationname", out string substationname))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" SubStationName {DataLibraryHelper.CaseInsensitiveLike()} @SubStationName";
                    parameters.Add("@SubStationName", $"%{substationname}%");
                }

                if (rangeRequest.Search.TryGetValue("substationcode", out string substationcode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@SubStationCode", $"%{substationcode}%");
                }

                if (rangeRequest.Search.TryGetValue("feedername", out string feedername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" FeederName {DataLibraryHelper.CaseInsensitiveLike()} @FeederName";
                    parameters.Add("@FeederName", $"%{feedername}%");
                }

                if (rangeRequest.Search.TryGetValue("feedercode", out string feedercode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@FeederCode", $"%{feedercode}%");
                }

                if (rangeRequest.Search.TryGetValue("consumername", out string consumername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" ConsumerName {DataLibraryHelper.CaseInsensitiveLike()} @ConsumerName";
                    parameters.Add("@ConsumerName", $"%{consumername}%");
                }

                if (rangeRequest.Search.TryGetValue("consumernumber", out string Consumno))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" Consumno {DataLibraryHelper.CaseInsensitiveLike()} @Consumno";
                    parameters.Add("@Consumno", $"%{Consumno}%");
                }

                if (rangeRequest.Search.TryGetValue("meternumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" mi.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                }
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

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "mi.InstlDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["SubStationName"].ColumnName = "SubstationName";
                dataTable.Columns["FeederName"].ColumnName = "FeederName";
                dataTable.Columns["ConsumerName"].ColumnName = "ConsumerName";
                dataTable.Columns["Consumno"].ColumnName = "ConsumerNumber";
                dataTable.Columns["Snctndload"].ColumnName = "SanctionedLoad";
                dataTable.Columns["Latitude"].ColumnName = "Latitude";
                dataTable.Columns["Longitude"].ColumnName = "Longitude";
                dataTable.Columns["MtrNo"].ColumnName = "MeterNumber";
                dataTable.Columns["InstlDate"].ColumnName = "InstallationDate";
                dataTable.Columns["Ctratio"].ColumnName = "Meter CT";
                dataTable.Columns["PtRatio"].ColumnName = "Meter PT";
                dataTable.Columns["ExternalCtRatio"].ColumnName = "External CT";
                dataTable.Columns["ExternalPtRatio"].ColumnName = "External PT";
                dataTable.Columns["MF"].ColumnName = "MF";
            }

            return dataTable;
        }

        public DataTable GetLTCTInstallatedMeters(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {

            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();
            var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

            List<int> officeHierarchyIds = result.hierarchyIds;
            string networkHierarchy = result.networkHierarchy;


            string selectQueryForList = @"Select SubStationName, FeederName, ConsumerName, Consumno, Snctndload, mi.Latitude, mi.Longitude,
                                        mi.MtrNo, mi.Instldate, mi.Ctratio, mi.PtRatio, mi.ExternalCtRatio, mi.ExternalPtRatio, mi.Mf";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM MeterInstallation mi INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo 
                        LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode and mi.ofclhrchy = ss.ofclhrchy 
                        LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id = fm.pss and mi.ofclhrchy = fm.ofclhrchy ";

            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("InstlType"))
                {
                    string InstlType = Convert.ToString(rangeRequest.Filters["InstlType"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlType = @InstlType";
                    parameters.Add("@InstlType", InstlType);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("substationname", out string substationname))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" SubStationName {DataLibraryHelper.CaseInsensitiveLike()} @SubStationName";
                    parameters.Add("@SubStationName", $"%{substationname}%");
                }

                if (rangeRequest.Search.TryGetValue("substationcode", out string substationcode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@SubStationCode", $"%{substationcode}%");
                }

                if (rangeRequest.Search.TryGetValue("feedername", out string feedername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" FeederName {DataLibraryHelper.CaseInsensitiveLike()} @FeederName";
                    parameters.Add("@FeederName", $"%{feedername}%");
                }

                if (rangeRequest.Search.TryGetValue("feedercode", out string feedercode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@FeederCode", $"%{feedercode}%");
                }

                if (rangeRequest.Search.TryGetValue("consumername", out string consumername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" ConsumerName {DataLibraryHelper.CaseInsensitiveLike()} @ConsumerName";
                    parameters.Add("@ConsumerName", $"%{consumername}%");
                }

                if (rangeRequest.Search.TryGetValue("consumernumber", out string Consumno))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" Consumno {DataLibraryHelper.CaseInsensitiveLike()} @Consumno";
                    parameters.Add("@Consumno", $"%{Consumno}%");
                }

                if (rangeRequest.Search.TryGetValue("meternumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" mi.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                }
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

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "mi.InstlDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["SubStationName"].ColumnName = "SubstationName";
                dataTable.Columns["FeederName"].ColumnName = "FeederName";
                dataTable.Columns["ConsumerName"].ColumnName = "ConsumerName";
                dataTable.Columns["Consumno"].ColumnName = "ConsumerNumber";
                dataTable.Columns["Snctndload"].ColumnName = "SanctionedLoad";
                dataTable.Columns["Latitude"].ColumnName = "Latitude";
                dataTable.Columns["Longitude"].ColumnName = "Longitude";
                dataTable.Columns["MtrNo"].ColumnName = "MeterNumber";
                dataTable.Columns["InstlDate"].ColumnName = "InstallationDate";
                dataTable.Columns["Ctratio"].ColumnName = "Meter CT";
                dataTable.Columns["PtRatio"].ColumnName = "Meter PT";
                dataTable.Columns["ExternalCtRatio"].ColumnName = "External CT";
                dataTable.Columns["ExternalPtRatio"].ColumnName = "External PT";
                dataTable.Columns["MF"].ColumnName = "MF";
            }

            return dataTable;
        }

        public DataTable SearchDTInstallated(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            ParameterCollection parameters = new ParameterCollection();

            string selectClause = "";
            string query = $@" FROM MeterInstallation mi 
                     INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo 
                     LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode  
                     LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id =  fm.pss
                     LEFT JOIN DtMaster dm ON split_part(mi.NwDvcCode,'/', 3) = dm.DtCode ";

            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("InstlType"))
                {
                    string InstlType = Convert.ToString(rangeRequest.Filters["InstlType"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlType = @InstlType";
                    parameters.Add("@InstlType", InstlType);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("substationname", out string substationname))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" SubStationName {DataLibraryHelper.CaseInsensitiveLike()} @SubStationName";
                    parameters.Add("@SubStationName", $"%{substationname}%");
                    selectClause += "SubStationName ";
                }

                if (rangeRequest.Search.TryGetValue("substationcode", out string substationcode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@SubStationCode", $"%{substationcode}%");
                    selectClause += "split_part(mi.NwDvcCode,'/', 1) as SubStationCode ";
                }

                if (rangeRequest.Search.TryGetValue("feedername", out string feedername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" FeederName {DataLibraryHelper.CaseInsensitiveLike()} @FeederName";
                    parameters.Add("@FeederName", $"%{feedername}%");
                    selectClause += "FeederName ";
                }

                if (rangeRequest.Search.TryGetValue("feedercode", out string feedercode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@FeederCode", $"%{feedercode}%");
                    selectClause += "split_part(mi.NwDvcCode,'/', 2) as FeederCode ";
                }

                if (rangeRequest.Search.TryGetValue("dtname", out string dtname))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" DtName {DataLibraryHelper.CaseInsensitiveLike()} @DtName";
                    parameters.Add("@DtName", $"%{dtname}%");
                    selectClause += "DtName ";
                }

                if (rangeRequest.Search.TryGetValue("dtcode", out string dtcode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 3) {DataLibraryHelper.CaseInsensitiveLike()} @DTCode";
                    parameters.Add("@DTCode", $"%{dtcode}%");
                    selectClause += "split_part(mi.NwDvcCode,'/', 3) as DTCode ";
                }

                if (rangeRequest.Search.TryGetValue("meternumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" mi.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                    selectClause += "mi.MtrNo as meternumber ";
                }
            }

            if (!string.IsNullOrEmpty(selectClause))
            {
                query = $@"SELECT DISTINCT {selectClause} {query}";
            }
            else
            {
                query = $@"SELECT DISTINCT SubStationName {query}";
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            query = PaginationQuery(query, "SubStationName", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dataTable;
        }

        public DataTable SearchFeederInstallated(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            ParameterCollection parameters = new ParameterCollection();

            string selectClause = "";
            string query = $@" FROM MeterInstallation mi 
                     INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo 
                     LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode  
                     LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id =  fm.pss";

            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("InstlType"))
                {
                    string InstlType = Convert.ToString(rangeRequest.Filters["InstlType"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlType = @InstlType";
                    parameters.Add("@InstlType", InstlType);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("substationname", out string substationname))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" SubStationName {DataLibraryHelper.CaseInsensitiveLike()} @SubStationName";
                    parameters.Add("@SubStationName", $"%{substationname}%");
                    selectClause += "SubStationName ";
                }

                if (rangeRequest.Search.TryGetValue("substationcode", out string substationcode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@SubStationCode", $"%{substationcode}%");
                    selectClause += "split_part(mi.NwDvcCode,'/', 1) as SubStationCode ";
                }

                if (rangeRequest.Search.TryGetValue("feedername", out string feedername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" FeederName {DataLibraryHelper.CaseInsensitiveLike()} @FeederName";
                    parameters.Add("@FeederName", $"%{feedername}%");
                    selectClause += "FeederName ";
                }

                if (rangeRequest.Search.TryGetValue("feedercode", out string feedercode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@FeederCode", $"%{feedercode}%");
                    selectClause += "split_part(mi.NwDvcCode,'/', 2) as FeederCode ";
                }

                if (rangeRequest.Search.TryGetValue("meternumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" mi.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                    selectClause += "mi.MtrNo as meternumber ";
                }
            }

            if (!string.IsNullOrEmpty(selectClause))
            {
                query = $@"SELECT DISTINCT {selectClause} {query}";
            }
            else
            {
                query = $@"SELECT DISTINCT SubStationName {query}";
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            query = PaginationQuery(query, "SubStationName", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dataTable;
        }


        public DataTable SearchHTCTInstallated(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            ParameterCollection parameters = new ParameterCollection();

            string selectClause = "";
            string query = $@" FROM MeterInstallation mi 
                     INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo 
                     LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode  
                     LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id =  fm.pss ";

            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("InstlType"))
                {
                    string InstlType = Convert.ToString(rangeRequest.Filters["InstlType"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlType = @InstlType";
                    parameters.Add("@InstlType", InstlType);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("substationname", out string substationname))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" SubStationName {DataLibraryHelper.CaseInsensitiveLike()} @SubStationName";
                    parameters.Add("@SubStationName", $"%{substationname}%");
                    selectClause += "SubStationName ";
                }

                if (rangeRequest.Search.TryGetValue("substationcode", out string substationcode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@SubStationCode", $"%{substationcode}%");
                    selectClause += "split_part(mi.NwDvcCode,'/', 1) as SubStationCode ";
                }

                if (rangeRequest.Search.TryGetValue("feedername", out string feedername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" FeederName {DataLibraryHelper.CaseInsensitiveLike()} @FeederName";
                    parameters.Add("@FeederName", $"%{feedername}%");
                    selectClause += "FeederName ";
                }

                if (rangeRequest.Search.TryGetValue("feedercode", out string feedercode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@FeederCode", $"%{feedercode}%");
                    selectClause += "split_part(mi.NwDvcCode,'/', 2) as FeederCode ";
                }

                if (rangeRequest.Search.TryGetValue("consumername", out string consumername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" ConsumerName {DataLibraryHelper.CaseInsensitiveLike()} @ConsumerName";
                    parameters.Add("@ConsumerName", $"%{consumername}%");
                    selectClause += "ConsumerName as consumername ";
                }

                if (rangeRequest.Search.TryGetValue("consumernumber", out string Consumno))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" Consumno {DataLibraryHelper.CaseInsensitiveLike()} @Consumno";
                    parameters.Add("@Consumno", $"%{Consumno}%");
                    selectClause += "Consumno as consumernumber ";
                }

                if (rangeRequest.Search.TryGetValue("meternumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" mi.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                    selectClause += "mi.MtrNo as meternumber ";
                }
            }

            if (!string.IsNullOrEmpty(selectClause))
            {
                query = $@"SELECT DISTINCT {selectClause} {query}";
            }
            else
            {
                query = $@"SELECT DISTINCT SubStationName {query}";
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            query = PaginationQuery(query, "SubStationName", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dataTable;
        }

        public DataTable SearchLTCTInstallated(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            ParameterCollection parameters = new ParameterCollection();

            string selectClause = "";
            string query = $@" FROM MeterInstallation mi 
                     INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo 
                     LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode  
                     LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id =  fm.pss ";

            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("InstlType"))
                {
                    string InstlType = Convert.ToString(rangeRequest.Filters["InstlType"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlType = @InstlType";
                    parameters.Add("@InstlType", InstlType);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("substationname", out string substationname))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" SubStationName {DataLibraryHelper.CaseInsensitiveLike()} @SubStationName";
                    parameters.Add("@SubStationName", $"%{substationname}%");
                    selectClause += "SubStationName ";
                }

                if (rangeRequest.Search.TryGetValue("substationcode", out string substationcode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@SubStationCode", $"%{substationcode}%");
                    selectClause += "split_part(mi.NwDvcCode,'/', 1) as SubStationCode ";
                }

                if (rangeRequest.Search.TryGetValue("feedername", out string feedername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" FeederName {DataLibraryHelper.CaseInsensitiveLike()} @FeederName";
                    parameters.Add("@FeederName", $"%{feedername}%");
                    selectClause += "FeederName ";
                }

                if (rangeRequest.Search.TryGetValue("feedercode", out string feedercode))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" split_part(mi.NwDvcCode,'/', 2) {DataLibraryHelper.CaseInsensitiveLike()} @FeederCode";
                    parameters.Add("@FeederCode", $"%{feedercode}%");
                    selectClause += "split_part(mi.NwDvcCode,'/', 2) as FeederCode ";
                }

                if (rangeRequest.Search.TryGetValue("consumername", out string consumername))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" ConsumerName {DataLibraryHelper.CaseInsensitiveLike()} @ConsumerName";
                    parameters.Add("@ConsumerName", $"%{consumername}%");
                    selectClause += "ConsumerName as consumername ";
                }

                if (rangeRequest.Search.TryGetValue("consumernumber", out string Consumno))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" Consumno {DataLibraryHelper.CaseInsensitiveLike()} @Consumno";
                    parameters.Add("@Consumno", $"%{Consumno}%");
                    selectClause += "Consumno as consumernumber ";
                }

                if (rangeRequest.Search.TryGetValue("meternumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" mi.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                    selectClause += "mi.MtrNo as meternumber ";
                }
            }

            if (!string.IsNullOrEmpty(selectClause))
            {
                query = $@"SELECT DISTINCT {selectClause} {query}";
            }
            else
            {
                query = $@"SELECT DISTINCT SubStationName {query}";
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            query = PaginationQuery(query, "SubStationName", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dataTable;
        }

        private void AddMIImages(string meterNumber, List<UploadedFile> newMeterPhotos, string eventType, DateTime? eventDate)
        {
            //List<UploadedFileWithUpdatedFileName> uploadedFiles = null;
            string sqlQuery = @"INSERT INTO MeterImage(MtrNo, MtrImg, ImgType, Event, EventDate, CreatedDate,type) VALUES(@MtrNo, @MtrImg, @ImgType, @Event, @EventDate, @CreatedDate,@type)";

            if (newMeterPhotos != null && newMeterPhotos.Count > 0)
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var newmeterImage in newMeterPhotos)
                    {
                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@MtrNo", meterNumber);
                        parameters.Add("@MtrImg", newmeterImage.FileName);
                        parameters.Add("@ImgType", newmeterImage.FileType);
                        parameters.Add("@Event", eventType);
                        parameters.Add<DateTime>("@EventDate", eventDate);
                        parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                        parameters.Add("@type", "Meter");
                        dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                    }
                }
            }
        }

        private void AddOldMeterDetails(MI meterInstallation, int userID)
        {
            int identity = -1;

            string sqlQuery = @"INSERT INTO OldMeterDetails (ConsumNo, MtrNo, ReplcDate, RFC, NewMtrNo, NewMtrInstlDate, CreatedDate, CreatedBy, oldmetermake, oldmeterstatus)
                    VALUES(@ConsumNo, @MtrNo, @ReplcDate, @Rfc, @NewMtrNo, @NewMtrInstlDate,  @CreatedDate, @CreatedBy, @oldmetermake, @oldmeterstatus)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ConsumNo", meterInstallation.ConsumerNumber);
            parameters.Add("@MtrNo", meterInstallation.OldMeterSerialNumber);
            parameters.Add("@ReplcDate", meterInstallation.InstallationDate);
            //parameters.Add("@LastRdngDate", meterInstallation.LastReadingDate);
            parameters.Add("@Rfc", meterInstallation.ReasonForChange);
            //parameters.Add("@Remark", meterInstallation.OldMeterRemarks);
            parameters.Add("@NewMtrNo", meterInstallation.NewMeterSerialNumber);
            //parameters.Add("@source", meterInstallation.Source);
            parameters.Add<DateTime>("@NewMtrInstlDate", meterInstallation.InstallationDate);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add("@oldmetermake", meterInstallation.OldMeterMake);
            parameters.Add("@oldmeterstatus", meterInstallation.OldMeterStatus);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }
            if (identity > 0)
            {
                AddMeterSeals(meterInstallation.OldMeterSerialNumber, meterInstallation.OldMeterSeals, "Replacement", meterInstallation.InstallationDate);
                //AddMeterImages(meterInstallation.OldMeterSerialNumber, meterInstallation.OldMeterImages, "Replacement", meterInstallation.InstallationDate);
                AddMeterReadings(meterInstallation.OldMeterSerialNumber, meterInstallation.OldMeterReadings, "Replacement", meterInstallation.InstallationDate);
                //Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
                //video.Add("Video", meterInstallation.OldMeterVideo);
                //AddMeterImages(meterInstallation.OldMeterNumber, video, "Replacement", meterInstallation.InstallationDate);
            }
        }

        public bool MeterSync(string consumerno, string meternumber, DateTime syncdateon, string syncremark)
        {
            bool result = true;
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@consumerno", consumerno);
            parameters.Add("@meternumber", meternumber);
            //parameters.Add<DateTime>("@syncdateon", syncdateon);
            //parameters.Add("@syncdateon", syncdateon.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture));
            parameters.Add("@syncdateon", syncdateon.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            parameters.Add("@syncremark", syncremark);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                result = Convert.ToBoolean(dataLibrary.SQLExecuteStoreProcedure("public.sp_markforsync", parameters, false));
            }
            return result;
        }

        public bool MeterResync(string consumerno, string meternumber)
        {
            bool result = true;
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@consumerno", consumerno);
            parameters.Add("@meternumber", meternumber);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                result = Convert.ToBoolean(dataLibrary.SQLExecuteStoreProcedure("public.sp_markforresync", parameters, false));
            }
            return result;
        }
        public async Task WhatSuppRepositoryAsync(string requestPayload, string result)
        {
            try
            {
                string sqlQuery = @"
                 INSERT INTO logging (level, message,exception) VALUES ('info', @requestPayload, @result)";
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@requestpayload", requestPayload ?? "");
                parameters.Add("@result", result ?? "");
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WhatSuppRepositoryAsync] Error saving communication log: {ex.Message}");
            }
        }
        public void UpdateDTMaster(MeterInstallation installationDetails, int? officeHierarchyId)
        {
            logger.LogDebug("Inside UpdateDTMaster Method. MeterNumber: " + installationDetails.MeterNumber);
            try
            {
                //Note: Check the data from MerterInstallation column name: nwdvccode eg.nwdvccode= 'substation_code/feeder_code/dtc_code'
                //Query MeterInstallation table to check if nwdvccode exists
                string dtcCode = installationDetails.NetworkDeviceCode
                                ?.Split('/', StringSplitOptions.RemoveEmptyEntries)
                                .LastOrDefault();

                string dtCapacity = string.Empty;

                if (!string.IsNullOrWhiteSpace(installationDetails.Extension))
                {
                    using (JsonDocument doc = JsonDocument.Parse(installationDetails.Extension))
                    {
                        JsonElement root = doc.RootElement;

                        // Loop through properties and compare names ignoring case
                        foreach (JsonProperty property in root.EnumerateObject())
                        {
                            if (property.Name.Equals("DTC_CAPACITY", StringComparison.OrdinalIgnoreCase))
                            {
                                dtCapacity = property.Value.GetString();
                                break;
                            }
                        }
                    }
                }
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    // check if exist if not then insert , if yes then update
                    string checkDTQuery = @$" SELECT COUNT(1) FROM public.dtmaster dt
                              JOIN public.meterinstallation mi   ON split_part(mi.NwDvcCode, '/', 3) = dt.dtcode
                              AND mi.ofclhrchy = dt.ofclhrchy  WHERE dt.ofclhrchy = @ofclhrchy
                              AND dt.dtcode = @dtc_code  AND mi.instlType = 'DT Meter'";

                    var dtCheckParams = new ParameterCollection();
                    dtCheckParams.Add("@ofclhrchy", officeHierarchyId);
                    dtCheckParams.Add("@dtc_code", dtcCode);


                    int identity = Convert.ToInt32(dataLibrary.ExecuteScalar(checkDTQuery, dtCheckParams));
                    logger.LogDebug("DTCode Exists or not UpdateDTMaster Method. Identity: " + identity + " for MeterNumber : " + installationDetails.MeterNumber);

                    if (identity > 0)
                    {
                        string updateQuery = @$" UPDATE public.dtmaster dt SET dtcapacity = @dt_capacity
                                 FROM public.meterinstallation mi WHERE split_part(mi.NwDvcCode, '/', 3) = dt.dtcode
                                 AND mi.instlType = 'DT Meter'  AND dt.ofclhrchy = @ofclhrchy AND dt.dtcode = @dtc_code;";

                        var dtParams = new ParameterCollection();
                        dtParams.Add("@dt_capacity", Convert.ToInt32(dtCapacity));
                        dtParams.Add("@ofclhrchy", officeHierarchyId);
                        dtParams.Add("@dtc_code", dtcCode);

                        dataLibrary.SQLExecuteNonQuery(updateQuery, dtParams);

                        logger.LogDebug("DTCode Update UpdateDTMaster Method.");
                    }
                }
            }
            catch (Exception)
            {
                logger.LogError("Failed Catch block. Inside UpdateDTMaster Method.");
            }
        }

        private void UpdateDTMaster_MSEDCL(MeterInstallation_MSEDCL installationDetails, int? officeHierarchyId)
        {
            logger.LogDebug("Inside UpdateDTMaster Method. MeterNumber: " + installationDetails.MeterNumber);
            try
            {
                //Note: Check the data from MerterInstallation column name: nwdvccode eg.nwdvccode= 'substation_code/feeder_code/dtc_code'
                //Query MeterInstallation table to check if nwdvccode exists
                string dtcCode = installationDetails.NetworkDeviceCode
                                ?.Split('/', StringSplitOptions.RemoveEmptyEntries)
                                .LastOrDefault();

                string dtCapacity = string.Empty;

                if (!string.IsNullOrWhiteSpace(installationDetails.DTC_CAPACITY))
                {
                    if (installationDetails.DTC_CAPACITY.Equals("DTC_CAPACITY", StringComparison.OrdinalIgnoreCase))
                    {
                        dtCapacity = installationDetails.DTC_CAPACITY.ToString();
                    }
                }

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    // dt_msedcl => check if exist if not then insert , if yes then update
                    string checkDTQuery = @$" SELECT COUNT(1) FROM public.dt_msedcl dt
                              JOIN public.meterinstallation mi   ON split_part(mi.NwDvcCode, '/', 3) = dt.dtc_code
                                WHERE dt.dtc_code = @dtc_code  AND mi.instlType = 'DT Meter'";

                    var dtCheckParams = new ParameterCollection();
                    dtCheckParams.Add("@dtc_code", dtcCode);


                    int identity = Convert.ToInt32(dataLibrary.ExecuteScalar(checkDTQuery, dtCheckParams));

                    if (identity > 0)
                    {
                        string updateQuery = @$" UPDATE public.dt_msedcl dt SET dtc_capacity = @dtc_capacity
                                 FROM public.meterinstallation mi WHERE split_part(mi.NwDvcCode, '/', 3) = dt.dtc_code
                                 AND mi.instlType = 'DT Meter' AND dt.dtc_code = @dtc_code;";

                        var dtParams = new ParameterCollection();
                        dtParams.Add("@dtc_capacity", Convert.ToInt32(dtCapacity));
                        dtParams.Add("@dtc_code", dtcCode);

                        dataLibrary.SQLExecuteNonQuery(updateQuery, dtParams);
                    }


                    // dtmaster => check if exist if not then insert , if yes then update
                    string checkQuery = @$" SELECT COUNT(1) FROM public.dtmaster dt
                              JOIN public.meterinstallation mi   ON split_part(mi.NwDvcCode, '/', 3) = dt.dtcode
                              AND mi.ofclhrchy = dt.ofclhrchy  WHERE dt.ofclhrchy = @ofclhrchy
                              AND dt.dtcode = @dtc_code  AND mi.instlType = 'DT Meter'";

                    var checkParams = new ParameterCollection();
                    checkParams.Add("@ofclhrchy", officeHierarchyId);
                    checkParams.Add("@dtc_code", dtcCode);


                    int identity1 = Convert.ToInt32(dataLibrary.ExecuteScalar(checkQuery, checkParams));

                    if (identity1 > 0)
                    {
                        string updateQuery = @$" UPDATE public.dtmaster dt SET dtcapacity = @dt_capacity
                                 FROM public.meterinstallation mi WHERE split_part(mi.NwDvcCode, '/', 3) = dt.dtcode
                                 AND mi.instlType = 'DT Meter'  AND dt.ofclhrchy = @ofclhrchy AND dt.dtcode = @dtc_code;";

                        var dtParams = new ParameterCollection();
                        dtParams.Add("@dt_capacity", Convert.ToInt32(dtCapacity));
                        dtParams.Add("@ofclhrchy", officeHierarchyId);
                        dtParams.Add("@dtc_code", dtcCode);

                        dataLibrary.SQLExecuteNonQuery(updateQuery, dtParams);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError("Failed Catch block. Inside UpdateDTMaster_MSEDCL Method." + ex.Message);
            }
        }

        public async Task<List<object>> InsertUpdateMeterMode(List<UpdateMeterModeData> meters, string clientIp)

        {

            var json = Newtonsoft.Json.JsonConvert.SerializeObject(meters);

            var resultList = new List<object>();

            try

            {

                ParameterCollection parameters = new ParameterCollection();

                parameters.Add("@p_payload", json);

                parameters.Add("@p_client_ip", clientIp);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())

                {

                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(

                        "SELECT * FROM update_meterAttribute_from_json(@p_payload, @p_client_ip)",

                        parameters

                    );

                    foreach (DataRow row in dt.Rows)

                    {

                        resultList.Add(new

                        {

                            RequestId = row["request_id"],

                            MeterNumber = row["meter_number"],

                            ConsumerNumber = row["consumer_number"],

                            Attribute = row["attribute"],

                            Status = row["status"],

                            Message = row["message"]

                        });

                    }

                }

            }

            catch (Exception ex)

            {

                resultList.Add(new

                {

                    Status = "Error",

                    Message = ex.Message,

                    ClientIp = clientIp

                });

            }

            return resultList;

        }

        //public async Task<List<object>> InsertUpdateMeterMode(List<UpdateMeterModeData> meters, string clientIp)

        //{

        //    var json = Newtonsoft.Json.JsonConvert.SerializeObject(meters);

        //    var resultList = new List<object>();

        //    try

        //    {

        //        ParameterCollection parameters = new ParameterCollection();

        //        parameters.Add("@p_payload", json);

        //        parameters.Add("@client_ip", clientIp);

        //        using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstanceReadOnly())

        //        {

        //            DataTable dt = await dataLibrary.SQLGetDataTableAsync("CALL public.update_meter_from_json(@p_payload, @client_ip)", parameters);

        //        }

        //        resultList.Add(new

        //        {

        //            Status = "Success",

        //            Message = "Meters processed successfully",

        //            ClientIp = clientIp

        //        });

        //    }

        //    catch (Exception ex)

        //    {

        //        resultList.Add(new

        //        {

        //            Status = "Error",

        //            Message = ex.Message,

        //            ClientIp = clientIp

        //        });

        //    }

        //    return resultList;

        //}



        public async Task<List<CommunicationLog>> GetNSCDetailsAsync(string status, DateTime? fromDate, DateTime? toDate, string appid)
        {
            List<CommunicationLog> logs = new List<CommunicationLog>();
            try
            {
                string query = @"
            WITH ranked AS (
                SELECT 
                    id,
                    changetype,
                    appid,
                    requestpayload,
                    responsepayload,
                    syncrequired AS SyncRequired,
                    syncattempts AS SyncAttempts,
                    lastsync_date AS LastSync_date,
                    status,
                    createdon AS CreatedOn,
                    ROW_NUMBER() OVER (PARTITION BY appid ORDER BY id DESC) AS rn
                FROM communicationlog
                WHERE syncrequired = true 
                  AND changetype = 'NSC'
            )
            SELECT *
            FROM ranked
            WHERE rn = 1";
                ParameterCollection parameters = new ParameterCollection();

                if (!string.IsNullOrEmpty(status) &&
                    !string.Equals(status, "all", StringComparison.OrdinalIgnoreCase))
                {
                    query += " AND status = @status";
                    parameters.Add("@status", status);
                }
                else
                {
                    query += " AND status IN ('Failed', 'In progress')";
                }
                if (fromDate.HasValue)
                {
                    query += " AND CreatedOn >= @fromDate";
                    parameters.Add("@fromDate", fromDate.Value);
                }
                if (toDate.HasValue)
                {
                    query += " AND CreatedOn <= @toDate";
                    parameters.Add("@toDate", toDate.Value);
                }

                if (!string.IsNullOrWhiteSpace(appid))
                {
                    query += " AND appid = @appid";
                    parameters.Add("@appid", appid.Trim());
                }
                query += " LIMIT 2000";
                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(query, parameters);
                    foreach (DataRow row in dt.Rows)
                    {
                        logs.Add(new CommunicationLog
                        {
                            Id = row.Field<int>("id"),
                            ChangeType = row.Field<string>("changetype"),
                            AppId = row.Field<string>("appid"),
                            RequestPayload = row.Field<string>("requestpayload"),
                            ResponsePayload = row.Field<string>("responsepayload"),
                            SyncRequired = row.Field<bool>("SyncRequired"),
                            SyncAttempts = row.Field<int>("SyncAttempts"),
                            LastSync_date = row.IsNull("LastSync_date")
                                ? null
                                : row.Field<DateTime>("LastSync_date"),
                            Status = row.Field<string>("status"),
                            CreatedOn = row.Field<DateTime>("CreatedOn")
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetNSCDetailsAsync] Error: {ex.Message}");
            }
            return logs;
        }


        public async Task<List<CommunicationLog>> GetNSCFailedByAppIdAsync(List<string> statuses, string appId)
        {
            List<CommunicationLog> logs = new List<CommunicationLog>();
            try
            {
                var statusPlaceholders = statuses
                    .Select((s, i) => $"@status{i}")
                    .ToList();

                string query = $@"
            SELECT id, changetype, appid, requestpayload, responsepayload, 
                   syncrequired AS SyncRequired, syncattempts AS SyncAttempts, 
                   lastsync_date AS LastSync_date, status, createdon AS CreatedOn
            FROM communicationlog
            WHERE --status IN ({string.Join(",", statusPlaceholders)}) AND
               appid = @appid
              AND syncrequired = true order by id desc limit 1;";

                ParameterCollection parameters = new ParameterCollection();

                for (int i = 0; i < statuses.Count; i++)
                {
                    parameters.Add($"@status{i}", statuses[i]);
                }

                parameters.Add("@appid", appId);

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(query, parameters);
                    foreach (DataRow row in dt.Rows)
                    {
                        logs.Add(new CommunicationLog
                        {
                            Id = row.Field<int>("id"),
                            ChangeType = row.Field<string>("changetype"),
                            AppId = row.Field<string>("appid"),
                            RequestPayload = row.Field<string>("requestpayload"),
                            ResponsePayload = row.Field<string>("responsepayload"),
                            SyncRequired = row.Field<bool>("SyncRequired"),
                            SyncAttempts = row.Field<int>("SyncAttempts"),
                            LastSync_date = row.IsNull("LastSync_date") ? null : row.Field<DateTime>("LastSync_date"),
                            Status = row.Field<string>("status"),
                            CreatedOn = row.Field<DateTime>("CreatedOn")
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetNSCFailedByAppIdAsync] Error: {ex.Message}");
            }
            return logs;
        }

        public async Task<List<NscIsEdit>> GetNSCIsEditAsync()
        {
            var list = new List<NscIsEdit>();
            try
            {
                string query = @"SELECT attribute_name, is_editable FROM nsc_master_attributes";

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(query, new ParameterCollection());

                    foreach (DataRow row in dt.Rows)
                    {
                        list.Add(new NscIsEdit
                        {
                            AttributeName = row.Field<string>("attribute_name"),
                            IsEdit = row.Field<bool>("is_editable")
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NscIsEdit] Error: {ex.Message}");
            }

            return list;
        }
        public async Task<string> GetMeterNumberByMtrNo(string mtrno)
        {
            string meterNumber = string.Empty;
            string avgUnits = string.Empty;
            try
            {
                string query = @"SELECT * FROM meterinstallation where mtrno = @mtrno";

                ParameterCollection parameter = new ParameterCollection();
                parameter.Add("@mtrno", mtrno);
                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(query, parameter);
                    meterNumber = dt.Rows.Count > 0 ? dt.Rows[0]["mtrno"]?.ToString() : null;
                }

                if (meterNumber != null)
                {
                    DateTime lastMonthDate = DateTime.Now.AddMonths(-1);

                    // Normalize to first day of that month
                    DateTime lastMonthStart = new DateTime(
                        lastMonthDate.Year,
                        lastMonthDate.Month,
                        1
                    );

                    string queryForAvgUnit = @"SELECT * FROM mdm.monthwise_consumption_data WHERE meter_id = @meter_id AND month = @month";

                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@meter_id", meterNumber);
                    parameters.Add("@month", lastMonthStart);
                    using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                    {
                        DataTable dt = await dataLibrary.SQLGetDataTableAsync(queryForAvgUnit, parameters);
                        avgUnits = dt.Rows.Count > 0 && dt.Rows[0]["total_energy"] != DBNull.Value
                        ? dt.Rows[0].Field<decimal>("total_energy").ToString(CultureInfo.InvariantCulture)
                        : null;
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"avgUnits Error: {ex.Message}");
            }

            return avgUnits;
        }

        public async Task<MeterInstallationStatusResult> GetInstallationStatusAsync(string lookupKey, string lookupValue)
        {
            // Each server has its own implementation of this function.
            // The function encapsulates all lookup logic and table differences per server.
            // AMISPCode is passed so the function can apply server-specific logic if needed.
            string query = @"SELECT mdm_status, mdm_to_ubs_rms_status, ubs_rms_status, mdm_kno_status
                             FROM public.get_meter_installation_status(@lookupKey, @lookupValue, @amispCode)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@lookupKey", lookupKey);
            parameters.Add("@lookupValue", lookupValue);
            parameters.Add("@amispCode", sysConfiguration.AMISPCode);

            using (DataLibraryHelper dl = GetDataLibraryInstanceReadOnly())
            {
                DataTable dt = await dl.SQLGetDataTableAsync(query, parameters);

                if (dt == null || dt.Rows.Count == 0)
                {
                    return new MeterInstallationStatusResult
                    {
                        MdmStatus = "Pending",
                        MdmToUbsRmsStatus = "Pending",
                        UbsRmsStatus = "Pending",
                        MdmKnoStatus = "Pending"
                    };
                }

                return new MeterInstallationStatusResult
                {
                    MdmStatus = dt.Rows[0]["mdm_status"]?.ToString(),
                    MdmToUbsRmsStatus = dt.Rows[0]["mdm_to_ubs_rms_status"]?.ToString(),
                    UbsRmsStatus = dt.Rows[0]["ubs_rms_status"]?.ToString(),
                    MdmKnoStatus = dt.Rows[0]["mdm_kno_status"]?.ToString()
                };
            }
        }

        /// <summary>
        /// Delete Meter Installation Async
        /// </summary>
        /// <param name="meterDetails"></param>
        /// <param name="operationName"></param>
        /// <returns></returns>
        public object DeleteMeterInstallationAsync(MeterInstallation meterDetails, string operationName)
        {
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };
                //meterDetails.Extension = JsonSerializer.Deserialize<JsonElement>(meterDetails.Extension);
                var jsonRequest = JsonSerializer.Serialize(meterDetails, options);

                var param = new ParameterCollection();
                param.Add("@p_request", jsonRequest);
                return dataLibrary.ExecuteScalarWithoutTransaction("select process_permanent_disconnection(@p_request::jsonb)", param);
            }
        }

        public async Task<List<NSCDashboardResponse>> GetNSCDashboardAsync(
     string fromdate,
     string todate,
     string hierarchy)
        {
            //var result = new NSCDashboardResponse();
            var result = new List<NSCDashboardResponse>();

            try
            {
                string query = @"select * from public.fetch_nsc_dashboard_count(
                   @fromdate::timestamp, 
                   @todate::timestamp,
                   @hierarchy)";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@fromdate", fromdate);
                parameters.Add("@todate", todate);
                parameters.Add("@hierarchy", hierarchy);

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(query, parameters);

                    foreach (DataRow row in dt.Rows)
                    {
                        result.Add(new NSCDashboardResponse
                        {
                            Level_Name = row["level_name"].ToString(),
                            Level_Code = row["level_code"].ToString(),

                            Total_NSC_Received_at_MDM =
                                Convert.ToInt32(row["Total_NSC_Received_at_MDM"]),

                            Total_NSC_Received_at_WFM =
                                Convert.ToInt32(row["Total_NSC_Received_at_WFM"]),

                            Total_Installed_in_WFM =
                                Convert.ToInt32(row["Total_Installed_in_WFM"]),

                            Total_Pending_for_Installation =
                                Convert.ToInt32(row["Total_Pending_for_Installation"]),

                            Total_NSC_Acknowledgement_Received_from_UBS =
                                Convert.ToInt32(row["Total_NSC_Acknowledgement_Received_from_UBS"]),

                            Total_NSC_Installation_Data_Pushed_to_UBS =
                                Convert.ToInt32(row["Total_NSC_Installation_Data_Pushed_to_UBS"]),

                            Total_K_No_Received_from_UBS =
                                Convert.ToInt32(row["Total_K_No_Received_from_UBS"]),

                            Total_K_No_Synced_with_WFM =
                                Convert.ToInt32(row["Total_K_No_Synced_with_WFM"])
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NSCDashboard] Error: {ex.Message}");
            }

            return result;

        }
        public DataSet GetNSCDashboardDetailsByConsumerNOAsync(string type, string ConsumerNO)
        {
            //DataSet dataset = new DataSet();
            //DataTable dtDetails = null;

            //string query = @"SELECT *  FROM public.get_nsc_dashboard_details_by_consumerNO( @ConsumerNO,@type )";

            //ParameterCollection parameters = new ParameterCollection();          
            //parameters.Add("@ConsumerNO", ConsumerNO);
            //parameters.Add("@type", type);

            //using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            //{
            //    dtDetails = dataLibrary.SQLGetDataTable(query, parameters);
            //}

            DataSet dataset = new DataSet();
            DataTable dtDetails = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                // STEP 1: Get last refresh time 
                string lastRefreshQuery = @"
            SELECT (pg_stat_file(
                      pg_relation_filepath('public.nsc_view_hierarchy'::regclass)
                   )).modification AS last_refresh";

                DataTable dtRefresh = dataLibrary.SQLGetDataTable(lastRefreshQuery, new ParameterCollection());

                bool refreshRequired = true;

                if (dtRefresh != null && dtRefresh.Rows.Count > 0)
                {
                    DateTime lastRefreshTime =
                        Convert.ToDateTime(dtRefresh.Rows[0]["last_refresh"]);

                    refreshRequired =
                        (DateTime.Now - lastRefreshTime).TotalMinutes > 5;
                }


                if (refreshRequired)
                {
                    dataLibrary.SQLExecuteNonQuery(
                        "REFRESH MATERIALIZED VIEW public.nsc_view_hierarchy;",
                        new ParameterCollection(),
                        false,
                        null,
                        null,
                        0
                    );
                }


                string query = @"
                            SELECT *
                            FROM public.fetch_nsc_dashboard_details_by_consumer_no(@ConsumerNO,@type)";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@ConsumerNO", ConsumerNO);
                parameters.Add("@type", type);

                dtDetails = dataLibrary.SQLGetDataTable(query, parameters);
            }


            if (dtDetails?.Rows.Count > 0)
            {
                dtDetails.TableName = "NSCDashboardDetails";

                dtDetails.Columns["consumerno"].ColumnName = "ConsumerNo";
                dtDetails.Columns["consumername"].ColumnName = "ConsumerName";
                dtDetails.Columns["phase"].ColumnName = "Phase";
                dtDetails.Columns["paymentmode"].ColumnName = "PaymentMode";
                dtDetails.Columns["installtype"].ColumnName = "InstallType";

                dtDetails.Columns["zone"].ColumnName = "Zone";
                dtDetails.Columns["circle"].ColumnName = "Circle";
                dtDetails.Columns["division"].ColumnName = "Division";
                dtDetails.Columns["subdivision"].ColumnName = "Subdivision";

                dtDetails.Columns["applicationid"].ColumnName = "RequestId";
                dtDetails.Columns["applicationdate"].ColumnName = "RequestDateTime";

                dtDetails.Columns["push_status"].ColumnName = "PushStatus";
                dtDetails.Columns["push_timestamp"].ColumnName = "PushTimestamp";

                dtDetails.Columns["installation_status"].ColumnName = "InstallationStatus";
                dtDetails.Columns["installation_timestamp"].ColumnName = "InstallationTimestamp";

                dtDetails.Columns["ubs_response"].ColumnName = "UBSResponse";
                dtDetails.Columns["meter_sync_date"].ColumnName = "MeterSyncDate";
                dtDetails.Columns["meter_sync_remark"].ColumnName = "MeterSyncRemark";

                dtDetails.Columns["kno"].ColumnName = "KNo";
                dtDetails.Columns["kno_received"].ColumnName = "KNoReceived";
                dtDetails.Columns["kno_received_date"].ColumnName = "KNoReceivedDate";
                dtDetails.Columns["kno_synced"].ColumnName = "KNoSynced";
                dtDetails.Columns["kno_sync_date"].ColumnName = "KNoSyncDate";
                dtDetails.Columns["mtrno"].ColumnName = "MtrNo";

                dataset.Tables.Add(dtDetails);
            }

            return dataset;
        }
        #region NSC WORKFLOW Repo
        public List<NSCReportResponse> GetNSCDashboardDetailsAsyncUp(
        DateTime fromDate,
        DateTime toDate,
        string zone,
        string circle,
        string division,
        string subdivision,
        int pageStart,
        int pageEnd)
        {
            DataTable dtDetails;

            string query = @"
        SELECT *
        FROM public.rpt_nsc_application_lifecycle(
            @FromDate,
            @ToDate,
            @Zone,
            @Circle,
            @Division,
            @Subdivision,
            @PageStart,
            @PageEnd
        )";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@FromDate", fromDate);
            parameters.Add("@ToDate", toDate);

            // Using string.IsNullOrEmpty or passing explicit empty strings/nulls handles type mapping cleanly
            parameters.Add("@Zone", string.IsNullOrWhiteSpace(zone) ? DBNull.Value : zone);
            parameters.Add("@Circle", string.IsNullOrWhiteSpace(circle) ? DBNull.Value : circle);
            parameters.Add("@Division", string.IsNullOrWhiteSpace(division) ? DBNull.Value : division);
            parameters.Add("@Subdivision", string.IsNullOrWhiteSpace(subdivision) ? DBNull.Value : subdivision);

            parameters.Add("@PageStart", pageStart);
            parameters.Add("@PageEnd", pageEnd);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                // If your custom ParameterCollection/DataLibraryHelper supports explicit DbTypes, 
                // ensure these string parameters are bound as DbType.String or NpgsqlDbType.Text.
                dtDetails = dataLibrary.SQLGetDataTable(query, parameters);
            }

            List<NSCReportResponse> result = new();

            if (dtDetails != null && dtDetails.Rows.Count > 0)
            {
                foreach (DataRow row in dtDetails.Rows)
                {
                    result.Add(new NSCReportResponse
                    {
                        TotalRecords = row["total_records"] == DBNull.Value ? 0 : Convert.ToInt32(row["total_records"]),
                        SerialNo = row["serial_no"] == DBNull.Value ? 0 : Convert.ToInt32(row["serial_no"]),
                        ApplicationId = row["application_id"]?.ToString(),
                        ApplicationDate = row["application_date"] == DBNull.Value ? null : Convert.ToDateTime(row["application_date"]),

                        ZoneCode = row["zone_code"]?.ToString(),
                        ZoneName = row["zone_name"]?.ToString(),

                        CircleCode = row["circle_code"]?.ToString(),
                        CircleName = row["circle_name"]?.ToString(),

                        DivisionCode = row["division_code"]?.ToString(),
                        DivisionName = row["division_name"]?.ToString(),

                        SubdivisionCode = row["subdivision_code"]?.ToString(),
                        SubdivisionName = row["subdivision_name"]?.ToString(),

                        ConsumerName = row["consumer_name"]?.ToString(),
                        InstallationAddress = row["installation_address"]?.ToString(),

                        CategoryCode = row["category_code"]?.ToString(),
                        MeterCode = row["meter_code"]?.ToString(),
                        MeterPhase = row["meter_phase"]?.ToString(),

                        NscAssetInsertDateTime = row["nsc_asset_insert_datetime"] == DBNull.Value
                            ? null
                            : Convert.ToDateTime(row["nsc_asset_insert_datetime"]),

                        WfmPushDateTime = row["wfm_push_datetime"] == DBNull.Value
                            ? null
                            : Convert.ToDateTime(row["wfm_push_datetime"]),

                        WfmResponse = row["wfm_response"]?.ToString(),

                        WfmCompletionDateTime = row["wfm_completion_datetime"] == DBNull.Value
                            ? null
                            : Convert.ToDateTime(row["wfm_completion_datetime"]),

                        JhatpatPushDateTime = row["jhatpat_push_datetime"] == DBNull.Value
                            ? null
                            : Convert.ToDateTime(row["jhatpat_push_datetime"]),

                        AccountIdReceivedRms = row["account_id_received_rms"]?.ToString(),

                        AccountIdReceivedDateTime = row["account_id_received_datetime"] == DBNull.Value
                            ? null
                            : Convert.ToDateTime(row["account_id_received_datetime"]),

                        ApplicationStatus = row["application_status"]?.ToString(),
                        Remarks = row["Remarks"]?.ToString()
                    });
                }
            }

            return result;
        }
        #endregion
        public DataTable GetNSCDashboardDetailsAsync(RangeRequest request, string type, string p_offhierarchy, string p_offhierarchy_name)
        {
            DataSet dataset = new DataSet();
            DataTable dtDetails = null;
            DateTime? fromdate = null;
            DateTime? todate = null;

            if (request.Filters?.Count > 0)
            {
                if (request.Filters.ContainsKey("installationDateFrom"))
                {
                    fromdate = Convert.ToDateTime(request.Filters["installationDateFrom"]);
                }

                if (request.Filters.ContainsKey("installationDateTo"))
                {
                    todate = Convert.ToDateTime(request.Filters["installationDateTo"]);
                }
            }
            string query = @"SELECT * 
                     FROM public.fetch_nsc_dashboard_tables_details(
                         @fromdate::timestamp, 
                         @todate::timestamp, 
                         @p_offhierarchy,
                         @type, 
                         @p_offhierarchy_name                         
                     )";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@fromdate", fromdate);
            parameters.Add("@todate", todate);
            parameters.Add("@type", type);
            parameters.Add("@p_offhierarchy", p_offhierarchy);
            parameters.Add("@p_offhierarchy_name", p_offhierarchy_name);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtDetails = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtDetails?.Rows.Count > 0)
            {
                dtDetails.TableName = "NSCDashboardDetails";

                dtDetails.Columns["consumerno"].ColumnName = "ConsumerNo";
                dtDetails.Columns["consumername"].ColumnName = "ConsumerName";
                dtDetails.Columns["applicationid"].ColumnName = "ApplicationId";
                dtDetails.Columns["phase"].ColumnName = "Phase";
                dtDetails.Columns["paymentmode"].ColumnName = "PaymentMode";
                dtDetails.Columns["installtype"].ColumnName = "InstallType";

                dtDetails.Columns["zone"].ColumnName = "Zone";
                dtDetails.Columns["circle"].ColumnName = "Circle";
                dtDetails.Columns["division"].ColumnName = "Division";
                dtDetails.Columns["subdivision"].ColumnName = "Subdivision";

                dtDetails.Columns["applicationid"].ColumnName = "RequestId";
                //dtDetails.Columns["applicationdate"].ColumnName = "RequestDateTime";

                dtDetails.Columns["requestdatetime"].ColumnName = "RequestDateTime";
                dtDetails.Columns["validationstatus"].ColumnName = "ValidationStatus";

                dtDetails.Columns["syncrequired"].ColumnName = "SyncRequired";
                dtDetails.Columns["syncremarks"].ColumnName = "SyncRemarks";

                //dtDetails.Columns["ubs_response"].ColumnName = "UBSResponse";
                //dtDetails.Columns["meter_sync_date"].ColumnName = "MeterSyncDate";
                //dtDetails.Columns["meter_sync_remark"].ColumnName = "MeterSyncRemark";

                dtDetails.Columns["kno"].ColumnName = "KNo";
                dtDetails.Columns["knosyncrequired"].ColumnName = "knosyncrequired";
                //dtDetails.Columns["kno_synced"].ColumnName = "KNoSynced";
                //dtDetails.Columns["kno_sync_date"].ColumnName = "KNoSyncDate";
                //dtDetails.Columns["mtrno"].ColumnName = "MtrNo";

                dataset.Tables.Add(dtDetails);
            }

            return dtDetails;
        }

        public async Task<WfmApiSchedulerConfig> GetMdmConfigAsync()
        {
            WfmApiSchedulerConfig config = null;

            try
            {
                string query = @"
            SELECT 
                job_name,
                api_url,
                interval_hours,
                gaa_hierarchy_type,
                hierarchy_code,
                date_from,
                date_to,
                get_data,
                is_active
            FROM api_scheduler_config
            WHERE job_name = 'mdm_summary_dashboard'
              AND is_active = true
            LIMIT 1";

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(query, new ParameterCollection());

                    if (dt.Rows.Count > 0)
                    {
                        DataRow row = dt.Rows[0];

                        config = new WfmApiSchedulerConfig
                        {
                            JobName = row.Field<string>("job_name"),
                            ApiUrl = row.Field<string>("api_url"),
                            IntervalHours = row.Field<int>("interval_hours"),
                            GaaHierarchyType = row.Field<string>("gaa_hierarchy_type"),
                            HierarchyCode = row.Field<string>("hierarchy_code"),
                            DateFrom = ConvertToDateTime(row["date_from"]),
                            DateTo = ConvertToDateTime(row["date_to"]),
                            GetData = row.Field<string>("get_data")
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetMdmConfigAsync] Error: {ex.Message}");
            }

            return config;
        }

        public async Task UpsertMdmRecord(WfmMdmRecord r)
        {
            string query = @"
INSERT INTO mdm_nsc_summary (
    application_id,
    zone_name, zone_code,
    circle_name, circle_code,
    division_name, division_code,
    subdivision_name, subdivision_code,
    consumer_number,
    l1_approval_status,
    l2_approval_status,
    data_push_to_mdm,
    data_push_to_mdm_date,
    data_push_to_ubs,
    data_push_to_ubs_date,
    acknowledgement_status,
    acknowledgement_timestamp,
    raw_payload,
    updated_at
)
VALUES (
    @application_id,
    @zone_name, @zone_code,
    @circle_name, @circle_code,
    @division_name, @division_code,
    @subdivision_name, @subdivision_code,
    @consumer_number,
    @l1_approval_status,
    @l2_approval_status,
    @data_push_to_mdm,
    @data_push_to_mdm_date,
    @data_push_to_ubs,
    @data_push_to_ubs_date,
    @acknowledgement_status,
    @acknowledgement_timestamp,
    CAST(@raw_payload AS jsonb),
    NOW()
)
ON CONFLICT (application_id)
DO UPDATE SET
    zone_name = EXCLUDED.zone_name,
    zone_code = EXCLUDED.zone_code,
    circle_name = EXCLUDED.circle_name,
    circle_code = EXCLUDED.circle_code,
    division_name = EXCLUDED.division_name,
    division_code = EXCLUDED.division_code,
    subdivision_name = EXCLUDED.subdivision_name,
    subdivision_code = EXCLUDED.subdivision_code,
    consumer_number = EXCLUDED.consumer_number,

    l1_approval_status = EXCLUDED.l1_approval_status,
    l2_approval_status = EXCLUDED.l2_approval_status,

    data_push_to_mdm = EXCLUDED.data_push_to_mdm,
    data_push_to_mdm_date = EXCLUDED.data_push_to_mdm_date,

    data_push_to_ubs = EXCLUDED.data_push_to_ubs,
    data_push_to_ubs_date = EXCLUDED.data_push_to_ubs_date,

    acknowledgement_status = EXCLUDED.acknowledgement_status,
    acknowledgement_timestamp = EXCLUDED.acknowledgement_timestamp,

    raw_payload = EXCLUDED.raw_payload,
    updated_at = NOW()
";

            try
            {
                using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
                {
                    var parameters = new ParameterCollection();

                    parameters.Add("@application_id", r.application_id);
                    parameters.Add("@zone_name", r.zone_name);
                    parameters.Add("@zone_code", r.zone_code);
                    parameters.Add("@circle_name", r.circle_name);
                    parameters.Add("@circle_code", r.circle_code);
                    parameters.Add("@division_name", r.division_name);
                    parameters.Add("@division_code", r.division_code);
                    parameters.Add("@subdivision_name", r.subdivision_name);
                    parameters.Add("@subdivision_code", r.subdivision_code);
                    parameters.Add("@consumer_number", r.consumer_number);

                    parameters.Add("@l1_approval_status", r.l1_approval_status);
                    parameters.Add("@l2_approval_status", r.l2_approval_status);

                    parameters.Add("@data_push_to_mdm", r.data_push_to_mdm);
                    parameters.Add("@data_push_to_mdm_date", r.data_push_to_mdm_date);

                    parameters.Add("@data_push_to_ubs", r.data_push_to_ubs);
                    parameters.Add("@data_push_to_ubs_date", r.data_push_to_ubs_date);

                    parameters.Add("@acknowledgement_status", r.acknowledgement_status);
                    parameters.Add("@acknowledgement_timestamp", r.acknowledgement_timestamp);

                    var json = JsonSerializer.Serialize(r);
                    parameters.Add("@raw_payload", json);

                    dataLibrary.SQLExecuteNonQuery(query, parameters, false);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UpsertMdmRecord] Error: {ex.Message}");
            }
        }
        private DateTime ConvertToDateTime(object value)
        {
            return value switch
            {
                DateTime dt => dt,
                DateOnly d => d.ToDateTime(TimeOnly.MinValue),
                string s => DateTime.Parse(s),
                _ => throw new Exception("Invalid date format")
            };
        }

        /// <summary>
        /// process mi data further nto meter installation history and service connection table
        /// </summary>
        /// <param name="meterDetails"></param>
        /// <param name="operationName"></param>
        /// <param name="dataLibrary"></param>
        /// <returns></returns>
        public object AddMeterInstallationAsync(MeterInstallation meterDetails, string operationName, DataLibraryHelper dataLibrary)
        {
            //using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            //{
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            //meterDetails.Extension = JsonSerializer.Deserialize<JsonElement>(meterDetails.Extension);
            var jsonRequest = JsonSerializer.Serialize(meterDetails, options);

            var param = new ParameterCollection();
            param.Add("@p_request", jsonRequest);
            return dataLibrary.ExecuteScalarWithoutTransaction("select process_meter_installation_history_service_connection(@p_request::jsonb)", param);

            //}
        }

        public bool Update(MeterInstallation installationDetails, int tenantID, int userID)
        {
            throw new NotImplementedException();
        }
        public async Task<List<WFMInstallationReportResponse>> GetWFMInstallationReport(
    string region = null,
            string zone = null,
    string circle = null)
        {
            List<WFMInstallationReportResponse> result = new();

            try
            {
                string query = @"
            SELECT *
            FROM get_wfm_installation_report(
                @p_region,
                @p_zone,
                @p_circle
            ) ";

                ParameterCollection parameters = new ParameterCollection();

                parameters.Add("@p_region",
                    string.IsNullOrWhiteSpace(region) ? DBNull.Value : region);

                parameters.Add("@p_zone",
                    string.IsNullOrWhiteSpace(zone) ? DBNull.Value : zone);

                parameters.Add("@p_circle",
                    string.IsNullOrWhiteSpace(circle) ? DBNull.Value : circle);

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(query, parameters);

                    result = dt.AsEnumerable()
                        .Select(row => new WFMInstallationReportResponse
                        {
                            Region = row["region"]?.ToString(),
                            Zone = row["zone"]?.ToString(),
                            Circle = row["circle"]?.ToString(),
                            InstlType = row["installation_type"]?.ToString(),

                            TotalInstallation = row["total_installation"] == DBNull.Value
                                ? 0
                                : Convert.ToInt64(row["total_installation"]),

                            PendingForApprovalInWFM = row["pending_for_approval_in_wfm"]?.ToString(),

                            DataPushToMSEDCL = row["data_push_to_msedcl"] == DBNull.Value
                                ? 0
                                : Convert.ToInt64(row["data_push_to_msedcl"]),

                            ConsumerInError = row["consumer_in_error"] == DBNull.Value
                                ? 0
                                : Convert.ToInt64(row["consumer_in_error"]),

                            RejectedByMSEDCL = row["rejected_by_msedcl"] == DBNull.Value
                                ? 0
                                : Convert.ToInt64(row["rejected_by_msedcl"])
                        })
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetWFMInstallationReport] Error: {ex.Message}");
            }

            return result;
        }
    }
}
