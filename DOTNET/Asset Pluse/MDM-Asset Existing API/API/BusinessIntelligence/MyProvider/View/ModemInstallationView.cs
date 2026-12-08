using Genus.IoT.Essentials.Web.Views;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence.MyProvider.Data
{
    public class ModemInstallationDetailView : View
    {
        public string ConsumerNumber { get; set; }
        public string ModemNumber { get; set; }
        public string Type { get; set; }
        public string InstallationType { get; set; }
        public DateTime? InstallationDate { get; set; }
        public string InstalledBy { get; set; }
        public string InstallationAddress { get; set; }
        public string InstallationRemark { get; set; }
        public Decimal? Latitude { get; set; }
        public Decimal? Longitude { get; set; }
        public string NetworkDeviceCode { get; set; }
        public string OfficeHierarchy { get; set; }
        public string ModemSerialNumber { get; set; }
        public string ModemMake { get; set; }
        public string ModemCondition { get; set; }
        public string ModemCableType { get; set; }


        public string OldMeterNumber { get; set; }
        public DateTime? LastReadingDate { get; set; }
        public string ReasonForChange { get; set; }
        public string OldMeterRemark { get; set; }

        public DataTable OldMeterSealsDetail { get; set; }
        public DataTable OldMeterReadings { get; set; }
        public DataTable OldMeterImagesAndVideo { get; set; }
    }


    public class ModemInstallationView : View
    {
        public string ConsumerNumber { get; set; }
        public string ModemNumber { get; set; }
        public string Type { get; set; }

        public string InstallationType { get; set; }
        public DateTime? InstallationDate { get; set; }
        public string InstalledBy { get; set; }
        public string InstallationAddress { get; set; }
        public string InstallationRemark { get; set; }
        public Decimal? Latitude { get; set; }
        public Decimal? Longitude { get; set; }
        public string NetworkDeviceCode { get; set; }
        public string OfficeHierarchy { get; set; }
        public string ModemSerialNumber { get; set; }
        public string ModemMake { get; set; }
        public string ModemCondition { get; set; }
        public string ModemCableType { get; set; }

        public DataTable ModemSeals { get; set; }
        public DataTable ModemImagesAndVideo { get; set; }
    }
}
