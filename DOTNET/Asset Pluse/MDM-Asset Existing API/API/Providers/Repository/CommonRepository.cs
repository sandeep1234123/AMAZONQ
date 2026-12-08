using Genus.IoT.DataPersistence;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;


namespace Providers.Repository
{

    public class CommonRepository : BaseApplicationRepository, ICommonRepository
    {
        private readonly ILogger<CommonRepository> logger;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CommonRepository(AssetStoreContext assetStoreContext, ILogger<CommonRepository> logger, IHttpContextAccessor httpContextAccessor) : base(assetStoreContext)
        {
            this.logger = logger;
            _httpContextAccessor = httpContextAccessor;
            

        }

        public async Task<List<OnboardingData>> GetOnboardingDataAsync()
        {
            var sql = @"SELECT accountno AS AccountNo,
                               meternumber AS MeterNumber,
                               status,
                               source
                        FROM onboardingdata
                        WHERE status IN ('Received','Updated')";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstanceReadOnly())
            {
                // OPTION 1: Use DataTable (CURRENT SYSTEM COMPATIBLE)
                DataTable dt = await dataLibrary.SQLGetDataTableAsync(sql, null);

                return dt.AsEnumerable().Select(row => new OnboardingData
                {
                    AccountNo = row["AccountNo"]?.ToString(),
                    MeterNumber = row["MeterNumber"]?.ToString(),
                    Status = row["status"]?.ToString(),
                    Source = row["source"]?.ToString()
                }).ToList();
            }
        }

        public async Task<string> GetConsumerNoByMeterAsync(string meterNo)
        {
            var sql = @"SELECT consumno 
                        FROM meterinstallation 
                        WHERE mtrno = @meterNo";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstanceReadOnly())
            {
                var parameters = new ParameterCollection();
                parameters.Add("@meterNo", meterNo);

                DataTable dt = await dataLibrary.SQLGetDataTableAsync(sql, parameters);

                if (dt.Rows.Count == 0)
                    return null;

                return dt.Rows[0]["consumno"]?.ToString();
            }

            /*
            // OPTION 2 (if Dapper wrapper added)
            return await dataLibrary.QueryFirstOrDefaultAsync<string>(sql, new { meterNo });
            */
        }

        /// <summary>
        /// Gets hierarchy IDs accessible to the current user based on their official hierarchy.
        /// Step 1: Fetches official_hierarchy from user_has_hierarchies using UserId from session.
        /// Step 2: Uses the hierarchy value to query matching IDs from the hierarchy table.
        /// </summary>
        public (List<int> hierarchyIds, string networkHierarchy) GetOffAndNetworkHierarchyOfUser()
        {
            var hierarchyIds = new List<int>();

            var userId  = _httpContextAccessor.HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            //userId="e568b9e6-f66b-4aba-a73d-a50582c63823";

            if (string.IsNullOrWhiteSpace(userId))
            {
                logger.LogWarning("GetOfficialHierarchyOfUser: UserId not found.");
                return (hierarchyIds,null);
            }

            string officialHierarchy = null;
            string networkHierarchy = null;

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstanceReadOnly())
            {
                // Step 2: Get official_hierarchy for the user
                // we are commenting this part because the hierarchy filter is not working beacause of user_id as discussed with Badal, Kuldeep and Vinayak.
                string hierarchyQuery = @"
                    SELECT official_hierarchy , network_hierarchy
                    FROM public.user_has_hierarchies 
                    WHERE user_id = @userId  
                    ORDER BY id DESC 
                    LIMIT 1";

                ParameterCollection hierarchyParams = new ParameterCollection();
                hierarchyParams.Add("@userId", userId);

                DataTable hierarchyTable =  dataLibrary.SQLGetDataTable(hierarchyQuery, hierarchyParams);

                if (hierarchyTable == null || hierarchyTable.Rows.Count == 0)
                {
                    logger.LogWarning($"GetOfficialHierarchyOfUser: No hierarchy found for userId: {userId}");
                    return (hierarchyIds,null);
                }

                officialHierarchy = hierarchyTable.Rows[0]["official_hierarchy"]?.ToString();
                networkHierarchy = hierarchyTable.Rows[0]["network_hierarchy"]?.ToString();

            }

            if (string.IsNullOrWhiteSpace(officialHierarchy))
            {
                return (hierarchyIds,networkHierarchy);
            }

            // Step 3: Query hierarchy IDs using split_part on the official_hierarchy value
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstanceReadOnly())
            {
                string idQuery = @"
                    SELECT id
                    FROM public.hierarchy
                    WHERE (split_part(@officialHierarchy, '/', 1) = '' OR l1 LIKE split_part(@officialHierarchy, '/', 1))
                      AND (split_part(@officialHierarchy, '/', 2) = '' OR l2 LIKE split_part(@officialHierarchy, '/', 2))
                      AND (split_part(@officialHierarchy, '/', 3) = '' OR l3 LIKE split_part(@officialHierarchy, '/', 3))
                      AND (split_part(@officialHierarchy, '/', 4) = '' OR l4 LIKE split_part(@officialHierarchy, '/', 4))
                      AND (split_part(@officialHierarchy, '/', 5) = '' OR l5 LIKE split_part(@officialHierarchy, '/', 5))
                      AND (split_part(@officialHierarchy, '/', 6) = '' OR l6 LIKE split_part(@officialHierarchy, '/', 6))
                      AND (split_part(@officialHierarchy, '/', 7) = '' OR l7 LIKE split_part(@officialHierarchy, '/', 7))
                      AND (split_part(@officialHierarchy, '/', 8) = '' OR l8 LIKE split_part(@officialHierarchy, '/', 8))";

                ParameterCollection idParams = new ParameterCollection();
                idParams.Add("@officialHierarchy", officialHierarchy);

                DataTable idTable = dataLibrary.SQLGetDataTable(idQuery, idParams);

                if (idTable != null)
                {
                    foreach (DataRow row in idTable.Rows)
                    {
                        hierarchyIds.Add(Convert.ToInt32(row["id"]));
                    }
                }
            }
            //networkHierarchy="2000024122/2000025248/UCZR714962";
            return (hierarchyIds, networkHierarchy);
        }



    }
}
