using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;


namespace Providers.Repository.Data.DTOs.Request
{
    public class MeterPayload
    {
        [JsonPropertyName("meter_id")]
        public string MeterId { get; set; }

        [JsonPropertyName("phase_type")]
        public string PhaseType { get; set; }

        [JsonPropertyName("official_hierarchy")]
        public OfficialHierarchy OfficialHierarchy { get; set; }

        [JsonPropertyName("network_hierarchy")]
        public NetworkHierarchy NetworkHierarchy { get; set; }

        [JsonPropertyName("installation_type")]
        public string InstallationType { get; set; }

        [JsonPropertyName("communication_mode")]
        public string CommunicationMode { get; set; }

        // kept as string to preserve the "yyyy-MM-dd HH:mm:ss" format from your JSON
        [JsonPropertyName("installation_date")]
        public string InstallationDate { get; set; }

        [JsonPropertyName("installation_status")]
        public string InstallationStatus { get; set; }

        [JsonPropertyName("metering_mode")]
        public string MeteringMode { get; set; }

        [JsonPropertyName("payment_mode")]
        public string PaymentMode { get; set; }

        [JsonPropertyName("sanctioned_load")]
        public double SanctionedLoad { get; set; }

        // JSON contains the key "santioned_load_unit" (typo) — mapped intentionally
        [JsonPropertyName("santioned_load_unit")]
        public string SanctionedLoadUnit { get; set; }

        [JsonPropertyName("consumer_no")]
        public string ConsumerNo { get; set; }

        [JsonPropertyName("consumer_name")]
        public string ConsumerName { get; set; }

        [JsonPropertyName("mobile_no")]
        public string MobileNo { get; set; }

        [JsonPropertyName("asset_install_date")]
        public string AssetInstallDate { get; set; }

        [JsonPropertyName("provision_date")]
        public string ProvisionDate { get; set; }

        [JsonPropertyName("tariff_code")]
        public string TariffCode { get; set; }

        // In your JSON these are strings ("2", "1") — keeping them as string to match
        [JsonPropertyName("nop")]
        public string Nop { get; set; }

        [JsonPropertyName("mf")]
        public string Mf { get; set; }

        [JsonPropertyName("capacity")]
        public double Capacity { get; set; }

        [JsonPropertyName("capacity_unit")]
        public string CapacityUnit { get; set; }

        [JsonPropertyName("latitude")]
        public string Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public string Longitude { get; set; }

        [JsonPropertyName("extension")]
        public Dictionary<string, object> Extension { get; set; } = new();
    }
    public class MeterUpdatePayload
    {
        [JsonPropertyName("meter_id")]
        public string MeterId { get; set; }

        [JsonPropertyName("phase_type")]
        public string PhaseType { get; set; }

        [JsonPropertyName("installation_type")]
        public string InstallationType { get; set; }

        [JsonPropertyName("communication_mode")]
        public string CommunicationMode { get; set; }

        [JsonPropertyName("installation_date")]
        public string InstallationDate { get; set; }

        [JsonPropertyName("installation_status")]
        public string InstallationStatus { get; set; }

        [JsonPropertyName("santioned_load")]
        public double SantionedLoad { get; set; }

        [JsonPropertyName("santioned_load_unit")]
        public string SantionedLoadUnit { get; set; }

        [JsonPropertyName("official_hierarchy")]
        public OfficialHierarchy OfficialHierarchy { get; set; }

        [JsonPropertyName("network_hierarchy")]
        public NetworkHierarchy NetworkHierarchy { get; set; }

        [JsonPropertyName("metering_mode")]
        public string MeteringMode { get; set; }

        [JsonPropertyName("payment_mode")]
        public string PaymentMode { get; set; }

        [JsonPropertyName("consumer_no")]
        public string ConsumerNo { get; set; }

        [JsonPropertyName("consumer_name")]
        public string ConsumerName { get; set; }

        [JsonPropertyName("asset_install_date")]
        public string AssetInstallDate { get; set; }

        [JsonPropertyName("provision_date")]
        public string ProvisionDate { get; set; }

        [JsonPropertyName("tariff_code")]
        public string TariffCode { get; set; }

        [JsonPropertyName("nop")]
        public string Nop { get; set; }

        [JsonPropertyName("mf")]
        public string Mf { get; set; }

        [JsonPropertyName("capacity")]
        public double Capacity { get; set; }

        [JsonPropertyName("capacity_unit")]
        public string CapacityUnit { get; set; }

