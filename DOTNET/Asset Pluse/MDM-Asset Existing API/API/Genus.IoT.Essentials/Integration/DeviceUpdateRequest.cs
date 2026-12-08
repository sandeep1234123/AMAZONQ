using System;
using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Integration
{
    public enum PaymentMode
    {
        PostPaid,
        Prepaid
    }

    public enum MeteringMode
    {
        Forward,
        Net
    }
    public class DeviceUpdateRequest
    {
        public string ID { get; set; }
        public string Manufacturer { get; set; }
        public string Type { get; set; } //To be converted to Enum or Const Class
        public string SimSerialNumber { get; set; }
        public string NicSerialNumber { get; set; }
        public string MobileNumber { get; set; }
        public string IPAddress { get; set; }
        public MeteringMode MeteringMode { get; set; } //To be converted to Enum or Const Class

        //installation details
        public DateTime? InstallationDate { get; set; }
        public DateTime? RemovalDate { get; set; }
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public string ConsumerID { get; set; }
        public string HierarchyLastLevel { get; set; }
        public string ConnStatus { get; set; } //Wont use for now
        public PaymentMode PaymentMode { get; set; } 
    }
}
