using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Providers.Repository.Data.DTOs.Enum.AssetEnum;

namespace Providers.Repository.Data.DTOs.Request
{
    public class MeterInstallation_MSEDCL
    {
        /// <summary>
        /// UAN cusumerno-1, cusumerno-2, cusumerno-3
        /// </summary>
        public string? ConsumerUAN { get; set; }
        /// <summary>
        /// enum for meter roles
        /// </summary>
        public MeterRole? MeterRole { get; set; }
         
        /// <summary>
        /// Main Meter / Check Meter
        /// </summary>
        public string? MeterCategory { get; set; }
        /// <summary>
        /// meter role Id
        /// </summary>
        public short? MeterRoleId { get; set; }
        /// <summary>
        /// PK of ServiceConnection table
        /// </summary>
        public int? ServiceConnectionId { get; set; }
        /// <summary>
        /// for insertion new meter true/1 and for update false/0 
        /// </summary>
        public byte? IsInserted { get; set; }
        public string ConsumerNumber { get; set; } 
        public string MeterNumber { get; set; } 
        public string InstallationType { get; set; }
        public string? NatureOfPremises { get; set; } = null;
        public string GeographicalAreaType { get; set; }
        public string MeterInstallationType { get; set; }
        public string BU { get; set; }

        #nullable enable
        public DateTime? InstallationDate { get; set; } = null;
        public Decimal? Latitude { get; set; }
        public Decimal? Longitude { get; set; }
        public string NetworkDeviceCode { get; set; } = string.Empty;
        public string OfficeHierarchy { get; set; } = string.Empty;
        public string? Add_replace_flag { get; set; } = string.Empty;
        public string? Ctpt_flag { get; set; } = string.Empty;
        public string? Meter_type_id { get; set; } = string.Empty;
        public string? MF { get; set; } = string.Empty;
        public string? Digits { get; set; } = string.Empty;
        public string? Scheme_code { get; set; } = string.Empty;
        public string? Scheme_name { get; set; } = string.Empty;
        public string? Meter_phase_id { get; set; } = string.Empty;
        public string? Meter_amp { get; set; } = string.Empty;
        public string? Lab_no { get; set; } = string.Empty;
        public DateTime? Testing_date { get; set; } = null;
        public DateTime? Received_date { get; set; } = null;
        public string Created_by { get; set; } = string.Empty;
        public DateTime? Created_date { get; set; } = null;
        public string Updated_by { get; set; } = string.Empty;
        public DateTime? Updated_date { get; set; } = null;
        public string? Install_by { get; set; } = string.Empty;
        public DateTime? Initial_reading_date { get; set; } = null;

        public string? From_bu { get; set; } = string.Empty;
        public string? To_bu { get; set; } = string.Empty;
        public string? From_town_id { get; set; } = string.Empty;
        public string? To_town_id { get; set; } = string.Empty;
        public string? Meter_ct_ratio { get; set; } = string.Empty;
        public string? Meter_pt_ratio { get; set; } = string.Empty;
        public string? Import_export { get; set; } = string.Empty;
        public string? Meter_at_ehvside { get; set; } = string.Empty;
        public string? Meter_install_from { get; set; } = string.Empty;
        public string? Unit_of_measurement { get; set; } = string.Empty;
        public string? Check_meter_flag { get; set; } = string.Empty;
        public string? Within_guarantee { get; set; } = string.Empty;
        public string? Reusable_meter { get; set; } = string.Empty;
        public string? Source { get; set; } = string.Empty;
        public string? Remarks { get; set; } = string.Empty;
        public string? Material_code { get; set; } = string.Empty;
        public string? Emf { get; set; } = string.Empty;
        public string? Oldmetermake { get; set; } = string.Empty;
        public string? Connected_ct_ratio { get; set; } = string.Empty;
        public string? Connected_pt_ratio { get; set; } = string.Empty;
        public string? Reading_at_disconn_Imp { get; set; } = string.Empty;
        public string? Reading_at_disconn_Exp { get; set; } = string.Empty;
        public string? Assessment_Imp { get; set; } = string.Empty;
        public string? Assessment_Exp { get; set; } = string.Empty;
        public string? Consumption_at_disconn_Imp { get; set; } = string.Empty;
        public string? Consumption_at_disconn_Exp { get; set; } = string.Empty;
      
        public string? Replaced_by_reference { get; set; } = string.Empty;
        public string? Meter_status_at_disconn { get; set; } = string.Empty;
        public List<MeterReading> MeterInitialReadings { get; set; } = new List<MeterReading>();
        public List<MeterSealDetails> MeterSealNumbers { get; set; } = new List<MeterSealDetails>();
        public Dictionary<string, UploadedFile> MeterImages { get; set; } = new Dictionary<string, UploadedFile>();
        public UploadedFile MeterVideo { get; set; } = new UploadedFile();
        public bool IsOldMeterDetails { get; set; } = false;
        public string? OldMeterNumber { get; set; } = string.Empty;
        public DateTime? LastReadingDate { get; set; } = null;
        public string? ReasonForChange { get; set; } = string.Empty;
        public string? Old_connected_ct_ratio { get; set; } = string.Empty;
        public string? Old_connected_pt_ratio { get; set; } = string.Empty;
        public string? Old_calculated_mf { get; set; } = string.Empty;
        public string? Ct_replaced_by { get; set; } = string.Empty;
        public DateTime? Ct_replaced_date { get; set; } = null;
        public List<MeterReading> OldMeterReadings { get; set; } = new List<MeterReading>();
        public List<MeterSealDetails> OldMeterSealNumbers { get; set; } = new List<MeterSealDetails>();
        public Dictionary<string, UploadedFile> OldMeterImages { get; set; } = new Dictionary<string, UploadedFile>();
        public UploadedFile? OldMeterVideo { get; set; } = new UploadedFile();
        public string? OldMeterRemarks { get; set; } = string.Empty;
        //Feeder
        public string? Feeder_dtc_meter_flag { get; set; } = string.Empty;
        public string? Feeder_name { get; set; } = string.Empty;
        public string? Feeder_type { get; set; } = string.Empty;
        public DateTime? Feeder_commissioning_date { get; set; } = null;
        public string? Feeder_voltage_level { get; set; } = string.Empty;
        public string? Feeder_merc_flag { get; set; } = string.Empty;
        //DT
        public string? DTC_NAME { get; set; }
        public DateTime? DTC_COMMISSIONING_DATE { get; set; } = null;
        public string? DTC_CAPACITY { get; set; } = string.Empty;
        public string? DTC_PHASE { get; set; } = string.Empty;
        public string? DTC_TYPE { get; set; } = string.Empty;
        public string? DTC_CENSUS_VILLLAGE_CODE { get; set; } = string.Empty;
        public string? ConsumerName { get; set; }
        public string? NewMeterMake { get; set; } = "Genus";
        public string? OldMeterStatus { get; set; } 
        public bool? IsOLDMeterReadingVisible { get; set; } = true;
#nullable restore
        public Dictionary<string, string>? Extension { get; set; }
    }

}
