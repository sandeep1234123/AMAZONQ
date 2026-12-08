using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class Project
    {
        public Project()
        {
            ProjectVendors = new List<Vendor>();
            ProjectMeterTypes = new List<ProjectMeterType>();
        }

        public string ProjectName { get; set; }
        public string NickName { get; set; }
        public DateTime? PlannedStartDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? PlannedEndDate { get; set; }
        public DateTime? ActualEndDate { get; set; }
        public string Nature { get; set; }
        public UploadedFile Rfp { get; set; }
        public int TotalQuantity { get; set; }
        public List<Vendor> ProjectVendors { get; set; }
        public List<ProjectMeterType>? ProjectMeterTypes { get; set; }
        public List<ProjectModemType>? ProjectModemTypes { get; set; }

    }

    public class ProjectMeterType
    {
        public string ManufactureName { get; set; }
        public string Phase { get; set; }
        public string Wire { get; set; }
        public string CurrentRatingMin { get; set; }
        public string CurrentRatingMax { get; set; }
        public int Quantity { get; set; }
        public string CTWC { get; set; }
        public string CTRatio { get; set; }
        public string PTRatio { get; set; }
        public string VoltageRating { get; set; }
    }
    public class ProjectModemType
    {
        public string ManufactureName { get; set; }
        public string Type { get; set; }
        public int Quantity { get; set; }
        
    }
}
