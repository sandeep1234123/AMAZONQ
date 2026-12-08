using Genus.IoT.Essentials.DataStructures;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing.Printing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IReportsService : IBaseApplicationService
    {
        //DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired);
        DataTable getMasterDataReport(string offHierarchy, string phaseType, string todType, string meteringType, string reportType , string isSyncReq, string searchType, string serachText, bool download, string format, int page, int pagesize);
        
    }
}
