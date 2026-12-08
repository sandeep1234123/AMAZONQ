using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.MyProvider
{
    public class HierarchyFilterService : BaseApplicationService, IHierarchyFilterService
    {
        private readonly IHierarchyFilterRepository repository;
        public HierarchyFilterService(IHierarchyFilterRepository repository, ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
            this.repository = repository;
        }
        public Task<DataTable> GetAsmHeirarchyDefinition()
        {
            return repository.GetAsmHeirarchyDefinition();
        }
        public Task<DataTable> GetAsmHeirarchyDetails(int definition_id)
        {
            return repository.GetAsmHeirarchyDetails(definition_id);
        }
        public Task<DataTable> GetAsmHierarchyDropdownData(int id)
        {
            return repository.GetAsmHierarchyDropdownData(id);
        }
    }
}
