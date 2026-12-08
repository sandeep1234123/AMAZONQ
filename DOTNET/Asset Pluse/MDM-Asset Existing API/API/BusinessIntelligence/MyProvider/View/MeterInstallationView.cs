using Genus.IoT.Essentials.Web.Views;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence.MyProvider.Data
{
    public class MeterInstallationDetailView : View
    {
        public string ConsumerNumber { get; set; }
        public string MeterNumber { get; set; }
        public string Phase { get; set; }
        public string CTWC { get; set; }
        public string InstallationType { get; set; }
#nullable enable
        public string? NatureOfPremises { get; set; }
        public DateTime? InstallationDate { get; set; }
#nullable restore
        public string InstalledBy { get; set; }
        public string InstallationAddress { get; set; }
        public string InstallationRemark { get; set; }
#nullable enable
        public decimal? SanctionedLoad { get; set; }
        public string? SanctionedLoadUnit { get; set; }
#nullable restore
        public string TariffCategory { get; set; }
        public bool IsPrePaid { get; set; }
#nullable enable
        public int? RechargeAmount { get; set; }
        public Decimal? Latitude { get; set; }
        public Decimal? Longitude { get; set; }
#nullable restore
        public string NetworkDeviceCode { get; set; }
        public string OfficeHierarchy { get; set; }
        public string DTType { get; set; }
        public decimal DTCapacity {  get; set; }
        public string FeederType {  get; set; }
        public string Consumername { get; set; }
#nullable enable
        //public string? Newmetermake { get; set; }
        public bool? Isoldmeterreadingvisible { get; set; }
        public string? Oldmetermake { get; set; }
        public string? Oldmeterstatus { get; set; }
#nullable restore
        public DataTable InitialMeterSeals { get; set; }
        public DataTable InitialMeterReadings { get; set; }
        public DataTable InitialMeterImagesAndVideo { get; set; }

        public string OldMeterNumber { get; set; }
#nullable enable
        public DateTime? LastReadingDate { get; set; }
#nullable restore
        public string ReasonForChange { get; set; }
        public string OldMeterRemark { get; set; }

        public DataTable OldMeterSealsDetail { get; set; }
        public DataTable OldMeterReadings { get; set; }
        public DataTable OldMeterImagesAndVideo { get; set; }

        public string SubStationName { get; set; }
        public string SubStationCode { get; set; }
        public string FeederName { get; set; }
        public string FeederCode { get; set; }
        public string DtName { get; set; }
        public string DtCode { get; set; }


        public string CTRatio { get; set; }
        public string PTRatio { get; set; }
        public string ExternalCTRatio { get; set; }
        public string ExternalPTRatio { get; set; }
        public string MF { get; set; }

    }


    public class MeterInstallationView : View
    {
        public string ConsumerNumber { get; set; }
        public string MeterNumber { get; set; }
        public string Phase { get; set; }
        public string CTWC { get; set; }
        public string InstallationType { get; set; }
        public string NatureOfPremises { get; set; }
#nullable enable
        public DateTime? InstallationDate { get; set; }
#nullable restore
        public string InstalledBy { get; set; }
        public string InstallationAddress { get; set; }
        public string InstallationRemark { get; set; }
#nullable enable
        public decimal? SanctionedLoad { get; set; }
#nullable restore
        public string TariffCategory { get; set; }
        public bool IsPrePaid { get; set; }
#nullable enable
        public int? RechargeAmount { get; set; }
        public Decimal? Latitude { get; set; }
        public Decimal? Longitude { get; set; }
#nullable restore
        public string NetworkDeviceCode { get; set; }
        public string OfficeHierarchy { get; set; }

        public DataTable InitialMeterSeals { get; set; }
        public DataTable InitialMeterReadings { get; set; }
        public DataTable InitialMeterImagesAndVideo { get; set; }
    }


    public class NSCDashboardDetailsModel:View
    {
        public string ConsumerNo { get; set; }
        public string ConsumerName { get; set; }
        public string Phase { get; set; }
        public string PaymentMode { get; set; }
        public string InstallType { get; set; }
        public string KNo { get; set; }    
        public string Zone { get; set; }
        public string Circle { get; set; }
        public string Division { get; set; }
        public string SubDivision { get; set; }
     
        public string ValidationStatus { get; set; }
        public DateTime? SyncDate { get; set; }

        public string InstallStatus { get; set; }
        public DateTime? InstallDate { get; set; }

 
        public string PushStatus { get; set; }
        public DateTime? PushSyncDate { get; set; }
        public string SyncRemarks { get; set; }


        public string IsKNoAvailable { get; set; }
        public DateTime? KNoSyncDate { get; set; }


        public string IsMeterKNoAvailable { get; set; }
        public DateTime? MeterKNoSyncDate { get; set; }


        public string ApplicationId { get; set; }
        public DateTime? ApplicationDate { get; set; }
        public string MeterNo { get; set; }
    }


}
