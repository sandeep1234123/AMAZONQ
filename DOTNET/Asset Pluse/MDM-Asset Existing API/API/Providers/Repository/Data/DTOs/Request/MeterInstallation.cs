using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Providers.Repository.Data.DTOs.Enum.AssetEnum;
namespace Providers.Repository.Data.DTOs.Request
{
    public class MeterInstallation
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
        //---change in NOP
#nullable enable
        public string? NatureOfPremises { get; set; }
#nullable restore
        public DateTime? InstallationDate { get; set; }
        public string InstalledBy { get; set; }
        public string InstallationAddress { get; set; }
        public string InstallationRemark { get; set; }
#nullable enable
        public Decimal? SanctionedLoad { get; set; }
        public string? TariffCategory { get; set; }
        public bool? IsPrePaid { get; set; }
        public Decimal? RechargeAmount { get; set; }
        public DateTime? Readingdate { get; set; }
        public string? Source { get; set; }
        public Decimal? Latitude { get; set; }
        public Decimal? Longitude { get; set; }
        public string? Pole { get; set; }
#nullable restore
        public string NetworkDeviceCode { get; set; }
        public string OfficeHierarchy { get; set; }
        public List<MeterReading> MeterInitialReadings { get; set; }
        public List<MeterSealDetails> MeterSealNumbers { get; set; }
        public Dictionary<string, UploadedFile> MeterImages { get; set; }
        public UploadedFile MeterVideo { get; set; }
        public bool IsOldMeterDetails { get; set; }
        public string OldMeterNumber { get; set; }
        public string ReasonForChange { get; set; }
#nullable enable
        public DateTime? LastReadingDate { get; set; }
        public List<MeterReading>? OldMeterReadings { get; set; }
        public List<MeterSealDetails>? OldMeterSealNumbers { get; set; }
        public Dictionary<string, UploadedFile>? OldMeterImages { get; set; }
        public UploadedFile? OldMeterVideo { get; set; }
#nullable restore
        public string OldMeterRemarks { get; set; }
        //Additional Parameter
#nullable enable
        public string? ConsumerName { get; set; }
        public bool? IsOLDMeterReadingVisible { get; set; } = true;
        public string? OldMeterMake { get; set; }
        public string? OldMeterStatus { get; set; }
        public decimal? MF { get; set; }

        public string? CTRatio { get; set; }
        public string? PTRatio { get; set; }
        public string? ExternalPTRatio { get; set; }
        public string? ExternalCTRatio { get; set; }
        public string? Extension { get; set; }
        public string? MeteringMode { get; set; }
#nullable restore
    }

    public class MeterReading
    {
#nullable enable
        public string? ReadingType { get; set; }
        public decimal? ReadingValue { get; set; }
        public string? ReadingUnit { get; set; }
#nullable restore
    }

    public class MeterSealDetails
    {
        public string SealType { get; set; }
        public string SealName { get; set; }
        public string SealValue { get; set; }
    }
}
