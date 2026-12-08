using BusinessIntelligence.Interface;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
namespace BusinessIntelligence.MyProvider
{
    public class MDMSyncServices : IMDMSyncServices
    {
        private readonly IMDMSyncRepository _repository;
        private readonly IConfiguration _configuration;

        public MDMSyncServices(IMDMSyncRepository repository, IConfiguration configuration)
        {
            _repository = repository;
            _configuration = configuration;
        }

        #region Get Meter Data for Process  and hit mdm api
        public async Task<bool> ProcessMeterAddDataAsync(string meterId)
        {
            var meterdata = _repository.GetMeterDetails(meterId);
            if (meterdata != null && meterdata.Rows.Count > 0)
            {
                DataRow row = meterdata.Rows[0];
                MeterPayload payload = PayloadAddApi(row);
                await SyncMDMAddApi(payload);
                return true;
            }
            return false;
        }        
        public async Task<bool> ProcessMeterUpdateDataAsync(string meterId)
        {
            var meterdata = _repository.GetMeterDetails(meterId);

            if (meterdata != null && meterdata.Rows.Count > 0)
            {
                DataRow row = meterdata.Rows[0];
                MeterUpdatePayload payload = PayloadUpdateApi(row);
                await SyncMDMUpdateApi(payload);
                return true;
            }
            return false;
        }
        public async Task<bool> ProcessMeterRepalceDataAsync(string meterId)
        {
            var meterdata = _repository.GetReplaceMeterDetails(meterId);

            if (meterdata != null && meterdata.Rows.Count > 0)
            {
                DataRow row = meterdata.Rows[0];
                try
                {
                    MeterReplacement payload = PayloadReplaceApi(row);
                     await SyncMDMReplaceApi(payload);
                }
                catch(Exception r)
                {

                }
                return true;
            }
            return false;
        }
        public async Task<bool> ProcessMeterRemoveDataAsync(string meterId)
        {
            var meterdata = _repository.GetRemoveMeterDetails(meterId);

            if (meterdata != null && meterdata.Rows.Count > 0)
            {
                DataRow row = meterdata.Rows[0];
                MeterRemoveData payload = PayloadRemoveApi(row);
                await SyncMDMMeterRemoveApi(payload);
                return true;
            }
            return false;
        }
        #endregion Get Meter Data End

