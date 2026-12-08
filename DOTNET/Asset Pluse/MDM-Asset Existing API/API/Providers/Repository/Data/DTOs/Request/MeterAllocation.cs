using Microsoft.AspNetCore.Http;
using Genus.IoT.Essentials.DataStructures;
using System;
using System.Collections.Generic;
using Providers.Repository.Data.DTOs.Response;

namespace Providers.Repository.Data.DTOs.Request
{
    //API Request
    public class VendorMeterAllocation
    {
        public Vendor ProjectVendor { get; set; }
        public ProjectMeterType SelectedMeterType { get; set; }
        public SelectedMeters MetersToAllocate { get; set; }  
    }

    public class SelectedMeters
    {
        public string MetersList { get; set; }
        public IFormFile ImportedFile { get; set; }
        public Range<string> MeterNumberRange { get; set; }
    }

    //Service Request
    public class MetersToAllocate
    {
        public MetersToAllocate()
        {
            MeterNumbers = new List<string>();
        }
        public string ProjectName { get; set; }
        public Vendor ProjectVendor { get; set; }
        public ProjectMeterType SelectedMeterType { get; set; }
        public List<string> MeterNumbers { get; set; }
    }

    public class ModemsToAllocate
    {
        public ModemsToAllocate()
        {
            ModemNumbers = new List<string>();
        }
        public string ProjectName { get; set; }
        public Vendor ProjectVendor { get; set; }
        public ProjectModemType SelectedModemType { get; set; }
        public List<string> ModemNumbers { get; set; }
    }

    public class EligibleMetersToAllocate
    {
        public RequestDetails RequestDetails { get; set; }
        public MetersAllocationEligibility Data { get; set; }
    }


    public class RequestDetails
    {
        public Vendor ProjectVendor { get; set; }
        public ProjectMeterType SelectedMeterType { get; set; }
        public MetersToAllocate metersToAllocate { get; set; }
    }
}
