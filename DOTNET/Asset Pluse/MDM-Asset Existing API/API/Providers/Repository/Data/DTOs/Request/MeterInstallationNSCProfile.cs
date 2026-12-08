using DocumentFormat.OpenXml.Wordprocessing;
using Genus.IoT.Essentials.Web.Views;
using Genus.IoT.Essentials.Web.Views;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class MeterInstallationPayload
    {
        [JsonPropertyName("nscMeteringAndConnectionDetailsTEntity")]
        public NscMeteringAndConnectionDetails NscMeteringAndConnectionDetailsTEntity { get; set; }

        [JsonPropertyName("nscFeasibilityDetailsTEntity")]
        public NscFeasibilityDetails NscFeasibilityDetailsTEntity { get; set; }

        [JsonPropertyName("wfmMeteringAndConnectionRequest")]
        public WfmMeteringAndConnectionRequest WfmMeteringAndConnectionRequest { get; set; }

        [JsonPropertyName("meterReadingMasterEntities")]
        public List<MeterReadingMasterEntity> MeterReadingMasterEntities { get; set; }
    }

    public class NscMeteringAndConnectionDetails
    {
        [JsonPropertyName("appId")]
        public string AppId { get; set; }

        [JsonPropertyName("meterSrno")]
        public string MeterSrno { get; set; }

        [JsonPropertyName("meterMake")]
        public string MeterMake { get; set; }

        [JsonPropertyName("meterInstalldate")]
        public string MeterInstalldate { get; set; }

        [JsonPropertyName("meterManufacturersealNumber")]
        public string MeterManufacturersealNumber { get; set; }

        [JsonPropertyName("meterType")]
        public string MeterType { get; set; }

        [JsonPropertyName("ratingOfmeter")]
        public string RatingOfmeter { get; set; }

        [JsonPropertyName("netMeterFlag")]
        public string NetMeterFlag { get; set; }

        [JsonPropertyName("lineCTRatio")]
        public string LineCTRatio { get; set; }

        [JsonPropertyName("linePTRatio")]
        public string LinePTRatio { get; set; }

        [JsonPropertyName("meterPTRatio")]
        public string MeterPTRatio { get; set; }

        [JsonPropertyName("meterCTRatio")]
        public string MeterCTRatio { get; set; }
    }

    public class NscFeasibilityDetails
    {
        [JsonPropertyName("amispCode")]
        public string AmispCode { get; set; }

        [JsonPropertyName("longitude")]
        public string Longitude { get; set; }

        [JsonPropertyName("latitude")]
        public string Latitude { get; set; }

        [JsonPropertyName("dtrCode")]
        public string DtrCode { get; set; }

        [JsonPropertyName("feederCode")]
        public string FeederCode { get; set; }

        [JsonPropertyName("substaionCode")]
        public string SubstaionCode { get; set; }
    }

    public class WfmMeteringAndConnectionRequest
    {
        [JsonPropertyName("numberOfBoxSeal")]
        public List<Seal> NumberOfBoxSeal { get; set; }

        //[JsonPropertyName("numberOfMeterSeal")]
        //public List<Seal> NumberOfMeterSeal { get; set; }

        //[JsonPropertyName("numberOfCTPTChamberSeal")]
        //public List<Seal> NumberOfCTPTChamberSeal { get; set; }

        [JsonPropertyName("numberOfmeterChamberseal")]
        public List<Seal> NumberOfmeterChamberseal { get; set; }

        [JsonPropertyName("numberOfCTChamberSeal")]
        public List<Seal> NumberOfCTChamberSeal { get; set; }

        [JsonPropertyName("numberOfmeterTPSeal")]
        public List<Seal> NumberOfmeterTPSeal { get; set; }

        [JsonPropertyName("numberOfNICSeal")]
        public List<Seal> NumberOfNICSeal { get; set; }

        [JsonPropertyName("numberOfmeterBodyseal")]
        public List<Seal> NumberOfmeterBodyseal { get; set; }

        [JsonPropertyName("numberOfmeterManufacturerseal")]
        public List<Seal> NumberOfmeterManufacturerseal { get; set; }
    }

    public class MeterReadingMasterEntity
    {
        [JsonPropertyName("unit")]
        public string Unit { get; set; }

        [JsonPropertyName("tou")]
        public string Tou { get; set; }

        [JsonPropertyName("registerReading")]
        public string RegisterReading { get; set; }
    }

    public class Seal
    {
        [JsonPropertyName("typeOfSeal")]
        public string TypeOfSeal { get; set; }

        [JsonPropertyName("sealValue")]
        public string SealValue { get; set; }
    }
    public class NSCConfiguration
    {
        public string NSCBaseUrl { get; set; }
        public string AppServiceKey { get; set; }
        public string AMISPCode { get; set; }
    }

    public class NSCDashboardResponse 
    {
        public string Level_Name { get; set; }
        public string Level_Code { get; set; }
        public int Total_NSC_Received_at_MDM { get; set; }
        public int Total_NSC_Received_at_WFM { get; set; }
        public int Total_Installed_in_WFM { get; set; }
        public int Total_Pending_for_Installation { get; set; }
        public int Total_NSC_Acknowledgement_Received_from_UBS { get; set; }
        public int Total_NSC_Installation_Data_Pushed_to_UBS { get; set; }
        public int Total_K_No_Received_from_UBS { get; set; }
        public int Total_K_No_Synced_with_WFM { get; set; }
    }
    public class NSCDashboardDetailsResponse : Genus.IoT.Essentials.Web.Views.View
    {
        public string ConsumerNo { get; set; }
        public string ConsumerName { get; set; }
        public string phase { get; set; }
        public string paymentmode { get; set; }
        public string installtype { get; set; }
        
    }

    public class NSCSummaryRequest
    {
        [JsonProperty("gaaHierarchyType")]
        public string GaaHierarchyType { get; set; }

        [JsonProperty("hierarchyCode")]
        public string HierarchyCode { get; set; }

        [JsonProperty("dateFrom")]
        public string DateFrom { get; set; }

        [JsonProperty("dateTo")]
        public string DateTo { get; set; }

        [JsonProperty("getData")]
        public string GetData { get; set; }
    }
}