        #region payload
        private MeterPayload PayloadAddApi(DataRow row)
        {
            return new MeterPayload
            {
                MeterId = row["meter_id"].ToString(),
                PhaseType = row["phase_type"].ToString(),
                OfficialHierarchy = new OfficialHierarchy
                {
                    L1Code = row["l1_code"].ToString(),
                    L2Code = row["l2_code"].ToString(),
                    L3Code = row["l3_code"].ToString(),
                    L4Code = row["l4_code"].ToString(),
                    L1Name = row["L1_NAME"].ToString(),
                    L2Name = row["L2_NAME"].ToString(),
                    L3Name = row["L3_NAME"].ToString(),
                    L4Name = row["L4_NAME"].ToString(),
                },
                NetworkHierarchy = new NetworkHierarchy
                {
                    L1Code = row["l1_code_network"].ToString(),
                    L2Code = row["l2_code_network"].ToString(),
                    L3Code = row["l3_code_network"].ToString(),
                    L1Name = row["l1_name"].ToString(),
                    L2Name = row["l2_name"].ToString(),
                    L3Name = row["l3_name"].ToString(),
                },
                InstallationType = row["installation_type"].ToString(),
                CommunicationMode = row["communication_mode"].ToString(),
                InstallationDate = Convert.ToDateTime(row["installation_date"]).ToString("yyyy-MM-dd HH:mm:ss"),
                InstallationStatus = row["installation_status"].ToString(),
                MeteringMode = row["metering_mode"].ToString(),
                PaymentMode = row["payment_mode"].ToString(),
                SanctionedLoad = row["sanctioned_load"] == DBNull.Value ? 0 : Convert.ToDouble(row["sanctioned_load"]),
                SanctionedLoadUnit = row["santioned_load_unit"].ToString(),
                ConsumerNo = row["consumer_no"].ToString(),
                ConsumerName = row["consumer_name"].ToString(),
                AssetInstallDate = row["asset_install_date"] == DBNull.Value ? null : Convert.ToDateTime(row["asset_install_date"]).ToString("yyyy-MM-dd HH:mm:ss"),
                ProvisionDate = row["provision_date"] == DBNull.Value ? null : Convert.ToDateTime(row["provision_date"]).ToString("yyyy-MM-dd HH:mm:ss"),
                TariffCode = row["tariff_code"].ToString(),
                Nop = row["nop"].ToString(),
                Mf = row["mf"].ToString(),
                Capacity = row["capacity"] == DBNull.Value ? 0 : Convert.ToDouble(row["capacity"]),
                CapacityUnit = row["capacity_unit"].ToString(),
                Latitude = row["latitude"].ToString(),
                Longitude = row["longitude"].ToString(),
                Extension = row["Extension"] == DBNull.Value || string.IsNullOrWhiteSpace(row["Extension"].ToString()) ? new Dictionary<string, object>() : JsonSerializer.Deserialize<Dictionary<string, object>>(row["Extension"].ToString())
            };
        }
        private MeterUpdatePayload PayloadUpdateApi(DataRow row)
        {
            return new MeterUpdatePayload
            {
                MeterId = row["meter_id"].ToString(),
                PhaseType = row["phase_type"].ToString(),
                OfficialHierarchy = new OfficialHierarchy
                {
                    L1Code = row["l1_code"].ToString(),
                    L2Code = row["l2_code"].ToString(),
                    L3Code = row["l3_code"].ToString(),
                    L4Code = row["l4_code"].ToString(),
                    L1Name = row["L1_NAME"].ToString(),
                    L2Name = row["L2_NAME"].ToString(),
                    L3Name = row["L3_NAME"].ToString(),
                    L4Name = row["L4_NAME"].ToString(),
                },
                NetworkHierarchy = new NetworkHierarchy
                {
                    L1Code = row["l1_code_network"].ToString(),
                    L2Code = row["l2_code_network"].ToString(),
                    L3Code = row["l3_code_network"].ToString(),
                    L1Name = row["l1_name"].ToString(),
                    L2Name = row["l2_name"].ToString(),
                    L3Name = row["l3_name"].ToString(),
                },
                InstallationType = row["installation_type"].ToString(),
                CommunicationMode = row["communication_mode"].ToString(),
                InstallationDate = Convert.ToDateTime(row["installation_date"]).ToString("yyyy-MM-dd HH:mm:ss"),
                InstallationStatus = row["installation_status"].ToString(),
                MeteringMode = row["metering_mode"].ToString(),
                PaymentMode = row["payment_mode"].ToString(),
                ConsumerNo = row["consumer_no"].ToString(),
                ConsumerName = row["consumer_name"].ToString(),
                AssetInstallDate = row["asset_install_date"] == DBNull.Value ? null : Convert.ToDateTime(row["asset_install_date"]).ToString("yyyy-MM-dd HH:mm:ss"),
                ProvisionDate = row["provision_date"] == DBNull.Value ? null : Convert.ToDateTime(row["provision_date"]).ToString("yyyy-MM-dd HH:mm:ss"),
                TariffCode = row["tariff_code"].ToString(),
                Nop = row["nop"].ToString(),
                Mf = row["mf"].ToString(),
                Capacity = row["capacity"] == DBNull.Value ? 0 : Convert.ToDouble(row["capacity"]),
                CapacityUnit = row["capacity_unit"].ToString(),
                Extension = row["Extension"] == DBNull.Value || string.IsNullOrWhiteSpace(row["Extension"].ToString()) ? new Dictionary<string, object>() : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(row["Extension"].ToString())
            };
        }
        private MeterReplacement PayloadReplaceApi(DataRow row)
        {
            return new MeterReplacement
            {
                meter_id = row["meter_id"].ToString(),
                phase_type = row["phase_type"].ToString(),
                official_hierarchy = new OfficialHierarchy
                {
                    L1Code = row["l1_code"].ToString(),
                    L2Code = row["l2_code"].ToString(),
                    L3Code = row["l3_code"].ToString(),
                    L4Code = row["l4_code"].ToString(),
                    L1Name = row["L1_NAME"].ToString(),
                    L2Name = row["L2_NAME"].ToString(),
                    L3Name = row["L3_NAME"].ToString(),
                    L4Name = row["L4_NAME"].ToString(),
                },
                network_hierarchy = new NetworkHierarchy
                {
                    L1Code = row["l1_code_network"].ToString(),
                    L2Code = row["l2_code_network"].ToString(),
                    L3Code = row["l3_code_network"].ToString(),
                    L1Name = row["l1_name"].ToString(),
                    L2Name = row["l2_name"].ToString(),
                    L3Name = row["l3_name"].ToString(),
                },
                installation_type = row["installation_type"].ToString(),
                communication_mode = row["communication_mode"].ToString(),
                installation_date = Convert.ToDateTime(row["installation_date"]).ToString("yyyy-MM-dd HH:mm:ss"),
                installation_status = row["installation_status"].ToString(),
                metering_mode = row["metering_mode"].ToString(),
                payment_mode = row["payment_mode"].ToString(),
                sanctioned_load = row["sanctioned_load"] == DBNull.Value ? 0 : Convert.ToDouble(row["sanctioned_load"]),
                sanctioned_load_unit = row["sanctioned_load_unit"].ToString(),
                consumer_no = row["consumer_no"].ToString(),
                consumer_name = row["consumer_name"].ToString(),
                asset_install_date = row["asset_install_date"] == DBNull.Value ? null : Convert.ToDateTime(row["asset_install_date"]).ToString("yyyy-MM-dd HH:mm:ss"),
                provision_date = row["provision_date"] == DBNull.Value ? null : Convert.ToDateTime(row["provision_date"]).ToString("yyyy-MM-dd HH:mm:ss"),
                tariff_code = row["tariff_code"].ToString(),
                nop = row["nop"].ToString(),
                mf = row["mf"].ToString(),
                capacity = row["capacity"] == DBNull.Value ? 0 : Convert.ToDouble(row["capacity"]),
                capacity_unit = row["capacity_unit"].ToString(),
                replacement_type = row["old_instltype"].ToString(),
                old_meter_id = row["oldmtrno"].ToString(),
                removal_date = row["replcdate"] == DBNull.Value ? null : Convert.ToDateTime(row["replcdate"]).ToString("yyyy-MM-dd HH:mm:ss"),
                reason = row["remark"].ToString(),
                extension = string.IsNullOrWhiteSpace(row["Extension"].ToString()) ? new Dictionary<string, object>() : JsonSerializer.Deserialize<Dictionary<string, object>>(row["Extension"].ToString())

            };
        }
        private MeterRemoveData PayloadRemoveApi(DataRow row)
        {
            return new MeterRemoveData
            {
                meter_id = row["meter_id"].ToString(),
                removal_date = DateTime.UtcNow,
                consumer_no = row["consumer_no"].ToString(),
                reason = "Meter Remove From UI",
                extension = row["Extension"] == DBNull.Value || string.IsNullOrWhiteSpace(row["Extension"].ToString()) ? new Dictionary<string, object>() : JsonSerializer.Deserialize<Dictionary<string, object>>(row["Extension"].ToString())
            };
        }
        #endregion End payload

