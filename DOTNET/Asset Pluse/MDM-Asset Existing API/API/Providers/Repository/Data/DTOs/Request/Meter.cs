using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class Meter
    {
        public Meter()
        {
            MeterSeal = new List<MeterSeal>();
        }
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
        public Int64 DigitalDigit { get; set; }
        public DateTime? DispatchDate { get; set; } 
        public DateTime? DeliveryChallanDate { get; set; } 
        public DateTime? ReceivedDate { get; set; }
        public string NicSerialNumber { get; set; }
        public string MultiplicationFactor { get; set; }
        public string PaymentMode { get; set; }
        public int ProductionYear { get; set; }
        public int ProductionMonth { get; set; }
        public string DispatchInstructionNumber { get; set; }
        public string DeliveryChallanNumber { get; set; }
        public string InspectionReport { get; set; }
        public UploadedFile? DispatchInstructionFile { get; set; }
        public UploadedFile? DeliveryChallanFile { get; set; }
        public UploadedFile? InspectionReportFile { get; set; }
        public string Remarks { get; set; }
        public string MeterStatus { get; set; }
        public List<MeterSeal> MeterSeal { get; set; }
    }
    public class MCOResyncRequest
    {
        public string meterNumber { get; set; }
    }
    public class MeterSeal
    {
        public string SealNumber { get; set; }
        public string SealType { get; set; }
    }

    public class MeterFiles
    {
        public string DeliveryChallanNumber { get; set; }
        public string DispatchInstructionNumber { get; set; }
        public string InspectionReport { get; set; }
        public string RowIdentity { get; set; }
    }
}
