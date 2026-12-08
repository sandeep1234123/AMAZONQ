using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.Integration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Npgsql;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Transactions;


namespace Providers.Repository
{
    public class MDMSyncRepository: BaseApplicationRepository,IMDMSyncRepository
    {
        public MDMSyncRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {
        }
        public DataTable GetMeterDetails(string meterNo)
        {
            DataTable meterDetails = new DataTable();
            if (string.IsNullOrWhiteSpace(meterNo))
                throw new ArgumentException("Meter number cannot be null or empty.", nameof(meterNo));
           
            string query = @"
                SELECT 
                    mi.MtrNo AS meter_id,
                    meter.PHASE AS phase_type,
                    h.L1 AS l1_code, h.L1_NAME,
                    h.L2 AS l2_code, h.L2_NAME,
                    h.L3 AS l3_code, h.L3_NAME,
                    h.L4 AS l4_code, h.L4_NAME,
                    SubStationName AS l1_name,
                    split_part(mi.NwDvcCode, '/', 1) AS l1_code_network,
                    FeederName AS l2_name,
                    split_part(mi.NwDvcCode, '/', 2) AS l2_code_network,
                    DtName AS l3_name,
                    split_part(mi.NwDvcCode, '/', 3) AS l3_code_network,
                    mi.instltype AS installation_type,
                    meter.commsmode AS communication_mode,
                    mi.instldate AS installation_date,
                    meter.MTRSTATUS AS installation_status,
                    mi.METERINGMODE AS metering_mode,
                    meter.PYMNTMODE AS payment_mode,
                    mi.SNCTNDLOAD AS sanctioned_load,
                    'kW' AS santioned_load_unit,
                    mi.CONSUMNO AS consumer_no,
                    mi.CONSUMERNAME AS consumer_name,
                    mi.Createddate AS asset_install_date,
                    mi.Syncdate AS provision_date,
                    mi.TRFFCTGRY AS tariff_code,
                    mi.NOP AS nop,
                    mi.MF AS mf,
                    CASE
                        WHEN mi.instltype = 'Feeder Meter' THEN fm.feedercapacity
                        WHEN mi.instltype = 'DT Meter' THEN dm.dtcapacity
                        ELSE NULL
                    END AS capacity,
                    'kW' AS capacity_unit,
                    mi.latitude,
                    mi.longitude,
                    '' AS Extension
                FROM Meterinstallation AS mi 
                INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo
                LEFT JOIN SubStation ss 
                    ON split_part(mi.NwDvcCode, '/', 1) = ss.SubStationCode 
                    AND mi.ofclhrchy = ss.ofclhrchy
                LEFT JOIN FeederMaster fm 
                    ON split_part(mi.NwDvcCode, '/', 2) = fm.FeederCode 
                    AND ss.Id = fm.pss  
                    AND mi.ofclhrchy = fm.ofclhrchy
                LEFT JOIN DtMaster dm 
                    ON split_part(mi.NwDvcCode, '/', 3) = dm.DtCode  
                    AND mi.ofclhrchy = dm.ofclhrchy 
                LEFT JOIN Hierarchy h 
                    ON h.Id = mi.OfclHrchy
                WHERE mi.MtrNo = @MtrNo;
            ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@mtrno", meterNo);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                meterDetails = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return meterDetails;
        }
        public DataTable GetReplaceMeterDetails(string meterNo)
        {
            DataTable meterDetails = new DataTable();
            if (string.IsNullOrWhiteSpace(meterNo))
                throw new ArgumentException("Meter number cannot be null or empty.", nameof(meterNo));

            string query = @"
                SELECT 
                         mi.MtrNo AS meter_id,
                         meter.PHASE AS phase_type,
                         h.L1 AS l1_code, h.L1_NAME,
                         h.L2 AS l2_code, h.L2_NAME,
                         h.L3 AS l3_code, h.L3_NAME,
                         h.L4 AS l4_code, h.L4_NAME,
                         ss.SubStationName AS l1_name,
                         split_part(mi.NwDvcCode, '/', 1) AS l1_code_network,
                         fm.FeederName AS l2_name,
                         split_part(mi.NwDvcCode, '/', 2) AS l2_code_network,
                         dm.DtName AS l3_name,
                         split_part(mi.NwDvcCode, '/', 3) AS l3_code_network,
                         mi.instltype AS installation_type,
                         meter.commsmode AS communication_mode,
                         mi.instldate AS installation_date,
                         meter.MTRSTATUS AS installation_status,
                         mi.METERINGMODE AS metering_mode,
                         meter.PYMNTMODE AS payment_mode,
                         mi.SNCTNDLOAD AS sanctioned_load,
                         'kW' AS sanctioned_load_unit,  
                         mi.CONSUMNO AS consumer_no,
                         mi.CONSUMERNAME AS consumer_name,
                         mi.Createddate AS asset_install_date,
                         mi.Syncdate AS provision_date,
                         mi.TRFFCTGRY AS tariff_code,
                         mi.NOP AS nop,
                         mi.MF AS mf,
                         CASE
                             WHEN mi.instltype = 'Feeder Meter' THEN fm.feedercapacity
                             WHEN mi.instltype = 'DT Meter' THEN dm.dtcapacity
                             ELSE NULL
                         END AS capacity,
                         'kW' AS capacity_unit,
                         mi.latitude,
                         mi.longitude,
                         '' AS Extension,	  
                         oldmeter.mtrno AS oldmtrno, 
                         oldmeter.replcdate AS replcdate,  
                         oldmeter.remark AS remark,  
                         oldmeter.instltype AS old_instltype
                     FROM Meterinstallation AS mi 
                     INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo
                     INNER JOIN oldmeterdetails AS oldmeter ON oldmeter.newmtrno = mi.MtrNo 
                     LEFT JOIN SubStation ss 
                         ON split_part(mi.NwDvcCode, '/', 1) = ss.SubStationCode 
                         AND mi.ofclhrchy = ss.ofclhrchy
                     LEFT JOIN FeederMaster fm 
                         ON split_part(mi.NwDvcCode, '/', 2) = fm.FeederCode 
                         AND ss.Id = fm.pss  
                         AND mi.ofclhrchy = fm.ofclhrchy
                     LEFT JOIN DtMaster dm 
                         ON split_part(mi.NwDvcCode, '/', 3) = dm.DtCode  
                         AND mi.ofclhrchy = dm.ofclhrchy 
                     LEFT JOIN Hierarchy h 
                         ON h.Id = mi.OfclHrchy
                     WHERE mi.MtrNo = @mtrno;
            ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@mtrno", meterNo);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                meterDetails = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return meterDetails;
        }
        public async Task MDMS_Update_API_RepositoryAsync(string requestPayload, string result)
        {
            try
            {
                string sqlQuery = @"
                 INSERT INTO logging (level, message,exception) VALUES ('MDMS Meter Update API Called', @requestPayload, @result)";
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
                Console.WriteLine($"[MDMS_Update_API_RepositoryAsync] Error saving communication log: {ex.Message}");
            }
        }
        public async Task MDMS_ADD_API_RepositoryAsync(string requestPayload, string result)
        {
            try
            {
                string sqlQuery = @"
                 INSERT INTO logging (level, message,exception) VALUES ('MDMS  Meter Add API Called', @requestPayload, @result)";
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
                Console.WriteLine($"[MDMS_ADD_API_RepositoryAsync] Error saving communication log: {ex.Message}");
            }
        }


