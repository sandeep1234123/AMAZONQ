using Genus.IoT.Essentials.Web.Views;
using Providers.Common.Data;
using System.Collections.Generic;
using System.Data;
using System;

namespace BusinessIntelligence.MyProvider.Data
{
    public class ProjectView : View
    {
        public string ProjectName { get; set; }
        public string NickName { get; set; }
        public DateTime? PlannedStartDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualEndDate { get; set; }
        public string Nature { get; set; }
        public string Rfp { get; set; }
        public int? TotalQuantity { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DataTable ProjectVendor { get; set; }
        public DataTable ProjectMeterType { get; set; }
    }
}
