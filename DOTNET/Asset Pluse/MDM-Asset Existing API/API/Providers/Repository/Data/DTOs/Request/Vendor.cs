using System;

namespace Providers.Repository.Data.DTOs.Request
{
    public class Vendor
    {
        public string CompanyName { get; set; }
        public string WorkType { get; set; }
        public string ContactPerson { get; set; }
        public string ContactDetail { get; set; }
        public string EmailID { get; set; }
        public string Address { get; set; }
    }

    public class UpdateVendor: Vendor
    {
        public bool IsUpdateRunningProjects { get; set; }
    }
}