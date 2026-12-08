using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Providers.Repository.Data.DTOs.Enum.AssetEnum;

namespace Providers.Repository.Data.DTOs.Request
{
    public class MI
    {

#nullable enable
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
        public string? MeterCategory { get; set; }
        /// <summary>
        /// PK of ServiceConnection table
        /// </summary>
        public int? ServiceConnectionId { get; set; }
        /// <summary>
        /// for insertion new meter true/1 and for update false/0 
        /// </summary>
        public byte? IsInserted { get; set; }
        public string? Version { get; set; }
        public string? ConsumerNumber { get; set; }
        public string? ConsumerName { get; set; }
#nullable restore
        public string NewMeterSerialNumber { get; set; }
        public string InstallationType { get; set; }
#nullable enable
        public string? NewMeterMake { get; set; }
#nullable restore
        public DateTime InstallationDate { get; set; }
#nullable enable
        public string? InstallationAddress { get; set; }
        public string? InstalledBy { get; set; }
        public string? InstallationRemark { get; set; }
        public string? MeteringMode { get; set; }
        public string? PaymentMode { get; set; }
        public string? NatureOfPremises { get; set; }
        public string? OfficeHierarchy { get; set; }
        public string? NetworkHierarchy { get; set; }
        public string? Pole { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
#nullable restore
        public bool IsOldMeterAvailable { get; set; }
        public bool IsOldMeterReadingVisible { get; set; }
        public string OldMeterSerialNumber { get; set; }
        public string OldMeterMake { get; set; }
        public string OldMeterStatus { get; set; }
        public string ReasonForChange { get; set; }
        public Int64? NewMeterMF { get; set; }
        public string MeterCTRatio { get; set; }
        public string MeterPTRatio { get; set; }
        public string ExternalCTRatio { get; set; }
        public string ExternalPTRatio { get; set; }
#nullable enable
        public List<MeterReading>? NewMeterReadings { get; set; }
        public List<MeterSealDetails>? NewMeterSeals { get; set; }
        public List<UploadedFile>? NewMeterPhotos { get; set; }
        public List<MeterReading>? OldMeterReadings { get; set; }
        public List<MeterSealDetails>? OldMeterSeals { get; set; }
        public List<UploadedFile>? OldMeterPhotos { get; set; }
        public Dictionary<string, string>? Extension { get; set; }
       
#nullable restore
    }


}
