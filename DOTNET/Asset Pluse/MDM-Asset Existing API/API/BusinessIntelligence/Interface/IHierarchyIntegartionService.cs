using BusinessIntelligence.MyProvider.Data.Assets.Model;
using Microsoft.AspNetCore.Mvc;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IHierarchyIntegartionService:IBaseApplicationService
    {
        //int SaveHierarchyChangesAsync(HierarchyChangeRequest request);
        List<ChangeLogResponse> SaveHierarchyChanges(HierarchyChangeRequest request);
        List<ChangeLogResponse> HierarchyChangesSync(HierarchyChangeRequestSync request);
        Task<List<ChangeLogResponse>> SaveHierarchyChangesAsync(HierarchyChangeRequest request);
        Task<List<ChangeLogResponse>> SaveHierarchyChangesAsyncV2(HierarchyChangeRequest request);
        Task<IEnumerable<ChangeLogResponseModel>> SaveHierarchyChangesAsyncV3(HierarchyChangeRequestModel request);
    }
}
