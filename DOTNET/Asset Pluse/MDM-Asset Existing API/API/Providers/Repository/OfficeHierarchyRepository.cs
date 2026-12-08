using Dapper;
using Genus.IoT.DataPersistence;
using Providers.Repository.Interfaces;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Providers.Repository
{
    public class OfficeHierarchyRepository : BaseApplicationRepository, IOfficeHierarchyRepository
    {

        public OfficeHierarchyRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {
        }
        //Sandeep: for match the MD5 with database GenerateMD5Hash
        public int? GetOfficeHierarchy(string officeHierarchy, string separator)
        {
            int? identity = null;

            if (!string.IsNullOrWhiteSpace(officeHierarchy))
            {
                List<string> officeHierarchyLevels = officeHierarchy.Split(separator).ToList();
                string hashValue = string.Join("$", officeHierarchyLevels).ToLower().GenerateMD5Hash();
                identity = GetHierarchy(hashValue);
            }

            return identity;
        }
        /// <summary>
        /// Get Network Hierarchy id for given network levels
        /// </summary>
        /// <param name="netHierarchy"></param>
        /// <param name="separator"></param>
        /// <param name="ofclhrchy"></param>
        /// <returns></returns>
        public int? GetNetworkHierarchy(string netHierarchy, string separator, int? ofclhrchy)
        {
            int? identity = null;
            if (!string.IsNullOrWhiteSpace(netHierarchy))
            {
                using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
                {
                    var parameters = new DynamicParameters();

                    parameters.Add("@p_nethierarchy_levels", netHierarchy);
                    parameters.Add("@p_nethierarchy_separator", separator);
                    parameters.Add("@p_office_hierarchy_id", ofclhrchy);

                    identity = dataLibrary.CallFunctionForFirstOrDefault<int?>("public.get_network_hierarchy", parameters);
                }
            }
            return identity;
        }

        //Sandeep: for match the MD5 with database Lower(Hash) = Lower(@hashValue)
        private int? GetHierarchy(string hashValue)
        {
            int? fileIdentity = null;

            string query = @"SELECT Id FROM Hierarchy WHERE Lower(Hash) = Lower(@hashValue)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@hashValue", hashValue);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                int rowIdentity = Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters));

                if (rowIdentity > 0)
                {
                    fileIdentity = rowIdentity;
                }
            }

            return fileIdentity;
        }


        public bool? GetndwcodeHierarchy(string[] ndwcode, out string errorMessage)
        {
            bool rowIdentity = false;
            errorMessage = string.Empty;

            try
            {
                if (ndwcode.Length == 0 || ndwcode.All(string.IsNullOrEmpty) || string.Join("/", ndwcode) == "///")
                {
                    errorMessage = "Network hierarchy required";
                    return false;
                }
                if (ndwcode.Length > 0 && !string.IsNullOrEmpty(ndwcode[0]))
                {
                    string query = @"SELECT EXISTS (SELECT 1 FROM PUBLIC.SUBSTATION WHERE SUBSTATIONCODE = @SUBSTATIONCODE)";
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@SUBSTATIONCODE", ndwcode[0]);

                    using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
                    {
                        rowIdentity = Convert.ToBoolean(dataLibrary.ExecuteScalar(query, parameters));
                        if (!rowIdentity)
                        {
                            errorMessage = "Substation Code not found: " + ndwcode[0];
                            return false;
                        }
                    }
                }

                if (rowIdentity && ndwcode.Length > 1 && !string.IsNullOrEmpty(ndwcode[1]))
                {
                    rowIdentity = false;
                    string query = @"SELECT EXISTS (SELECT 1 FROM PUBLIC.FEEDERMASTER WHERE FEEDERCODE = @FEEDERCODE)";
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@FEEDERCODE", ndwcode[1]);

                    using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
                    {
                        rowIdentity = Convert.ToBoolean(dataLibrary.ExecuteScalar(query, parameters));
                        if (!rowIdentity)
                        {
                            errorMessage = "Feeder code not found: " + ndwcode[1];
                            return false;
                        }
                    }
                }

                if (rowIdentity && ndwcode.Length > 2 && !string.IsNullOrEmpty(ndwcode[2]))
                {
                    rowIdentity = false;
                    string query = @"SELECT EXISTS (SELECT 1 FROM PUBLIC.DTMASTER WHERE DTCODE = @DTCODE)";
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@DTCODE", ndwcode[2]);

                    using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
                    {
                        rowIdentity = Convert.ToBoolean(dataLibrary.ExecuteScalar(query, parameters));
                        if (!rowIdentity)
                        {
                            errorMessage = "DT code not found: " + ndwcode[2];
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                errorMessage = "An error occurred during the hierarchy validation: " + ex.Message;
                return false;
            }

            return rowIdentity;
        }





    }
}