        [JsonPropertyName("extension")]
        public Dictionary<string, object> Extension { get; set; }  // flexible object
    }
    public class OfficialHierarchy
    {
        [JsonPropertyName("l1_code")]
        public string L1Code { get; set; }

        [JsonPropertyName("l2_code")]
        public string L2Code { get; set; }

        [JsonPropertyName("l3_code")]
        public string L3Code { get; set; }

        [JsonPropertyName("l4_code")]
        public string L4Code { get; set; }

        [JsonPropertyName("l1_name")]
        public string L1Name { get; set; }

        [JsonPropertyName("l2_name")]
        public string L2Name { get; set; }

        [JsonPropertyName("l3_name")]
        public string L3Name { get; set; }

        [JsonPropertyName("l4_name")]
        public string L4Name { get; set; }
    } 
    public class MeterRemoveData
    {
        [JsonPropertyName("meter_id")]
        public string meter_id { get; set; }

        [JsonPropertyName("removal_date")]
        public DateTime removal_date { get; set; }

        [JsonPropertyName("reason")]
        public string reason { get; set; }

        [JsonPropertyName("consumer_no")]
        public string consumer_no { get; set; }

        [JsonPropertyName("extension")]
        public Dictionary<string, object> extension { get; set; }
    }
    public class NetworkHierarchy
    {
        [JsonPropertyName("l1_code")]
        public string L1Code { get; set; }

        [JsonPropertyName("l2_code")]
        public string L2Code { get; set; }

        [JsonPropertyName("l3_code")]
        public string L3Code { get; set; }

        [JsonPropertyName("l1_name")]
        public string L1Name { get; set; }

        [JsonPropertyName("l2_name")]
        public string L2Name { get; set; }

        [JsonPropertyName("l3_name")]
        public string L3Name { get; set; }
    }
    public class MeterReplacement
    {
        [JsonPropertyName("meter_id")]
        public string meter_id { get; set; }

        [JsonPropertyName("old_meter_id")]
        public string old_meter_id { get; set; }

        [JsonPropertyName("replacement_type")]
        public string replacement_type { get; set; }

        [JsonPropertyName("reason")]
        public string reason { get; set; }

        [JsonPropertyName("removal_date")]
        public string removal_date { get; set; }

        [JsonPropertyName("phase_type")]
        public string phase_type { get; set; }

        [JsonPropertyName("official_hierarchy")]
        public OfficialHierarchy official_hierarchy { get; set; }

        [JsonPropertyName("network_hierarchy")]
        public NetworkHierarchy network_hierarchy { get; set; }

        [JsonPropertyName("installation_type")]
        public string installation_type { get; set; }

        [JsonPropertyName("communication_mode")]
        public string communication_mode { get; set; }

        [JsonPropertyName("installation_date")]
        public string installation_date { get; set; }

        [JsonPropertyName("installation_status")]
        public string installation_status { get; set; }

        [JsonPropertyName("metering_mode")]
        public string metering_mode { get; set; }

        [JsonPropertyName("payment_mode")]
        public string payment_mode { get; set; }

        [JsonPropertyName("sanctioned_load")]
        public double sanctioned_load { get; set; }

        [JsonPropertyName("sanctioned_load_unit")]
        public string sanctioned_load_unit { get; set; }

        [JsonPropertyName("consumer_no")]
        public string consumer_no { get; set; }

        [JsonPropertyName("consumer_name")]
        public string consumer_name { get; set; }

        [JsonPropertyName("asset_install_date")]
        public string asset_install_date { get; set; }

        [JsonPropertyName("provision_date")]
        public string provision_date { get; set; }

        [JsonPropertyName("tariff_code")]
        public string tariff_code { get; set; }

        [JsonPropertyName("nop")]
        public string nop { get; set; }

        [JsonPropertyName("mf")]
        public string mf { get; set; }

        [JsonPropertyName("capacity")]
        public double capacity { get; set; }

        [JsonPropertyName("capacity_unit")]
        public string capacity_unit { get; set; }

        [JsonPropertyName("extension")]
        public object extension { get; set; }
    }
    public class MeterID
    {
        [JsonPropertyName("meter_id")]
        public string MeterId { get; set; }

    }

    public class APIMetersResponse
    {
        public int StatusCode { get; set; }   // e.g., 200, 400, 404
        public string Message { get; set; }   // Success or error message
                                              
    }

    public class MeterRequest
    {
        public string MeterId { get; set; }
    }
}
