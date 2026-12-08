using Genus.IoT.Essentials.Web.Views;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence.MyProvider.Data
{
    public class MeterView : View
    {
        public string MeterNumber { get; set; }
        public string ProjectName { get; set; }
        public string ManufactureName { get; set; }
        public string CommunicationMode { get; set; }
        public string Phase { get; set; }
        public string Wire { get; set; }
        public string Class { get; set; }
        public string MeterConstant { get; set; }
        public string CurrentRatingMin { get; set; }
        public string CurrentRatingMax { get; set; }
        public string VoltageRating { get; set; }
        public string MeteringMode { get; set; }
        public string CTWC { get; set; }
        public string CtRatio { get; set; }
        public string PtRatio { get; set; }
        public string FirmwareVersion { get; set; }
        public string NicFwVersion { get; set; }
        public string NicHwVersion { get; set; }
        public string SimId { get; set; }
        public string MeterIPAddress { get; set; }
        public int? DigitalDigit { get; set; }
        public DateTime? DispatchDate { get; set; }
        public DateTime? DeliveryChallanDate { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public string NicSerialNumber { get; set; }
        public string MultiplicationFactor { get; set; }
        public string PaymentMode { get; set; }
        public int? ProductionYear { get; set; }
        public int? ProductionMonth { get; set; }
        public string DispatchInstructionNumber { get; set; }
        public string DeliveryChallanNumber { get; set; }
        public string InspectionReport { get; set; }
        public string DispatchInstructionFile { get; set; }
        public string DeliveryChallanFile { get; set; }
        public string InspectionReportFile { get; set; }
        public string MeterStatus { get; set; }
        public DataTable MeterSeals { get; set; }
    }


    public class MCOResync : View
    {
        public string ConsumerNumber { get; set; }
        public string MeterNumber { get; set; }
        public  DateTime? LastSyncDate { get; set; }
        public string SyncStatus { get; set; }
        public string SyncRemarks { get; set; }
       
    }
}
