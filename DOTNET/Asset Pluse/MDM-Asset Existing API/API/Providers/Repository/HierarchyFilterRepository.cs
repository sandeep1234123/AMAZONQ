using Genus.IoT.DataPersistence;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class HierarchyFilterRepository : BaseApplicationRepository, IHierarchyFilterRepository
    {

        private readonly ICommonRepository _commonRepository;
        public HierarchyFilterRepository(AssetStoreContext assetStoreContext, ICommonRepository commonRepository) : base(assetStoreContext)
        {
            _commonRepository=commonRepository;
        }
        public async Task<DataTable> GetAsmHeirarchyDefinition()
        {

            try

            {
                var query = @"select * from public.hierarchydefinition";
                ParameterCollection parameters = new ParameterCollection();
                DataTable dapdata = null;
                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    dapdata = dataLibrary.SQLGetDataTable(query, parameters);
                }
                return dapdata;

            }
            catch (Exception ex)
            {
                // Log the exception (if you have a logging mechanism)
                throw new Exception(ex.Message);
            }
        }
        public async Task<DataTable> GetAsmHeirarchyDetails(int id)
        {
            try
            {
                var query = "Select * from public.hierarchydetails where definitionid = (select distinct definitionid from public.hierarchydetails order by definitionid limit 1)";
                ParameterCollection parameters = new ParameterCollection();
                DataTable dapdata = null;
                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    dapdata = dataLibrary.SQLGetDataTable(query, parameters);
                }
                return dapdata;
            }
            catch (Exception ex) { throw new Exception(ex.Message.ToString()); }
        }

        public async Task<DataTable> GetAsmHierarchyDropdownData(int id)
        {
            try
            {
                var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

                List<int> officeHierarchyIds = result.hierarchyIds;
                //   string networkHierarchy = result.networkHierarchy;
                var query = "";
                ParameterCollection parameters = new ParameterCollection();
                if (officeHierarchyIds == null || officeHierarchyIds.Count == 0)
                {
                    query = @"select distinct id, l1,l2,l3,l4,l5,l6,l7,l8,l1_name,l2_name,l3_name,l4_name,l5_name,l6_name,l7_name,l8_name from public.""hierarchy"" h where h.definitionid = @definition_id ";                    
                    parameters.Add("@definition_id", id);
                    //parameters.Add("@officeHierarchyIds", officeHierarchyIds);
                }
                else
                {
                    query = @"select distinct id, l1,l2,l3,l4,l5,l6,l7,l8,l1_name,l2_name,l3_name,l4_name,l5_name,l6_name,l7_name,l8_name from public.""hierarchy"" h where h.definitionid = @definition_id and h.id = ANY (@officeHierarchyIds)";
                    parameters.Add("@definition_id", id);
                    parameters.Add("@officeHierarchyIds", officeHierarchyIds);
                }
                DataTable dapdata = null;
                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    dapdata = dataLibrary.SQLGetDataTable(query, parameters);
                }
                return dapdata;
            }
            catch (Exception ex) { throw new Exception(ex.Message.ToString()); }
        }
    }
}