        #region Api 
        private async Task SyncMDMAddApi(MeterPayload payload)
        {
            using var httpClient = new HttpClient();
            string apiUrl = _configuration["MDMS:ReceiveAddURL"];
            string UserName = _configuration["MDMS:Username"];
            string Password = _configuration["MDMS:Password"];
            var byteArray = Encoding.UTF8.GetBytes($"{UserName}:{Password}");
            var authToken = Convert.ToBase64String(byteArray);
            httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", authToken);

            var json = System.Text.Json.JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            HttpResponseMessage response = await httpClient.PostAsync(apiUrl, content);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<APIMetersResponse>();

                if (result.StatusCode != 200)
                {
                    Console.WriteLine($"API validation failed: {result.Message}");
                    await _repository.MDMS_ADD_API_RepositoryAsync(json, result.Message);

                }
                else
                {
                    await _repository.MDMS_ADD_API_RepositoryAsync(json, "Payload forwarded successfully.");
                    await _repository.MDMS_IntegrationStatusAsync(payload.MeterId);
                    Console.WriteLine($"HTTP error: {response.StatusCode}");
                }

            }
            else if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Failed to send MeterPayload. Status: {response.StatusCode}, Error: {error}");
            }
        }
        private async Task SyncMDMUpdateApi(MeterUpdatePayload payload)
        {
            using var httpClient = new HttpClient();
            string apiUrl = _configuration["MDMS:MdmsUpdateURL"];
            string UserName = _configuration["MDMS:Username"];
            string Password = _configuration["MDMS:Password"];

            var byteArray = Encoding.UTF8.GetBytes($"{UserName}:{Password}");
            var authToken = Convert.ToBase64String(byteArray);

            httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", authToken);
            var json = System.Text.Json.JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            HttpResponseMessage response = await httpClient.PostAsync(apiUrl, content);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<APIMetersResponse>();

                if (result.StatusCode != 200)
                {
                    Console.WriteLine($"API validation failed: {result.Message}");
                    await _repository.MDMS_Update_API_RepositoryAsync(json, result.Message);

                }
                else
                {
                    await _repository.MDMS_Update_API_RepositoryAsync(json, "Payload forwarded successfully.");
                    await _repository.MDMS_IntegrationStatusAsync(payload.MeterId);
                    Console.WriteLine($"HTTP error: {response.StatusCode}");
                }

            }
            else if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Failed to send MeterPayload. Status: {response.StatusCode}, Error: {error}");
            }

        }
        private async Task SyncMDMReplaceApi(MeterReplacement payload)
        {
            using var httpClient = new HttpClient();
            string apiUrl = _configuration["MDMS:MdmMeterReplaceURL"];
            string UserName = _configuration["MDMS:Username"];
            string Password = _configuration["MDMS:Password"];

            var byteArray = Encoding.UTF8.GetBytes($"{UserName}:{Password}");
            var authToken = Convert.ToBase64String(byteArray);


            httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", authToken);

            var json = System.Text.Json.JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            HttpResponseMessage response = await httpClient.PostAsync(apiUrl, content);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<APIMetersResponse>();

                if (result.StatusCode != 200)
                {
                    Console.WriteLine($"API validation failed: {result.Message}");
                    await _repository.MDMS_Replace_API_RepositoryAsync(json, result.Message);
                }
                else
                {
                    await _repository.MDMS_Replace_API_RepositoryAsync(json, "Payload forwarded successfully.");
                    await _repository.MDMS_IntegrationStatusAsync(payload.meter_id);
                    Console.WriteLine($"HTTP error: {response.StatusCode}");
                }
            }
            else if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Failed to send MeterPayload. Status: {response.StatusCode}, Error: {error}");
            }
        }
        private async Task SyncMDMMeterRemoveApi(MeterRemoveData payload)
        {
            using var httpClient = new HttpClient();
            string apiUrl = _configuration["MDMS:MeterRemoveURL"];
            string UserName = _configuration["MDMS:Username"];
            string Password = _configuration["MDMS:Password"];
            var byteArray = Encoding.UTF8.GetBytes($"{UserName}:{Password}");
            var authToken = Convert.ToBase64String(byteArray);
            httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", authToken);
            var json = System.Text.Json.JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            HttpResponseMessage response = await httpClient.PostAsync(apiUrl, content);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<APIMetersResponse>();
                if (result.StatusCode != 200)
                {
                    Console.WriteLine($"API validation failed: {result.Message}");
                    await _repository.MDMS_Remove_API_RepositoryAsync(json, result.Message);

                }
                else
                {
                    await _repository.MDMS_Remove_API_RepositoryAsync(json, "Payload forwarded successfully.");
                    //await repositoryMDM.MDMS_IntegrationStatusAsync(payload.MeterId);
                    Console.WriteLine($"HTTP error: {response.StatusCode}");
                }
            }
            else if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Failed to send MeterPayload. Status: {response.StatusCode}, Error: {error}");
            }
        }
        #endregion Api  End
    }
}