        public async Task MDMS_Replace_API_RepositoryAsync(string requestPayload, string result)
        {
            try
            {
                string sqlQuery = @"
                 INSERT INTO logging (level, message,exception) VALUES ('MDMS  Meter Replace API Called', @requestPayload, @result)";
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
                Console.WriteLine($"[MDMS_Replace_API_RepositoryAsync] Error saving communication log: {ex.Message}");
            }
        }
        public async Task MDMS_IntegrationStatusAsync(string MeterID)
        {
            try
            {
                string sqlQuery = @"UPDATE meterinstallation SET isSyncMDM = FALSE,syncMDMDate = NOW() WHERE mtrno=@mtrno;";
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@mtrno", MeterID);
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, false);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MDMS_ADD_API_RepositoryAsync] Error saving communication log: {ex.Message}");
            }
        }
        public async Task MDMS_Remove_API_RepositoryAsync(string requestPayload, string result)
        {
            try
            {
                string sqlQuery = @"
                 INSERT INTO logging (level, message,exception) VALUES ('MDMS Meter Remove API Called', @requestPayload, @result)";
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
                Console.WriteLine($"[MDMS_Update_API_RepositoryAsync] Error saving communication log: {ex.Message}");
            }
        }
        public DataTable GetRemoveMeterDetails(string meterNo)
        {
            DataTable result = null;
            string query = @"SELECT mi.MtrNo AS meter_id, mi.CONSUMNO AS consumer_no ,'' as Extension FROM Meterinstallation AS mi WHERE mi.MtrNo = @MtrNo; ";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNo);
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                result = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return result;
        }
    }
}
