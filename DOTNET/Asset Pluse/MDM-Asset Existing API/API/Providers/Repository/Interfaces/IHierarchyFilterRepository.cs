using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IHierarchyFilterRepository
    {
        Task<DataTable> GetAsmHeirarchyDefinition();
        Task<DataTable> GetAsmHeirarchyDetails(int definition_id);
        Task<DataTable> GetAsmHierarchyDropdownData(int id);
    }
}
