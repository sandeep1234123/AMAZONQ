using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Genus.IoT.Essentials.ConfigurationManagement;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Providers.Repository.Data.DTOs.Request
{

    public class InitialMasterSync
    {
        public string? RequestId { get; set; }
        public string AccountId { get; set; }
        #nullable enable
        public string? ConsumerName { get; set; }
        public string? Address1 { get; set; }
        public string? Address2 { get; set; } = string.Empty;
        public string? Address3 { get; set; } = string.Empty;
        public Int64? Postcode { get; set; } = null;
        public Int64? MobileNumber { get; set; } = null;
        public Int64? WhatsappNumber { get; set; } = null;
        public string? Email { get; set; } = string.Empty;
        public string? BadgeNumber { get; set; }
        public string? SupplyTypecode { get; set; }
        public string? MeterSrno { get; set; }
        public float? SanctionedLoad { get; set; }
        public string? LoadUnit { get; set; }
        public DateTime? MeterInstalldate { get; set; }= DateTime.MinValue;
        public DateTime? CustomerEntrydate { get; set; } = DateTime.MinValue;   
        public string? ConnectionStatus { get; set; }
        public string? PrepaidPostpaidflag { get; set; }
        public string? NetMeterflag { get; set; }
        public string? ShuntCapacitorflag { get; set; }
        public string? GreenEnergyflag { get; set; }
        public Int64? PowerLoomcount { get; set; } = null;
        public string? RateSchedule { get; set; }
        public string? MeterType { get; set; }
        public string? MeterMake { get; set; }
        public float? MultiplyingFactor { get; set; }
        public string? Meterstatus { get; set; }
        public float? Arrears { get; set; }
        public float? PrepaidOpeningbalance { get; set; }
        public string? DivisionCode { get; set; }
        public string? SubDivCode { get; set; }
        public string? DtrCode { get; set; }
        public string? FeederCode { get; set; }
        public string? SubstaionCode { get; set; }
        public string? ServiceAgreementid { get; set; }
        public string? BillCycle { get; set; }
        public string? EdApplicable { get; set; }
        public float? LPSC { get; set; }
        //Number of Power Looms - 1.0HP
        public string? Param1 { get; set; }
        //ED Exemption Effective Date -
        /// <summary>
        /// If this date is Future Date then ED will not be applicable irrespective of edApplicable Flag. Once the date is crossed consumer will be applicable for ED based on edApplicable Flag.
        /// </summary>
        public string? Param2 { get; set; }
        //Opening Export Unit
        public string? Param3 { get; set; }
        //meteringVoltage
        public string? Param4 { get; set; }
        //supplyVoltage
        public string? Param5 { get; set; }
        //1.17 version consumerType  This element will pass the value whether Consumer is Temporary or Permanent.T - Temporary P - Permanent
        public string? Param6 { get; set; }
        public string? Param7 { get; set; }
        public string? Param8 { get; set; }
        public string? ConsumerType { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public DateTime? OffSeasonstartDate { get; set; }
        public DateTime? OffSeasonendDate { get; set; }
        public string? OffSeasonbenifitFlag { get; set; }
        public string? OffSeasonviolationCount { get; set; }
        public string? openAccess { get; set; }
        public float? OffSeasonload { get; set; }
        //End of insertion 1.17
        public DateTime? CreatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdateDate { get; set; }
        public string? UpdateBy { get; set; }
        #nullable restore
    }
    public class InitialMaster
    {
        public string AccountID { get; set; }
        public string OldBadgeNumber { get; set; }
        public string NewBadgeNumber { get; set; }
        public string NewMeterTypecode { get; set; }
        public string ManufacturerCode { get; set; }
        public string NewMeterSerialNo { get; set; }
#nullable enable
        public string? NETMetering { get; set; }
        public string? RatingOfMeter { get; set; }
        public DateTime? MeterReplacementDate { get; set; }
        public float? FinalReadKW { get; set; }
        public float? FinalReadKWH { get; set; }
        public float? FinalReadKVAH { get; set; }
        public float? FinalReadKVA { get; set; }
        public float? FinalReadKWHX { get; set; }
        public float? FinalReadKVHX { get; set; }
        public float? FinalReadKWHE { get; set; }
        public float? FinalReadKV_E { get; set; }
        public float? initialReadKW { get; set; }
        public float? initialReadKWH { get; set; }
        public float? initialReadKVAH { get; set; }
        public float? initialReadKVA { get; set; }
        public float? initialReadKWHX { get; set; }
        public float? initialReadKVHX { get; set; }
        public float? initialReadKV_E { get; set; }
        public float? initialReadKWHE { get; set; }
        public string? SealingCertificateNo { get; set; }
        public string? MeterBodySealType01 { get; set; }
        public string? MeterBodySealType02 { get; set; }
        public string? MeterBodySealNumber01 { get; set; }
        public string? MeterBodySealNumber02 { get; set; }
        public string? MeterBoxSealType01 { get; set; }
        public string? MeterBoxSealType02 { get; set; }
        public string? MeterBoxSealNumber01 { get; set; }
        public string? MeterBoxSealNumber02 { get; set; }
        public string? MeterChamberSealType { get; set; }
        public string? MeterChamberSealNumber { get; set; }
        public string? MeterManufactureSealType { get; set; }
        public string? MeterManufacturerSealNumber { get; set; }
        public string? CTChamberSealType { get; set; }
        public string? CTChamberSealNo { get; set; }
        public string? MeterTPSealType { get; set; }
        public string? MeterTPSealNo { get; set; }
        public string? NICSealType { get; set; }
        public string? NICSealNo { get; set; }
        public string? MeterCTRatio { get; set; }
        public string? MeterPTRatio { get; set; }
        public string? LineCTRatio { get; set; }
        public string? LinePTRatio { get; set; }
        public string? KVAAssessedUnits { get; set; } = "0";
        public string? KVAHAssessedUnits { get; set; } = "0";
        public string? KWAssessedUnits { get; set; } = "0";
        public string? KWHAssessedUnits { get; set; } = "0";
        public string? PrepaidPostpaidflag { get; set; }
        public string? OldMeterStatus { get; set; }
        public string? District { get; set; }
        public string? TownName { get; set; }
        public string? VillageName { get; set; }
        public string? HabitationCode { get; set; }
        public string? AMISPCode { get; set; }
        //public string? MeterManufactureSealType { get; set; }
        public string? MetermanuFactureSealNumber { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdateDate { get; set; }
        public string? UpdateBy { get; set; }
#nullable restore

    }
    public class InitialMasterSM
    {
        public string AccountId { get; set; } = null!;
        public string? OldBadgeNumber { get; set; }
        public string NewBadgeNumber { get; set; } = null!;
        public string NewMeterTypeCode { get; set; } = null!;
        public string ManufacturerCode { get; set; } = null!;
        public string NewMeterSerialNo { get; set; } = null!;
        public string NetMetering { get; set; } = null!;
        public string RatingOfMeter { get; set; } = null!;
        public DateTime MeterReplacementDate { get; set; }

        public decimal? FinalReadKw { get; set; }
        public decimal? FinalReadKwh { get; set; }
        public decimal? FinalReadKvah { get; set; }
        public decimal? FinalReadKva { get; set; }
        public decimal? FinalReadKwhx { get; set; }
        public decimal? FinalReadKvhx { get; set; }
        public decimal? FinalReadKwhe { get; set; }
        public decimal? FinalReadKvE { get; set; }

        public decimal? InitialReadKw { get; set; }
        public decimal? InitialReadKwh { get; set; }
        public decimal? InitialReadKvah { get; set; }
        public decimal? InitialReadKva { get; set; }
        public decimal? InitialReadKwhx { get; set; }
        public decimal? InitialReadKvhx { get; set; }
        public decimal? InitialReadKvE { get; set; }
        public decimal? InitialReadKwhe { get; set; }

        public string SealingCertificateNo { get; set; } = null!;
        public string MeterBodySealType { get; set; } = null!;
        public string MeterBodySealNumber { get; set; } = null!;
        public string MeterBoxSealType { get; set; } = null!;
        public string MeterBoxSealNumber { get; set; } = null!;
        public string? MeterChamberSealType { get; set; }
        public string? MeterChamberSealNumber { get; set; }
        public string? MeterManufacturerSealType { get; set; }
        public string? MeterManufacturerSealNumber { get; set; }
        public string? CtChamberSealType { get; set; }
        public string? CtChamberSealNo { get; set; }

        public string MeterTpSealType { get; set; } = null!;
        public string MeterTpSealNo { get; set; } = null!;
        public string NicSealType { get; set; } = null!;
        public string NicSealNo { get; set; } = null!;

        public string? MeterCtRatio { get; set; }
        public string? MeterPtRatio { get; set; }
        public string? LineCtRatio { get; set; }
        public string? LinePtRatio { get; set; }

        public decimal? KvaAssessedUnits { get; set; }
        public decimal? KvahAssessedUnits { get; set; }
        public decimal? KwAssessedUnits { get; set; }
        public decimal? KwhAssessedUnits { get; set; }

        public char PrepaidPostpaidFlag { get; set; }
        public string OldMeterStatus { get; set; } = null!;

        public string? District { get; set; }
        public string? TownName { get; set; }
        public string? VillageName { get; set; }
        public string? HabitationCode { get; set; }

        public string AmispCode { get; set; } = null!;

        public string MeterBodySealType02 { get; set; } = null!;
        public string MeterBodySealNumber02 { get; set; } = null!;
        public string? MeterBoxSealType02 { get; set; }
        public string? MeterBoxSealNumber02 { get; set; }

        public DateTime? CreatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdateDate { get; set; }
        public string? UpdateBy { get; set; }

        public bool SyncRequired { get; set; } = true;
        public string? SyncRemarks { get; set; }

        public bool IsMcoType { get; set; } = false;
    }


}
