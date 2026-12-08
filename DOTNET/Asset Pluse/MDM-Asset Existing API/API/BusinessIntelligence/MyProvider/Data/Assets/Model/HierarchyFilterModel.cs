using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.MyProvider.Data.Assets.Model
{
    public class HierarchyFilterModel
    {
        
    }
    public class response_body
    {
        public DashboardData dashboardData { get; set; }
        public IEnumerable<dynamic>? totalData { get; set; }
        public IEnumerable<dynamic> data { get; set; }
        public HttpStatusCode status { get; set; }
        public string message { get; set; }
        public string? tabledata { get; set; }
        public DataTable? gridData { get; set; }
        public int totalRecords { get; set; }
        public string? meterType { get; set; }

        public FileContentResult? file { get; set; }
        public ExcelFileParsingResult? FileParsingResult { get; set; }
        public dynamic matricsData { get; set; }

    }
    public class DashboardData
    {
        public dynamic hierarchySelection { get; set; }
        public dynamic matricCardsData { get; set; }
    }
    public class ExcelFileParsingResult
    {
        public int Updated { get; set; }
        public int New { get; set; }
        public int Skipped { get; set; }
        public int TotalRecord { get; set; }
        public string ErrorMessage { get; set; }
        public string SuccessMessage { get; set; }
    }
}
