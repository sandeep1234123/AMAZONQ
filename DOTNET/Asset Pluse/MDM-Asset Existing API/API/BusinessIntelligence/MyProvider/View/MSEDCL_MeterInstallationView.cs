using Genus.IoT.Essentials.Web.Views;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence.MyProvider.Data
{
    public class MSEDCL_MeterInstallationDetailView : View
    {
        public string ConsumerNumber { get; set; }
        public string MeterNumber { get; set; }
        public string Phase { get; set; }
        public string CTWC { get; set; }
        public string InstallationType { get; set; }
        public string? NatureOfPremises { get; set; }
        public DateTime? InstallationDate { get; set; }
        public string InstalledBy { get; set; }
        public string InstallationAddress { get; set; }
        public string InstallationRemark { get; set; }
        public decimal? SanctionedLoad { get; set; }
        public string TariffCategory { get; set; }
        public bool IsPrePaid { get; set; }
        public int? RechargeAmount { get; set; }
        public Decimal? Latitude { get; set; }
        public Decimal? Longitude { get; set; }
        public string NetworkDeviceCode { get; set; }
        public string OfficeHierarchy { get; set; }

        public DataTable InitialMeterSeals { get; set; }
        public DataTable InitialMeterReadings { get; set; }
        public DataTable InitialMeterImagesAndVideo { get; set; }

        public string OldMeterNumber { get; set; }
        public DateTime? LastReadingDate { get; set; }
        public string ReasonForChange { get; set; }
        public string OldMeterRemark { get; set; }

        public DataTable OldMeterSealsDetail { get; set; }
        public DataTable OldMeterReadings { get; set; }
        public DataTable OldMeterImagesAndVideo { get; set; }

        public string BU { get; set; }
        public string MeterInstallationType { get; set; }
        public string GeographicalAreaType { get; set; }
        public string Add_Replace_Flag { get; set; }
        public string CTPT_Flag { get; set; }
        public string Meter_Type_Id { get; set; }
        public string Scheme_Code { get; set; }
        public string Scheme_Name { get; set; }
        public string Meter_AMP { get; set; }
        public string Meter_CT_Ratio { get; set; }
        public string Meter_PT_Ratio { get; set; }
        public string Connected_CT_Ratio { get; set; }
        public string Connected_PT_Ratio { get; set; }


    }


    //public class MeterInstallationView : View
    //{
    //    public string ConsumerNumber { get; set; }
    //    public string MeterNumber { get; set; }
    //    public string Phase { get; set; }
    //    public string CTWC { get; set; }
    //    public string InstallationType { get; set; }
    //    public string NatureOfPremises { get; set; }
    //    public DateTime? InstallationDate { get; set; }
    //    public string InstalledBy { get; set; }
    //    public string InstallationAddress { get; set; }
    //    public string InstallationRemark { get; set; }
    //    public decimal? SanctionedLoad { get; set; }
    //    public string TariffCategory { get; set; }
    //    public bool IsPrePaid { get; set; }
    //    public int? RechargeAmount { get; set; }
    //    public Decimal? Latitude { get; set; }
    //    public Decimal? Longitude { get; set; }
    //    public string NetworkDeviceCode { get; set; }
    //    public string OfficeHierarchy { get; set; }

    //    public DataTable InitialMeterSeals { get; set; }
    //    public DataTable InitialMeterReadings { get; set; }
    //    public DataTable InitialMeterImagesAndVideo { get; set; }
    //}
}
