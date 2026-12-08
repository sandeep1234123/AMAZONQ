using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model
{
    public class IncrementalCommonParameters
    {

        [JsonProperty("requestid")]
        public string RequestId { get; set; }

        [JsonProperty("accountid")]
        public string AccountId { get; set; }

        [JsonProperty("consumername")]
        public string ConsumerName { get; set; }

        [JsonProperty("address1")]
        public string Address1 { get; set; }

        [JsonProperty("address2")]
        public string Address2 { get; set; }

        [JsonProperty("address3")]
        public string Address3 { get; set; }

        [JsonProperty("pincode")]
        public string Pincode { get; set; }

        [JsonProperty("mobilenumber")]
        public string MobileNumber { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("meternumber")]
        public string MeterNumber { get; set; }

        [JsonProperty("metermake")]
        public string MeterMake { get; set; }

        [JsonProperty("metertype")]
        public string MeterType { get; set; }

        [JsonProperty("meterinstalldate")]
        public string MeterInstallDate { get; set; }

        [JsonProperty("connectiondate")]
        public string ConnectionDate { get; set; }

        [JsonProperty("load")]
        public string Load { get; set; }

        [JsonProperty("loadunit")]
        public string LoadUnit { get; set; }

        [JsonProperty("phase")]
        public string Phase { get; set; }

        [JsonProperty("supplyvoltage")]
        public string SupplyVoltage { get; set; }

        [JsonProperty("multiplyingfactor")]
        public string MultiplyingFactor { get; set; }

        [JsonProperty("tariff")]
        public string Tariff { get; set; }

        [JsonProperty("divisioncode")]
        public string DivisionCode { get; set; }

        [JsonProperty("subdivisioncode")]
        public string SubdivisionCode { get; set; }

        [JsonProperty("feedercode")]
        public string FeederCode { get; set; }

        [JsonProperty("dtrcode")]
        public string DtrCode { get; set; }

        [JsonProperty("substationcode")]
        public string SubstationCode { get; set; }

        [JsonProperty("latitude")]
        public string Latitude { get; set; }

        [JsonProperty("longitude")]
        public string Longitude { get; set; }

        [JsonProperty("consumertype")]
        public string ConsumerType { get; set; }

        [JsonProperty("connectiontype")]
        public string ConnectionType { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("source")]
        public string Source { get; set; }

    }

    public class UPPCLRequestParameters
    {
        [JsonProperty("requestid")]
        public string RequestId { get; set; }

        [JsonProperty("accountid")]
        public string AccountId { get; set; }

        [JsonProperty("consumername")]
        public string Name { get; set; }

        [JsonProperty("address1")]
        public string Address1 { get; set; }

        [JsonProperty("address2")]
        public string Address2 { get; set; }

        [JsonProperty("address3")]
        public string Address3 { get; set; }

        [JsonProperty("pincode")]
        public string Pincode { get; set; }

        [JsonProperty("mobilenumber")]
        public string MobileNumber { get; set; }

        [JsonProperty("email")]
        public string EmailAddress { get; set; }

        [JsonProperty("meternumber")]
        public string MeterSerialNumber { get; set; }

        [JsonProperty("metermake")]
        public string MeterMakeName { get; set; }

        [JsonProperty("metertype")]
        public string MeterType { get; set; }

        [JsonProperty("meterinstalldate")]
        public string MeterInstallDate { get; set; }

        [JsonProperty("connectiondate")]
        public string DateOfConnection { get; set; }

        [JsonProperty("load")]
        public string SanctionLoad { get; set; }

        [JsonProperty("loadunit")]
        public string SLUnit { get; set; }

        [JsonProperty("phase")]
        public string Phase { get; set; }

        [JsonProperty("supplyvoltage")]
        public string SupplyVoltage { get; set; }

        [JsonProperty("multiplyingfactor")]
        public string MultiplyingFactor { get; set; }

        [JsonProperty("tariff")]
        public string SubCategoryId { get; set; }

        [JsonProperty("divisioncode")]
        public string DivisionCode { get; set; }

        [JsonProperty("subdivisioncode")]
        public string SubdivId { get; set; }

        [JsonProperty("feedercode")]
        public string FeederId { get; set; }

        [JsonProperty("dtrcode")]
        public string DtrId { get; set; }

        [JsonProperty("substationcode")]
        public string SubstationCode { get; set; }

        [JsonProperty("latitude")]
        public string Latitude { get; set; }

        [JsonProperty("longitude")]
        public string Longitude { get; set; }

        [JsonProperty("consumertype")]
        public string ConsumerType { get; set; }

        [JsonProperty("connectiontype")]
        public string ConnectionType { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }


    }

    public class UPPCLCommonParameterknoUpdate
    {
        [JsonProperty("consumerNo")]
        public string consumerNo { get; set; }

        [JsonProperty("newMeterNumber")]
        public string newMeterNumber { get; set; }

        [JsonProperty("applicationID")]
        public string applicationID { get; set; }

        [JsonProperty("accNo")]
        public string accNo { get; set; }
    }
    public class UPPCLRequestknoUpdateParameters
    {
        [JsonProperty("consumerNo")]
        public string consumerNo { get; set; }

        [JsonProperty("newMeterNumber")]
        public string newMeterNumber { get; set; }

        [JsonProperty("applicationID")]
        public string applicationID { get; set; }

        [JsonProperty("accNo")]
        public string accNo { get; set; }
    }
}
