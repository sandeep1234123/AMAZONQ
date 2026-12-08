using System;

namespace Providers.Repository.Data.DTOs.Request
{
    public class Consumer
    {
        public string KNo { get; set; }
        public string ConsumerName { get; set; }
        public string DOB { get; set; }
        public string Gender { get; set; }
        public string EmailId { get; set; }
        public string Mobile { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string District { get; set; }
        public string State { get; set; }
        public string PinCode { get; set; }
    }
}