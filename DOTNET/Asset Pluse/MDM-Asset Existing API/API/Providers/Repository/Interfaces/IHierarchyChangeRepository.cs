using Microsoft.AspNetCore.Mvc;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IHierarchyChangeRepository
    {
        //int SaveHierarchyChanges(HierarchyChangeRequest request);
        List<ChangeLogResponse> SaveHierarchyChanges(HierarchyChangeRequest request);
        List<ChangeLogResponse> HierarchyChangesSync(HierarchyChangeRequestSync request);
        //TODO:Added for MI Hierarchy
        void UpdateMeterHierarchy(string meterNumber, string newHierarchyCode);
        bool DoesMeterExist(string meterNumber);
        Task UpdateMeterHierarchyAsync(string meterNumber, string newCode);
        Task<bool> DoesMeterExistAsync(string meterNumber);
        Task<List<ChangeLogResponse>> SaveHierarchyChangesAsync(HierarchyChangeRequest request);
        Task UpdateMeterHierarchyAsyncV2(string meterNumber, string newCode, string newName);
        Task<List<ChangeLogResponse>> SaveHierarchyChangesAsyncV2(HierarchyChangeRequest request, bool hasNetAndOffcHierarchy);
        Task<bool> ValidateMeterLevelAsync(
   string meterNo,
   string[] levels);
        Task<IEnumerable<ChangeLogResponseModel>> SaveHierarchyChangesAsyncV3(HierarchyChangeRequestModel request, bool hasNetAndOffcHierarchy);
        Task<IEnumerable<ChangeLogResponseModel>> SaveHierarchyAssociateMeterChangesAsyncV3(HierarchyChangeRequestModel request);
    }
}
