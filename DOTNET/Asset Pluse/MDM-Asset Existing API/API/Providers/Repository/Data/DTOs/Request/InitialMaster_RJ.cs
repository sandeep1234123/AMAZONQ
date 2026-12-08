using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Newtonsoft.Json;

namespace Providers.Repository.Data.DTOs.Request
{
    using System;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    public class InitialMasterRJ
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [Range(1, 9999999)]
        public long OfficeID { get; set; }  // Ensuring 7-digit numeric value

        public long? ConsumerNo { get; set; }

        [Required]
        [Range(100000000000, 999999999999)]  // 12-digit KNO constraint
        public long KNO { get; set; }

        [Required]
        [StringLength(60)]
        public string ConnectionType { get; set; } // Single Phase, Three Phase, LTCT, HTCT

        [Required]
        [StringLength(20)]
        public string MeterNO { get; set; }

        [Required]
        [StringLength(10)]
        public string MeterMake { get; set; }

        [Required]
        [StringLength(20)]
        public string MeterInstallationType { get; set; } // Prepaid/Postpaid/SM-SM/Solar

        [Required]
        [StringLength(2)]
        public string OldMeterStatus { get; set; } // R (OK), D (Defective), W (Display Out)

        [Required]
        public DateTime InstallationDate { get; set; }

        [Required]
        [StringLength(15)]
        public string OldMeterNo { get; set; }

        [StringLength(60)]
        public string OldMtrMake { get; set; }

        public decimal? OldMF { get; set; }

        [Required]
        public decimal NewCTRN { get; set; }

        [Required]
        public decimal NewCTRD { get; set; }

        [Required]
        public decimal OldMeter_CURRENT_KWH { get; set; }

        public decimal? OldMeter_CURRENT_KVAH { get; set; }

        public decimal? OldMeter_CURRENT_KVA { get; set; }

        [Required]
        public decimal NewMeter_CURRENT_KWH { get; set; }

        public decimal? NewMeter_CURRENT_KVAH { get; set; }

        public decimal? NewMeter_CURRENT_KVA { get; set; }

        [Required]
        [StringLength(30)]
        public string TENDER_NO { get; set; }

        [Required]
        public decimal OldMtrExKwh { get; set; }

        public decimal? OldMtrExKvah { get; set; }

        public decimal? OldMtrExKva { get; set; }

        [Required]
        public decimal NewMtrExKwh { get; set; }

        public decimal? NewMtrExKvah { get; set; }

        public decimal? NewMtrExKva { get; set; }

        [Required]
        [StringLength(20)]
        public string AMISPName { get; set; } // APRAAVA / GENUS

        public decimal? OldMeterTOD1 { get; set; }
        public decimal? OldMeterTOD2 { get; set; }
        public decimal? OldMeterTOD3 { get; set; }

        public decimal? NewMeterTOD1 { get; set; }
        public decimal? NewMeterTOD2 { get; set; }
        public decimal? NewMeterTOD3 { get; set; }

        [Required]
        [StringLength(50)]
        public string TokanNo { get; set; } // Unique identifier

        public DateTime? CreatedDate { get; set; } = DateTime.UtcNow;

        [StringLength(200)]
        public string CreatedBy { get; set; }

        public DateTime? UpdatedDate { get; set; } = DateTime.UtcNow;

        [StringLength(200)]
        public string UpdatedBy { get; set; }

        public bool SyncRequired { get; set; } = true;

