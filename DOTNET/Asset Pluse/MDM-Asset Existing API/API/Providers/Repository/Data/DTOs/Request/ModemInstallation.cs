using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class ModemInstallation
    {
        public string ConsumerNumber { get; set; }
        public string ModemNumber { get; set; }
        public string Type { get; set; }
        public string InstallationType { get; set; }
        public DateTime? InstallationDate { get; set; }
        public string InstalledBy { get; set; }
        public string InstallationAddress { get; set; }
        public string InstallationRemark { get; set; }
        public Decimal? OldMeterPF { get; set; }
        public Decimal? Latitude { get; set; }        
        public Decimal? Longitude { get; set; }
        public string NetworkDeviceCode { get; set; }
        public string OfficeHierarchy { get; set; }
        public string ModemSerialNumber { get; set; }
        public string ModemMake { get; set; }
        public string ModemCondition { get; set; }
        public string ModemCableType { get; set; }

        public List<ModemSealDetails> ModemSealNumbers { get; set; }
        public Dictionary<string, UploadedFile> ModemImages { get; set; }
        public UploadedFile ModemVideo { get; set; }

        public bool IsOldMeterDetails { get; set; }
        public bool IsOldModemDetails { get; set; }
        public string OldMeterNumber { get; set; }
        public string ReasonForChange { get; set; }
        #nullable enable
        public DateTime? LastReadingDate { get; set; }
        public List<MeterSealDetails>? OldMeterSealNumbers { get; set; }
        public Dictionary<string, UploadedFile>? OldMeterImages { get; set; }
        public Dictionary<string, UploadedFile>? OldModemImages { get; set; }
        public UploadedFile? OldMeterVideo { get; set; }
        #nullable restore
        public string OldMeterRemarks { get; set; }
        public List<OldMeterReading> OldMeterReadings { get; set; }

        public string Event { get; set; }
        public DateTime? EventDate { get; set; }
        public DateTime? CreatedDate { get; set; }


    }

    public class ModemReplacement : ModemInstallation
    {

        public string OldModemNumber { get; set; }
        public string OldModemMake { get; set; }
        public string OldModemCondition { get; set; }
        public string OldModemCableType { get; set; }
        public List<ModemSealDetails> OldModemSealNumbers { get; set; }



    }
    public class ModemSealDetails
    {
        public string SealType { get; set; }
        public string SealName { get; set; }
        public string SealValue { get; set; }
    }
    public class OldMeterReading
    {
        #nullable enable
        public string? ReadingType { get; set; }
        public decimal? ReadingValue { get; set; }
        #nullable restore
    }
}
