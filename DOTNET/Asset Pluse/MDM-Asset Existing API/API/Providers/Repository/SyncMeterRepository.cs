using DocumentFormat.OpenXml.Math;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Providers.Repository.Data;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class SyncMeterRepository : BaseApplicationRepository, ISyncMeterRepository
    {
        private readonly ICommonRepository _commonRepository;
        public SyncMeterRepository(AssetStoreContext assetStoreContext, ICommonRepository commonRepository) : base(assetStoreContext)
        {
            _commonRepository=commonRepository;
        }

        public DataSet GetSyncMeterDashboard()
        {
            DataSet dataSet = null;

            var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

            List<int> officeHierarchyIds = result.hierarchyIds;
            string networkHierarchy = result.networkHierarchy;

            //string syncSummaryQuery = @"SELECT instltype,COUNT(*) AS metercount, ROUND(100.0*SUM(CASE WHEN syncrequired = false THEN 1 ELSE 0 END)/COUNT(1),2) AS synced,
            //                            ROUND(100.0*SUM(CASE WHEN syncrequired =true THEN 1 ELSE 0 END)/COUNT(1),2) AS notsynced,
            //                            SUM(CASE WHEN  syncrequired = false THEN 1 ELSE 0 END) AS syncedcount,
            //                            SUM(CASE WHEN  syncrequired = true THEN 1 ELSE 0 END) AS notsyncedcount
            //                            FROM meterinstallation WHERE instltype IN 
            //                            ('WC Meter','DT Meter', 'Feeder Meter','LTCT Meter','HTCT Meter') GROUP BY instltype;

            //                            SELECT
            //                            SUM(CASE WHEN s.sync1 = 'UPDATED' THEN 1 ELSE 0 END) AS initial_sync_received,
            //                            SUM(CASE WHEN s.sync1 = 'RECEIVED' THEN 1 ELSE 0 END) AS initial_sync_pending
            //                            FROM meterinstallation m
            //                            LEFT JOIN initialmastersync s
            //                            ON m.mtrno = s.metersrno;";


            string syncSummaryQuery = @"SELECT
	M.INSTLTYPE,
	COUNT(*) AS METERCOUNT,
	ROUND(
		100.0 * COUNT(*) FILTER (
			WHERE
				M.SYNCREQUIRED = FALSE
				AND (COALESCE(array_length(@OFFICEHIERARCHYIDS, 1), 0) = 0 OR M.OFCLHRCHY = ANY (@OFFICEHIERARCHYIDS))
				AND (@NETWORKHIERARCHY IS NULL OR M.NWDVCCODE ILIKE @NETWORKHIERARCHY)
		) / COUNT(*),
		2
	) AS SYNCED,
	ROUND(
		100.0 * COUNT(*) FILTER (
			WHERE
				M.SYNCREQUIRED = TRUE
				AND (COALESCE(array_length(@OFFICEHIERARCHYIDS, 1), 0) = 0  OR M.OFCLHRCHY = ANY (@OFFICEHIERARCHYIDS))
				AND (@NETWORKHIERARCHY IS NULL OR M.NWDVCCODE ILIKE @NETWORKHIERARCHY)
		) / COUNT(*),
		2
	) AS NOTSYNCED,
	COUNT(*) FILTER (
		WHERE
			M.SYNCREQUIRED = FALSE
			AND (COALESCE(array_length(@OFFICEHIERARCHYIDS, 1), 0) = 0  OR M.OFCLHRCHY = ANY (@OFFICEHIERARCHYIDS))
				AND (@NETWORKHIERARCHY IS NULL OR M.NWDVCCODE ILIKE @NETWORKHIERARCHY)
	) AS SYNCEDCOUNT,
	COUNT(*) FILTER (
		WHERE
			M.SYNCREQUIRED = TRUE
			AND (COALESCE(array_length(@OFFICEHIERARCHYIDS, 1), 0) = 0  OR M.OFCLHRCHY = ANY (@OFFICEHIERARCHYIDS))
				AND (@NETWORKHIERARCHY IS NULL OR M.NWDVCCODE ILIKE @NETWORKHIERARCHY)
	) AS NOTSYNCEDCOUNT,
	IMS.INITIAL_SYNC_RECEIVED,
	IMS.INITIAL_SYNC_PENDING
FROM
	METERINSTALLATION M
	CROSS JOIN (
		SELECT
			COUNT(*) FILTER (
				WHERE
					S.SYNC1 = 'UPDATED'
			) AS INITIAL_SYNC_RECEIVED,
			COUNT(*) FILTER (
				WHERE
					S.SYNC1 = 'RECEIVED'
			) AS INITIAL_SYNC_PENDING
		FROM
			METERINSTALLATION MI
			LEFT JOIN INITIALMASTERSYNC S ON MI.MTRNO = S.METERSRNO
		WHERE (COALESCE(array_length(@OFFICEHIERARCHYIDS, 1), 0) = 0  OR MI.OFCLHRCHY = ANY (@OFFICEHIERARCHYIDS))
				AND (@NETWORKHIERARCHY IS NULL OR MI.NWDVCCODE ILIKE @NETWORKHIERARCHY)
	) IMS
WHERE
	M.INSTLTYPE IN (
		'WC Meter','DT Meter','Feeder Meter','LTCT Meter','HTCT Meter'	)
GROUP BY
	M.INSTLTYPE,IMS.INITIAL_SYNC_RECEIVED,IMS.INITIAL_SYNC_PENDING;";




            string consumerInitialPending = @"SELECT 
                                            vh.l2_name AS zone,
                                            vh.l4_name AS division,
                                            vh.l5_name AS subdivision,
                                            mi.consumno AS consumer_number,
                                            mi.mtrno AS meter_number,
                                            mi.instltype AS meter_type,
                                            mi.instldate AS installation_date,

                                            CASE 
                                                WHEN s.metersrno IS NOT NULL THEN 'Received'
                                                ELSE 'Not Received'
                                            END AS initial_sync_status,

                                            CURRENT_DATE - mi.instldate::date AS days_since_installation,

                                            CASE 
                                                WHEN s.metersrno IS NULL 
                                                THEN 'Initial sync pending'
                                                ELSE 'Initial sync received'
                                            END AS remarks

                                        FROM meterinstallation mi
                                        LEFT JOIN initialmastersync s
                                            ON mi.mtrno = s.metersrno
                                        LEFT JOIN view_hierarchy vh
                                            ON vh.meter_id = mi.mtrno

                                        WHERE mi.instltype IN ('HTCT Meter','LTCT Meter','WC Meter') AND s.metersrno IS NULL
AND (COALESCE(array_length(@OFFICEHIERARCHYIDS, 1), 0) = 0 OR mi.ofclhrchy = ANY(@officeHierarchyIds))
AND (@networkHierarchy IS NULL OR mi.nwdvccode ILIKE @networkHierarchy)
AND EXISTS (SELECT 1 FROM initialmastersync)
                                        ORDER BY vh.l2_name, vh.l4_name, vh.l5_name;";

            string synceDateQuery = @"WITH DateSeries AS ( SELECT CURRENT_DATE - INTERVAL '6 days' + (INTERVAL '1 day' * gs) AS L2_Date FROM generate_series(0, 6) AS gs),

                                    InstlTypes AS ( SELECT DISTINCT InstlType FROM MeterInstallation WHERE InstlType IN ('WC Meter', 'DT Meter', 'Feeder Meter')),

                                    InstallationData AS ( SELECT InstlType, CAST(CreatedDate AS DATE) AS L2_Date, COUNT(1) AS COUNT FROM MeterInstallation
                                    WHERE Syncrequired IS TRUE
                                    AND CAST(CreatedDate AS DATE) >= CURRENT_DATE - INTERVAL '6 days'
                                    AND InstlType IN ('WC Meter', 'DT Meter', 'Feeder Meter')
                                    AND  (COALESCE(array_length(@OFFICEHIERARCHYIDS, 1), 0) = 0 OR ofclhrchy = ANY(@officeHierarchyIds))
									AND (@networkHierarchy IS NULL OR nwdvccode ILIKE @networkHierarchy)
    
                                    GROUP BY InstlType, CAST(CreatedDate AS DATE))

                                    SELECT ds.L2_Date, it.InstlType, COALESCE(id.COUNT, 0) AS COUNT FROM DateSeries ds CROSS JOIN InstlTypes it
                                    LEFT JOIN InstallationData id ON ds.L2_Date = id.L2_Date AND it.InstlType = id.InstlType

                                    UNION ALL

                                    SELECT NULL::DATE AS L2_Date, InstlType, SUM(COALESCE(COUNT, 0)) AS COUNT
                                    FROM ( SELECT InstlType, CAST(CreatedDate AS DATE) AS L2_Date, COUNT(1) AS COUNT FROM MeterInstallation
                                        WHERE Syncrequired IS TRUE
                                        AND CAST(CreatedDate AS DATE) < CURRENT_DATE - INTERVAL '6 days'
                                        AND InstlType IN ('WC Meter', 'DT Meter', 'Feeder Meter')
                                    AND  (COALESCE(array_length(@OFFICEHIERARCHYIDS, 1), 0) = 0  OR ofclhrchy = ANY(@officeHierarchyIds))
									AND (@networkHierarchy IS NULL OR nwdvccode ILIKE @networkHierarchy)
                                        GROUP BY InstlType, CAST(CreatedDate AS DATE)
                                    ) AS InstallationData
                                    GROUP BY InstlType
                                    ORDER BY InstlType, L2_Date;";

            //string syncRemarksQuery = @"SELECT instltype, SPLIT_PART(syncremarks, 'ErrorMsg: ', 2) AS ErrMsg,count(1)
            //                            FROM MeterInstallation WHERE instltype IN ('WC Meter', 'DT Meter', 'Feeder Meter') AND SyncRequired IS TRUE AND syncremarks is not null
            //                          GROUP BY InstlType, ErrMsg having count(1) > 1 ORDER BY count(1) desc, InstlType, ErrMsg  limit 7";

            string syncRemarksQuery = @"WITH RankedData AS (
                                        SELECT instltype, SPLIT_PART(syncremarks, 'ErrorMsg: ', 2) AS ErrMsg, COUNT(1) AS ErrCount,
                                        ROW_NUMBER() OVER ( PARTITION BY instltype ORDER BY COUNT(1) DESC, SPLIT_PART(syncremarks, 'ErrorMsg: ', 2)) AS RowNum
                                        FROM MeterInstallation 
                                        WHERE instltype IN ('WC Meter', 'DT Meter', 'Feeder Meter') AND SyncRequired IS TRUE AND syncremarks IS NOT NULL
                                    AND  (COALESCE(array_length(@OFFICEHIERARCHYIDS, 1), 0) = 0  OR ofclhrchy = ANY(@officeHierarchyIds))
									AND (@networkHierarchy IS NULL OR nwdvccode ILIKE @networkHierarchy)
                                        GROUP BY instltype, SPLIT_PART(syncremarks, 'ErrorMsg: ', 2) HAVING COUNT(1) > 1)

                                        SELECT instltype, ErrMsg, ErrCount as Count FROM RankedData WHERE RowNum <= 7 ORDER BY instltype, RowNum;";


            // string syncRemarksQuery = "SELECT * FROM GetSyncRemarksData()";


            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@officeHierarchyIds", officeHierarchyIds);
            parameters.Add("@networkHierarchy", $"%{networkHierarchy}%");

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataSet = new DataSet();
                dataSet.Tables.Add(dataLibrary.SQLGetDataTable(syncSummaryQuery, parameters));
                dataSet.Tables.Add(dataLibrary.SQLGetDataTable(synceDateQuery, parameters));
                dataSet.Tables.Add(dataLibrary.SQLGetDataTable(syncRemarksQuery, parameters));
                dataSet.Tables.Add(dataLibrary.SQLGetDataTable(consumerInitialPending, parameters));
            }

            return dataSet;
        }

        public DataTable DownloadConsumerSyncRemarksDetails()
        {
            DataTable dataTable = null;

            string sqlQuery = @"SELECT SubStationName, FeederName, DtName, ConsumerName, mi.Consumno, mi.Mtrno, mi.InstlType, mi.InstlDate, mi.NwDvcCode, mi.SyncAttemptCount, 
                                mi.LastAttemptSyncDateTime, mi.SyncRemarks AS ErrMsg, mi.CreatedDate
                                FROM MeterInstallation mi
                                LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode and mi.ofclhrchy = ss.ofclhrchy
                                LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id = fm.pss and mi.ofclhrchy = fm.ofclhrchy
                                LEFT JOIN DtMaster dm ON split_part(mi.NwDvcCode,'/', 3) = dm.DtCode and mi.ofclhrchy = dm.ofclhrchy
                                WHERE mi.Syncrequired IS TRUE AND mi.SyncRemarks is not null
                                AND mi.InstlType = 'WC Meter'
                                ORDER BY CAST(mi.CreatedDate AS DATE);";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(sqlQuery, new ParameterCollection());
            }
            dataTable.TableName = "ConsumerSyncRemarksDetails";
            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["SubStationName"].ColumnName = "SubstationName";
                dataTable.Columns["FeederName"].ColumnName = "FeederName";
                dataTable.Columns["DtName"].ColumnName = "DTName";
                dataTable.Columns["ConsumerName"].ColumnName = "ConsumerName";
                dataTable.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dataTable.Columns["MtrNo"].ColumnName = "MeterNumber";
                dataTable.Columns["InstlType"].ColumnName = "InstallationType";
                dataTable.Columns["InstlDate"].ColumnName = "InstallationDate";
                dataTable.Columns["NwDvcCode"].ColumnName = "NetworkHierarchy";
                dataTable.Columns["SyncAttemptCount"].ColumnName = "SyncAttemptCount";
                dataTable.Columns["LastAttemptSyncDateTime"].ColumnName = "LastAttemptSyncDateTime";
                dataTable.Columns["ErrMsg"].ColumnName = "SyncRemork";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                //dataTable.TableName = "ConsumerSyncRemarksDetails";
            }

            return dataTable;
        }

        public DataTable GetDTSyncRemarksDetails()
        {
            DataTable dataTable = null;

            string sqlQuery = @"SELECT SubStationName, FeederName, DtName, DtCapacity, mi.Mtrno, mi.InstlType, 
                                mi.InstlDate, mi.NwDvcCode, mi.SyncAttemptCount, mi.LastAttemptSyncDateTime, mi.SyncRemarks AS ErrMsg, mi.CreatedDate
                                FROM MeterInstallation as mi
                                LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode and mi.ofclhrchy = ss.ofclhrchy
                                LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id =  fm.pss and mi.ofclhrchy = fm.ofclhrchy 
                                LEFT JOIN DtMaster dm ON split_part(mi.NwDvcCode,'/', 3) = dm.DtCode and mi.ofclhrchy = dm.ofclhrchy
                                WHERE mi.Syncrequired IS TRUE AND mi.SyncRemarks is not null
                                --AND CAST(mi.CreatedDate AS DATE) >= CURRENT_DATE - INTERVAL '7 days'
                                AND mi.InstlType = 'DT Meter'
                                ORDER BY CAST(mi.CreatedDate AS DATE);";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(sqlQuery, new ParameterCollection());
            }
            dataTable.TableName = "DTSyncRemarksDetails(";
            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["SubStationName"].ColumnName = "SubstationName";
                dataTable.Columns["FeederName"].ColumnName = "FeederName";
                dataTable.Columns["DtName"].ColumnName = "DTName";
                dataTable.Columns["DtCapacity"].ColumnName = "DTCapacity";
                dataTable.Columns["MtrNo"].ColumnName = "MeterNumber";
                dataTable.Columns["InstlType"].ColumnName = "InstallationType";
                dataTable.Columns["InstlDate"].ColumnName = "InstallationDate";
                dataTable.Columns["NwDvcCode"].ColumnName = "NetworkHierarchy";
                dataTable.Columns["SyncAttemptCount"].ColumnName = "SyncAttemptCount";
                dataTable.Columns["LastAttemptSyncDateTime"].ColumnName = "LastAttemptSyncDateTime";
                dataTable.Columns["ErrMsg"].ColumnName = "SyncRemork";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                //dataTable.TableName = "DTSyncRemarksDetails(";
            }

            return dataTable;
        }

        public DataTable GetFeederSyncRemarksDetails()
        {
            DataTable dataTable = null;

            string sqlQuery = @"SELECT SubStationName, FeederName, mi.Mtrno, mi.InstlType, mi.InstlDate, 
                                mi.NwDvcCode, mi.SyncAttemptCount, mi.LastAttemptSyncDateTime, mi.SyncRemarks AS ErrMsg, mi.CreatedDate
                                FROM MeterInstallation mi
                                LEFT JOIN SubStation ss ON split_part(mi.NwDvcCode,'/', 1) = ss.SubStationCode  and mi.ofclhrchy = ss.ofclhrchy  
                                LEFT JOIN FeederMaster fm ON split_part(mi.NwDvcCode,'/', 2) = fm.FeederCode AND ss.Id = fm.pss  and mi.ofclhrchy = fm.ofclhrchy
                                WHERE mi.Syncrequired IS TRUE AND mi.SyncRemarks is not null
                                --AND CAST(mi.CreatedDate AS DATE) >= CURRENT_DATE - INTERVAL '7 days'
                                AND mi.InstlType = 'Feeder Meter'
                                ORDER BY CAST(mi.CreatedDate AS DATE);";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(sqlQuery, new ParameterCollection());
            }
            dataTable.TableName = "FeederSyncRemarksDetails";
            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["SubStationName"].ColumnName = "SubstationName";
                dataTable.Columns["FeederName"].ColumnName = "FeederName";
                dataTable.Columns["MtrNo"].ColumnName = "MeterNumber";
                dataTable.Columns["InstlType"].ColumnName = "InstallationType";
                dataTable.Columns["InstlDate"].ColumnName = "InstallationDate";
                dataTable.Columns["NwDvcCode"].ColumnName = "NetworkHierarchy";
                dataTable.Columns["SyncAttemptCount"].ColumnName = "SyncAttemptCount";
                dataTable.Columns["LastAttemptSyncDateTime"].ColumnName = "LastAttemptSyncDateTime";
                dataTable.Columns["ErrMsg"].ColumnName = "SyncRemork";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                //dataTable.TableName = "FeederSyncRemarksDetails";
            }

            return dataTable;
        }
    }
}

