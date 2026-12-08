using Genus.IoT.Essentials.DataStructures;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IReportsRepository
    {
        //DataSet Get(Reports requestfilters, int tenantID, int userID, bool isDebuggingEnabled = false);        
        //DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable getMasterDataReport(string offHierarchy, string phaseType, string todType, string meteringType, string reportType, string isSyncReq, string searchType, string serachText, bool download, string format, int page, int pagesize);
    }
}