        [StringLength(500)]
        public string SyncRemarks { get; set; }
    }

    public class InitialMasterSync_RJ
    {
        [Key]
        [Required]
        public string KNO { get; set; }               // Consumer Number (Bigint)

        [Required]
        public string SDOCODE { get; set; }           // Sub Division Code (Number)

        [Required]
        public string Name { get; set; }            // Consumer Name

        [Required]
        public string ACCNO { get; set; }           // Binder/Account No

        [Required]
        public string Address { get; set; }         // Consumer Address

        public string EmailID { get; set; }         // Consumer Email (optional)

        public string? MobileNo { get; set; }         // Consumer Mobile No (optional, Bigint)

        [Required]
        public string TariffCode { get; set; }      // Consumer tariff code

        [Required]
        public string Connection_Category { get; set; } // Connection Category

        [Required]
        public string ConsumerStatus { get; set; }  // Service Status

        [Required]
        public decimal CONLOAD { get; set; }        // Connected Load (Numeric)

        [Required]
        public decimal? SANLOAD { get; set; }        // Sanctioned Load (Numeric)

        [Required]
        public string DTCCODE { get; set; }           // DT Code (Numeric)

        [Required]
        public long XIKVACODE { get; set; }         // XI KVA Code (Numeric)

        [Required]
        public string SUBSTATIONCODE { get; set; }    // Substation Code (Numeric)

        [Required]
        public string KWORHP { get; set; }          // Load unit (KW or HP)

        [Required]
        public string PHASE { get; set; }           // Phase (Single/Three)

        [Required]
        public string METERNO { get; set; }         // Meter Serial Number

        [Required]
        public string METERMAKE { get; set; }       // Meter Make

        [Required]
        public string MTRSTATUS { get; set; }       // Meter Status

        [Required]
        public string INSTALLATION_DATE { get; set; } // Installation Date (dd-MM-yyyy)

        [Required]
        public decimal METERING_VOLTAGE { get; set; } // Metering Voltage (Numeric)

        [Required]
        public string SUPPLY_VOLTAGE { get; set; }   // Supply Voltage

        [Required]
        public decimal CONTRACTDEMAND { get; set; }  // Contract Demand (Numeric, KVA)

        [Required]
        public float MF { get; set; }               // Multiplying Factor (Float)

        [Required]
        public string TransactionID { get; set; }    // Unique token for each request

        [Required]
        public string isSmartMeter { get; set; }     // YES/NO flag for SM-to-SM
        public string UpdateDate { get; set; }
        public string UpdateBy { get; set; }
        public string StatusRemarks { get; set; }
        public string Sync1Remarks { get; set; }
        public string Sync2Remarks { get; set; }
        public string Sync3Remarks { get; set; }
        public double last12MonthAvgConsumption { get; set; }
        public double lastFyAvgConsumption { get; set; }
        public double lastYrSameMonthConsumption { get; set; }
    }

    public class InitialMasterSync_RJUpdate
    {
        [Key]

        public string KNO { get; set; }               // Consumer Number (Bigint)


        public string SDOCODE { get; set; }           // Sub Division Code (Number)


        public string Name { get; set; }            // Consumer Name


        public string ACCNO { get; set; }           // Binder/Account No


        public string Address { get; set; }         // Consumer Address

        public string EmailID { get; set; }         // Consumer Email (optional)

        public string MobileNo { get; set; }         // Consumer Mobile No (optional, Bigint)


        public string TariffCode { get; set; }      // Consumer tariff code


        public string Connection_Category { get; set; } // Connection Category


        public string ConsumerStatus { get; set; }  // Service Status


        public decimal CONLOAD { get; set; }        // Connected Load (Numeric)

        public decimal SANLOAD { get; set; }        // Sanctioned Load (Numeric)


        public string DTCCODE { get; set; }           // DT Code (Numeric)


        public string XIKVACODE { get; set; }         // XI KVA Code (Numeric)


        public string SUBSTATIONCODE { get; set; }    // Substation Code (Numeric)


        public string KWORHP { get; set; }          // Load unit (KW or HP)


        public string PHASE { get; set; }           // Phase (Single/Three)


        public string METERNO { get; set; }         // Meter Serial Number


        public string METERMAKE { get; set; }       // Meter Make


        public string MTRSTATUS { get; set; }       // Meter Status


        public string INSTALLATION_DATE { get; set; } // Installation Date (dd-MM-yyyy)


        public decimal METERING_VOLTAGE { get; set; } // Metering Voltage (Numeric)


        public string SUPPLY_VOLTAGE { get; set; }   // Supply Voltage


        public decimal CONTRACTDEMAND { get; set; }  // Contract Demand (Numeric, KVA)


        public float MF { get; set; }               // Multiplying Factor (Float)


        public string TransactionID { get; set; }    // Unique token for each request


        public string isSmartMeter { get; set; }     // YES/NO flag for SM-to-SM
        public string UpdateDate { get; set; }
        public string CreatedBy { get; set; }
        public string UpdateBy { get; set; }
        public string Status { get; set; }
        public string StatusRemarks { get; set; }
        public string Sync1 { get; set; }
        public string Sync1Remarks { get; set; }
        public string Sync2 { get; set; }
        public string Sync2Remarks { get; set; }
        public string Sync3 { get; set; }
        public string Sync3Remarks { get; set; }

        public decimal last12MonthAvgConsumption { get; set; }
        public decimal lastFyAvgConsumption { get; set; }
        public decimal lastYrSameMonthConsumption { get; set; }
    }

    public class InitialMasterSync_RJUpdate1
    {
        [Key]

        public string KNO { get; set; }               // Consumer Number (Bigint)


        public string SDOCODE { get; set; }           // Sub Division Code (Number)


        public string Name { get; set; }            // Consumer Name


        public string ACCNO { get; set; }           // Binder/Account No


        public string Address { get; set; }         // Consumer Address

        public string EmailID { get; set; }         // Consumer Email (optional)

        public string MobileNo { get; set; }         // Consumer Mobile No (optional, Bigint)


        public string TariffCode { get; set; }      // Consumer tariff code


        public string Connection_Category { get; set; } // Connection Category


        public string ConsumerStatus { get; set; }  // Service Status


        public decimal CONLOAD { get; set; }        // Connected Load (Numeric)

        public decimal SANLOAD { get; set; }        // Sanctioned Load (Numeric)


        public string DTCCODE { get; set; }           // DT Code (Numeric)


        public string XIKVACODE { get; set; }         // XI KVA Code (Numeric)


        public string SUBSTATIONCODE { get; set; }    // Substation Code (Numeric)


        public string KWORHP { get; set; }          // Load unit (KW or HP)


        public string PHASE { get; set; }           // Phase (Single/Three)


        public string METERNO { get; set; }         // Meter Serial Number


        public string METERMAKE { get; set; }       // Meter Make


        public string MTRSTATUS { get; set; }       // Meter Status


        public string INSTALLATION_DATE { get; set; } // Installation Date (dd-MM-yyyy)


        public decimal METERING_VOLTAGE { get; set; } // Metering Voltage (Numeric)


        public string SUPPLY_VOLTAGE { get; set; }   // Supply Voltage


        public decimal CONTRACTDEMAND { get; set; }  // Contract Demand (Numeric, KVA)


        public float MF { get; set; }               // Multiplying Factor (Float)


        public string TransactionID { get; set; }    // Unique token for each request


        public string isSmartMeter { get; set; }     // YES/NO flag for SM-to-SM
        public string UpdateDate { get; set; }
        public string UpdateBy { get; set; }
        public string Status { get; set; }
        public string StatusRemarks { get; set; }
        public string Sync1Remarks { get; set; }
        public string Sync2Remarks { get; set; }
        public string Sync3Remarks { get; set; }
        public decimal last12MonthAvgConsumption { get; set; }
        public decimal lastFyAvgConsumption { get; set; }
        public decimal lastYrSameMonthConsumption { get; set; }
    }



    public class JVVNL_NSCDetails
    {
        public int Id { get; set; }
        public string ConsumerNo { get; set; }
        public string OldMeterNumber { get; set; }
        public string NewMeterNumber { get; set; }
        public DateTime? InstallDate { get; set; }
        public DateTime? ReplaceDate { get; set; }
        public string MeteringMode { get; set; }
        public string Manufacturer { get; set; }
        public string Phase { get; set; }
        public string OfficeId { get; set; }
    }

    public class NSCDetailsPayload
    {
        public string Email { get; set; }
        public string Phase { get; set; }
        public string DtCode { get; set; }
        public int ConLoad { get; set; }
        public int SdoCode { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string XikvaCode { get; set; }
        public string FatherName { get; set; }
        public string TariffCode { get; set; }
        public string RequestType { get; set; }
        public string VillageName { get; set; }
        public long MobileNumber { get; set; }
        public string ApplicantName { get; set; }
        public long ApplicationId { get; set; }
        public string SupplyVoltage { get; set; }
        public int ContractDemand { get; set; }
        public int SanctionedLoad { get; set; }
        public DateTime ApplicationDate { get; set; }
        public string ApplicantAddress { get; set; }
        public string ConnectionCategory { get; set; }
        public string SanctionedLoadUnit { get; set; }
        public string PrepaidPostpaidFlag { get; set; }
    }

    public class NscRequest
    {
        public long transactionId { get; set; }
        public List<NscData> data { get; set; }
    }

    public class NscData
    {
        public string officeid { get; set; }
        public long applicationid { get; set; }
        public string connectiontype { get; set; }
        public string meterno { get; set; }
        public string metermake { get; set; }
        public int meterinstallationtype { get; set; }
        public string installationdate { get; set; }
        public string newctrn { get; set; }
        public int newctrd { get; set; }
        public int meterdigit { get; set; }
        public decimal accuracyclass { get; set; }
        public string ampererating { get; set; }

        public decimal? newmeter_current_kwh { get; set; }
        public decimal? newmeter_current_kvah { get; set; }
        public decimal? newmeter_current_kva { get; set; }

        public string tender_no { get; set; }

        public decimal? newmtrexkwh { get; set; }
        public decimal? newmtrexkvah { get; set; }
        public decimal? newmtrexkva { get; set; }

        public string amispname { get; set; }

        public decimal? newmetertod1 { get; set; }
        public decimal? newmetertod2 { get; set; }
        public decimal? newmetertod3 { get; set; }

        public decimal latitude { get; set; }
        public decimal longitude { get; set; }
    }


    public class MeterInstallationModel
    {
        public int Id { get; set; }
        public string ConsumNo { get; set; }
        public string OldMeterNumber { get; set; }
        public DateTime? ReplaceDate { get; set; }
        public string OldMeterStatus { get; set; }
        public string NewMtrNo { get; set; }
        public DateTime? InstallDate { get; set; }
        public string InstlType { get; set; }
        public string Extension { get; set; }
        public int? SyncAttemptCount { get; set; }
        public string MeteringMode { get; set; }
        public string Pole { get; set; }
        public string NwdvcCode { get; set; }
        public string Mf { get; set; }
        public string ExternalCtRatio { get; set; }
        public string ExternalPtRatio { get; set; }
        public string InstlRmk { get; set; }
        public bool? IsPrepaid { get; set; }
        public int? DgtlDigit { get; set; }
        public int? YearOfManufacture { get; set; }
        public string Phase { get; set; }
        public string Manufacturer { get; set; }
        public string Class { get; set; }
        public string CurrRtgMin { get; set; }
        public string CurrRtgMax { get; set; }
        public string OfficeId { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string ReadingType { get; set; }
        public decimal? ReadingValue { get; set; }
        public DateTime? EventDate { get; set; }
        public string Event { get; set; }
    }
}
