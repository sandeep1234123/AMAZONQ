using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.SqlServer.Server;
using OfficeOpenXml.Table.PivotTable;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence
{
    public class ReportsService : BaseApplicationService , IReportsService
    {

        private readonly IReportsRepository repository;
        public ReportsService(IReportsRepository repository, ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
            this.repository = repository;
        }

        //public DataSet GetDetails(Reports requestfilters)
        //{
        //    return repository.Get(requestfilters, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        //}
        //protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        //{
        //    return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        //}
        public DataTable getMasterDataReport(string offHierarchy, string phaseType, string todType, string meteringType, string reportType, string isSyncReq, string searchType, string serachText, bool download, string format, int page, int pagesize)
        {
            return repository.getMasterDataReport(offHierarchy, phaseType, todType, meteringType, reportType, isSyncReq, searchType, serachText, download, format, page, pagesize);
        }
    }
}