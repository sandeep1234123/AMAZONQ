using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IHierarchyFilterService : IBaseApplicationService
    {
        Task<DataTable> GetAsmHeirarchyDefinition();
        Task<DataTable> GetAsmHeirarchyDetails(int definition_id);
        Task<DataTable> GetAsmHierarchyDropdownData(int id);
    }
}
