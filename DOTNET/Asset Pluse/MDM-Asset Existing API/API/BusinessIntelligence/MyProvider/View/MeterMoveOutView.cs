using Genus.IoT.Essentials.Web.Views;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence.MyProvider.Data
{
    public class MeterMoveOutView : View
    {
        public string ConsumerNumber { get; set; }
        public string MeterNumber { get; set; }
        public string Phase { get; set; }
        public string CTWC { get; set; }
        public string InstallationType { get; set; }
        public string NatureOfPremises { get; set; }
        public DateTime? InstallationDate { get; set; }
        public string InstalledBy { get; set; }
        public string InstallationAddress { get; set; }
        public string InstallationRemark { get; set; }
        public decimal? SanctionedLoad { get; set; }
        public string TariffCategory { get; set; }
        public bool IsPrePaid { get; set; }
        public int? RechargeAmount { get; set; }
        public DataTable InitialMeterSeals { get; set; }
        public DataTable InitialMeterReadings { get; set; }
        public DataTable InitialMeterImagesAndVideo { get; set; }

        public Decimal? Latitude { get; set; }
        public Decimal? Longitude { get; set; }
        public string NetworkDeviceCode { get; set; }
        public string OfficeHierarchy { get; set; }


        public DateTime? MoveOutLastReadingDate { get; set; }
        public string ReasonToMoveOut { get; set; }
        public DateTime? MoveOutDate { get; set; }
        public string MoveOutBy { get; set; }
        public string MoveOutRmk { get; set; }
        public DataTable MoveOutMeterSealsDetail { get; set; }
        public DataTable MoveOutMeterLastReadings { get; set; }
        public DataTable MoveOutMeterImagesAndVideo { get; set; }
    }
}
