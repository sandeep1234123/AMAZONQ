using Dapper;
using DocumentFormat.OpenXml.InkML;
using DocumentFormat.OpenXml.Office2010.Excel;
using DocumentFormat.OpenXml.Spreadsheet;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Npgsql;
using Providers;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class DeviceRepository : BaseApplicationRepository, IDeviceRepository
    {
        public DeviceRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }



        public async Task<object> InstallDeviceAsync(DeviceInstallationRequest request)
        {
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                    WriteIndented = true,

                };
                options.Converters.Add(new InstallationTypeConverter());
                var jsonRequest = JsonSerializer.Serialize(request, options);
                var param = new ParameterCollection();
                param.Add("@p_request", jsonRequest);
                return await dataLibrary.ExecuteScalarWithoutTransactionAsync("select fn_install_device(@p_request::jsonb)", param);

            }
        }

        public DataTable TotalGateway()
        {
            string query = @"SELECT  COUNT(*) AS device_count,COALESCE(dtm.device_type, 'Total') AS device_type,
	        CASE WHEN dtm.device_type = 'gateway' THEN 'primary'
	        ELSE 
	        CASE WHEN dtm.device_type = 'smart_nic' THEN 'success'
	        ELSE 'warning'
	        END END AS color FROM device_master dm
	        LEFT JOIN device_type_master dtm 
            ON dm.device_type_id = dtm.id
            GROUP BY GROUPING SETS 
            (
                (dtm.device_type),
                ()
            );";

            DataTable gatewayCount = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                gatewayCount = dataLibrary.SQLGetDataTable(query, null);
            }
            return gatewayCount;
        }

        public DataTable TotalNSC()
        {
            string query = @"SELECT * FROM public.fn_get_newserviceconnection_count();";
            DataTable nscCount = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                nscCount = dataLibrary.SQLGetDataTable(query, null);
            }
            return nscCount;
        }
        public DataTable TotalNSCJhatpat()
        {
            string query = @"SELECT * FROM public.fn_get_nsc_jhatpat_count();";
            DataTable jhatpatCount = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                jhatpatCount = dataLibrary.SQLGetDataTable(query, null);
            }
            return jhatpatCount;
        }
        public DataTable TotalNSCTOWFM()
        {
            string query = @"SELECT * FROM public.fn_get_nsctowfm_count();";
            DataTable nscToWFMCount = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                nscToWFMCount = dataLibrary.SQLGetDataTable(query, null);
            }
            return nscToWFMCount;
        }
        
        public DataTable TotalInitialMaster()
        {
            string query = @"SELECT * FROM public.fn_get_instialmaster_count();";
            DataTable mcoCount = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                mcoCount = dataLibrary.SQLGetDataTable(query, null);
            }
            return mcoCount;
        }
        public DataTable TotalInitialMasterSMTOSM()
        {
            string query = @"SELECT * FROM public.fn_get_instialmaster_sm_count();";
            DataTable mcosmtosmCount = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                mcosmtosmCount = dataLibrary.SQLGetDataTable(query, null);
            }
            return mcosmtosmCount;
        }

        public DataTable TotalMI()
        {
            string query = @"SELECT * FROM public.fn_get_meterinstallation_count();";
            DataTable nscCount = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                nscCount = dataLibrary.SQLGetDataTable(query, null);
            }
            return nscCount;
        }
        public DataTable TotalInitialMasterSync()
        {
            string query = @"SELECT * FROM public.fn_get_initialmastersync_count();";
            DataTable initialMasterSyncCount = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                initialMasterSyncCount = dataLibrary.SQLGetDataTable(query, null);
            }
            return initialMasterSyncCount;
        }

        public DataTable GetGatewayList(string deviceType, string fromDate)
        {
            string query = @"SELECT * FROM get_device_details(@p_device_type::text,@p_from_date)";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@p_device_type", deviceType ?? "");
            if (string.IsNullOrEmpty(fromDate) || fromDate == "undefined")
                parameters.Add("@p_from_date", DBNull.Value);
            else
                parameters.Add("@p_from_date", Convert.ToDateTime(fromDate));
            DataTable gatewayList = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                gatewayList = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return gatewayList;
        }

        public DataTable GetNSCList(string deviceType)
        {
            string query = string.Empty;
            if (deviceType.Contains("Total_NSCJhapat"))
            {
                query = @"SELECT * FROM get_nsc_jhatpat_details(@p_device_type::text)";
            }
            else
            {
                query = @"SELECT * FROM get_nsc_details(@p_device_type::text)";
            }                
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@p_device_type", deviceType ?? "");
            DataTable nscList = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                nscList = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return nscList;
        }
        public DataTable GetMIList(string deviceType)
        {
            string query = @"SELECT * FROM get_mi_details(@p_device_type::text)";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@p_device_type", deviceType ?? "");
            DataTable miList = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                miList = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return miList;
        }
        public DataTable GetInitialMasterSyncList(string deviceType)
        {
            string query = @"SELECT * FROM get_initial_master_sync_details(@p_device_type::text)";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@p_device_type", deviceType ?? "");
            DataTable initialmasterSyncList = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                initialmasterSyncList = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return initialmasterSyncList;
        }
        public DataTable GetMCOList(string deviceType)
        {
            string query = string.Empty;
            if (deviceType.Contains("SMTOSM"))
            {
                query = @"SELECT * FROM get_mco_smtosm_details(@p_device_type::text)";
            }
            else
            {
                query = @"SELECT * FROM get_mco_details(@p_device_type::text)";
            }
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@p_device_type", deviceType ?? "");
            DataTable mcoList = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                mcoList = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return mcoList;
        }
        public DataTable DownloadGatewayList()
        {
            string query = @"SELECT * FROM get_device_details_download()";
            DataTable gatewayList = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                gatewayList = dataLibrary.SQLGetDataTable(query, null);
            }
            return gatewayList;
        }


    }
}
