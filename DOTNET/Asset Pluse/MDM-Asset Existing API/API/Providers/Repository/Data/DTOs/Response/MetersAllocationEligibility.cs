using Providers.Common.Data;
using System.Collections.Generic;

namespace Providers.Repository.Data.DTOs.Response
{
    public class MetersAllocationEligibility
    {
        public Dictionary<string, string> EligibleMeters { get; set; }
        //public List<EligibleMeters> EligibleMeters { get; set; }
        public List<string> IneligibleMeters { get; set; }
    }


    public class EligibleMeters
    {
        public string MeterNumber { get; set; }
        public string Status { get; set; }
    }
}