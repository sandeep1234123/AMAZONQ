using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class AdminRepository : BaseApplicationRepository, IAdminRepository
    {
        public readonly KeyKlockStoreContext keyKlockStore;
        private readonly IConfiguration _configuration;

        public AdminRepository(AssetStoreContext assetStoreContext, KeyKlockStoreContext keyKlockStoreContext, IConfiguration configuration) : base(assetStoreContext)
        {
            keyKlockStore = keyKlockStoreContext;
            _configuration = configuration;
        }



        public DataTable GetUtility()
        {
            DataTable dataTable = null;

            string query = @"SELECT  id,utility_code, utility_name FROM utilities where is_active=true ";


            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["id"].ColumnName = "Utility Id";
                dataTable.Columns["utility_code"].ColumnName = "Utility Code";
                dataTable.Columns["utility_name"].ColumnName = "Utility Name";
            }

            return dataTable;
        }

        public DataTable GetMenuList()
        {
            DataTable dataTable = null;

            string query = @"SELECT  id, parent_id, title_key, path, ui_sref, icon, order_no, is_active, group_name FROM menus  Order BY order_no";


            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["id"].ColumnName = "id";
                dataTable.Columns["path"].ColumnName = "path";
                dataTable.Columns["title_key"].ColumnName = "title_key";
                dataTable.Columns["order_no"].ColumnName = "order_no";
                dataTable.Columns["is_Active"].ColumnName = "is_Active";
                dataTable.Columns["icon"].ColumnName = "icon";
                dataTable.Columns["group_name"].ColumnName = "group_name";
            }

            return dataTable;
        }
        public bool GetMenuListById(int menuId)
        {
            
            ParameterCollection parameters = new ParameterCollection();
            string whereClause = string.Empty;
            if (menuId > 0)
            {
                parameters.Add("@id", menuId);
            }
            string query = @"UPDATE menus SET is_active = NOT is_active WHERE id = @id";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                object result = dataLibrary.SQLExecuteNonQuery(query, parameters);

                return Convert.ToInt32(result) > 0;
            }

        }

        public DataTable Get_NotAddedMenus_InUtility(int utilityId)
        {
            DataTable dataTable = null;

            ParameterCollection parameters = new ParameterCollection();

            // Get UtilityId from appsettings.json
            //int utilityId = _configuration.GetValue<int>("SysConfiguration:UtilityId", 0);

            string whereClause = string.Empty;
            if (utilityId > 0)
            {
                whereClause = " WHERE utility_id = @UtilityId";
                parameters.Add("@UtilityId", utilityId);
            }


            string query = $"SELECT * FROM menus WHERE id NOT IN (SELECT menu_id FROM utility_menus {whereClause})";



            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["id"].ColumnName = "Id";
                dataTable.Columns["path"].ColumnName = "Path";
                dataTable.Columns["title_key"].ColumnName = "Title Key";
                dataTable.Columns["order_no"].ColumnName = "order_no";
                dataTable.Columns["is_Active"].ColumnName = "IsActive";
                dataTable.Columns["icon"].ColumnName = "Icon";
                dataTable.Columns["group_name"].ColumnName = "group_name";
            }

            return dataTable;
        }



        public DataTable Get_NotAddedMenus_InRoleMenuPermission(int utilityId)
        {
            DataTable dataTable = null;

            ParameterCollection parameters = new ParameterCollection();

            // Get UtilityId from appsettings.json
            //int utilityId = _configuration.GetValue<int>("SysConfiguration:UtilityId", 0);

            string whereClause = string.Empty;
            if (utilityId > 0)
            {
                whereClause = " WHERE utility_id = @UtilityId";
                parameters.Add("@UtilityId", utilityId);
            }


            string query = $"select * from menus where id in (select menu_id from utility_menus {whereClause} and is_active=true) and id not in (select menu_id from role_menu_permissions {whereClause} and role_id=1)";



            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["id"].ColumnName = "Id";
                dataTable.Columns["path"].ColumnName = "Path";
                dataTable.Columns["title_key"].ColumnName = "Title Key";
                dataTable.Columns["order_no"].ColumnName = "order_no";
                dataTable.Columns["is_Active"].ColumnName = "IsActive";
                dataTable.Columns["icon"].ColumnName = "Icon";
                dataTable.Columns["group_name"].ColumnName = "group_name";
            }

            return dataTable;
        }

        public DataTable GetRolesList()
        {
            DataTable dataTable = null;

            string query = @"SELECT  id,role_code, role_name FROM roles where is_active=true ";


            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["id"].ColumnName = "Role Id";
                dataTable.Columns["role_code"].ColumnName = "Role Code";
                dataTable.Columns["role_name"].ColumnName = "Role Name";
            }

            return dataTable;
        }


        public async Task<(DataTable, int)> GetUtilityMenu(RangeRequest rangeRequest)
        {
            DataTable dataTable = null;

            ParameterCollection parameters = new ParameterCollection();
            int totalRecords = 0;

            // Get UtilityId from appsettings.json
            int utilityId = _configuration.GetValue<int>("SysConfiguration:UtilityId", 0);

            string whereClause = string.Empty;
            if (utilityId > 0)
            {
                whereClause = " WHERE um.utility_id = @UtilityId";
                parameters.Add("@UtilityId", utilityId);
            }

            // 🔹 TOTAL COUNT (WITHOUT ExecuteScalar) - Include WHERE clause
            string countQuery = @"SELECT COUNT(1) AS total FROM utility_menus um" + whereClause;

            using (var dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                DataTable countDt = await dataLibrary.SQLGetDataTableAsync(countQuery, parameters);

                if (countDt.Rows.Count > 0)
                {
                    totalRecords = Convert.ToInt32(countDt.Rows[0]["total"]);
                }
            }


            string query = @"SELECT 
                                um.id,
                                u.utility_name,
                                m.title_key,
                                um.is_active, um.can_view,um.can_add,um.can_edit,um.can_delete
                            FROM utility_menus um
                            inner JOIN utilities u ON u.id = um.utility_id
                            inner JOIN menus m ON m.id = um.menu_id" + whereClause;

            query = PaginationQuery(query, "id", "asc", rangeRequest, parameters);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = await dataLibrary.SQLGetDataTableAsync(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["id"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["is_active"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["can_view"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["can_add"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["can_edit"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["can_delete"].ColumnMapping = MappingType.Hidden;

                dataTable.Columns["id"].ColumnName = "Id";
                dataTable.Columns["utility_name"].ColumnName = "Utility Name";
                dataTable.Columns["title_key"].ColumnName = "Menu Name";
                dataTable.Columns["is_active"].ColumnName = "Is Active";
                dataTable.Columns["can_view"].ColumnName = "Can View";
                dataTable.Columns["can_add"].ColumnName = "Can Add";
                dataTable.Columns["can_edit"].ColumnName = "Can Edit";
                dataTable.Columns["can_delete"].ColumnName = "Can Delete";


            }

            return (dataTable, totalRecords);
        }


        public DataTable GetAllUtilityMenuList()
        {
            DataTable dataTable = null;
            int utilityId = _configuration.GetValue<int>("SysConfiguration:UtilityId", 0);

            string query = $@"select m.*,um.can_view,um.can_add,um.can_edit,um.can_delete from utility_menus um inner join menus m on m.id=um.menu_id where um.utility_id={utilityId} and m.is_active = TRUE";


            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["path"].ColumnName = "Path";
                dataTable.Columns["title_key"].ColumnName = "Title Key";
                dataTable.Columns["order_no"].ColumnName = "order_no";
                dataTable.Columns["is_Active"].ColumnName = "IsActive";
                dataTable.Columns["icon"].ColumnName = "Icon";
                dataTable.Columns["ui_sref"].ColumnName = "ui_sref";
                dataTable.Columns["id"].ColumnName = "id";
                dataTable.Columns["group_name"].ColumnName = "group_name";
                dataTable.Columns["can_view"].ColumnName = "can_view";
                dataTable.Columns["can_add"].ColumnName = "can_add";
                dataTable.Columns["can_edit"].ColumnName = "can_edit";
                dataTable.Columns["can_delete"].ColumnName = "can_delete";
            }
            return dataTable;
        }

        public DataTable GetAllRoleMenuPermissionList()
        {
            DataTable dataTable = null;
            int utilityId = _configuration.GetValue<int>("SysConfiguration:UtilityId", 0);

            string query = $@"select m.*,rmp.can_view,rmp.can_add,rmp.can_edit,rmp.can_delete 
  from role_menu_permissions rmp inner join on menus m on m.id=rmp.menu_id
  where um.utility_id={utilityId} and rmp.role_id in (2,4)  m.is_active = TRUE and rmp.isactive=true";


            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["path"].ColumnName = "Path";
                dataTable.Columns["title_key"].ColumnName = "Title Key";
                dataTable.Columns["order_no"].ColumnName = "order_no";
                dataTable.Columns["is_Active"].ColumnName = "IsActive";
                dataTable.Columns["icon"].ColumnName = "Icon";
                dataTable.Columns["ui_sref"].ColumnName = "ui_sref";
                dataTable.Columns["id"].ColumnName = "id";
                dataTable.Columns["group_name"].ColumnName = "group_name";
                dataTable.Columns["can_view"].ColumnName = "can_view";
                dataTable.Columns["can_add"].ColumnName = "can_add";
                dataTable.Columns["can_edit"].ColumnName = "can_edit";
                dataTable.Columns["can_delete"].ColumnName = "can_delete";
            }
            return dataTable;
        }



        public async Task<bool> Update_UtilityMenu_IsActivePermission(int menuId)
        {
            bool result = false;
            if (menuId > 0)
            {
                string sqlQuery = @"UPDATE utility_menus SET is_active = NOT is_active where id=@menuId";

                ParameterCollection parameters = new ParameterCollection();

                parameters.Add("@menuId", menuId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }

            return result;
        }

        public async Task<bool> Update_UtilityMenu_CanViewPermission(int menuId)
        {
            bool result = false;
            if (menuId > 0)
            {
                string sqlQuery = @"UPDATE utility_menus SET can_view = NOT can_view where id=@menuId";

                ParameterCollection parameters = new ParameterCollection();

                parameters.Add("@menuId", menuId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }

            return result;
        }

        public async Task<bool> Update_UtilityMenu_CanAddPermission(int menuId)
        {
            bool result = false;
            if (menuId > 0)
            {
                string sqlQuery = @"UPDATE utility_menus SET can_add = NOT can_add where id=@menuId";

                ParameterCollection parameters = new ParameterCollection();

                parameters.Add("@menuId", menuId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }

            return result;
        }

        public async Task<bool> Update_UtilityMenu_CanEditPermission(int menuId)
        {
            bool result = false;
            if (menuId > 0)
            {
                string sqlQuery = @"UPDATE utility_menus SET can_edit = NOT can_edit where id=@menuId";

                ParameterCollection parameters = new ParameterCollection();

                parameters.Add("@menuId", menuId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }

            return result;
        }

        public async Task<bool> Update_UtilityMenu_CanDeletePermission(int menuId)
        {
            bool result = false;
            if (menuId > 0)
            {
                string sqlQuery = @"UPDATE utility_menus SET can_delete = NOT can_delete where id=@menuId";

                ParameterCollection parameters = new ParameterCollection();

                parameters.Add("@menuId", menuId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }

            return result;
        }
        public async Task<(DataTable, int)> GetUserList(RangeRequest rangeRequest)
        {
            //List<UserData> logs = new List<UserData>();
            string query = string.Empty;
            DataTable dataTable = null;
            ParameterCollection parameters = new ParameterCollection();

            int totalRecords = 0;

            // 🔹 TOTAL COUNT (WITHOUT ExecuteScalar) - Include WHERE clause
            string countQuery = @"SELECT COUNT(1) AS total FROM users WHERE is_deleted = false";

            using (var dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                DataTable countDt = await dataLibrary.SQLGetDataTableAsync(countQuery, parameters);

                if (countDt.Rows.Count > 0)
                {
                    totalRecords = Convert.ToInt32(countDt.Rows[0]["total"]);
                }
            }

            //query = @"SELECT id, first_name, user_name, email, is_active FROM users WHERE is_deleted = false";
            query = @"SELECT u.id,u.first_name,u.user_name,u.email,u.is_active,STRING_AGG(r.role_name, ', ' ORDER BY r.role_name) AS roles FROM users u 
            LEFT JOIN user_roles ur ON ur.user_id = u.id LEFT JOIN roles r ON r.id = ur.role_id
WHERE u.is_deleted = false
GROUP BY u.id,u.first_name,u.user_name,u.email,u.is_active";



            query = PaginationQuery(query, "id", "asc", rangeRequest, parameters);


            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                 dataTable = await dataLibrary.SQLGetDataTableAsync(query, parameters);
                //foreach (DataRow row in dataTable.Rows)
                //{
                //    logs.Add(new UserData
                //    {
                //        //Id = row.Field<int>("id"),
                //        FirstName = row.Field<string?>("first_name"),
                //        UserName = row.Field<string?>("user_name"),
                //        Email = row.Field<string?>("email"),
                //        IsActive = row.Field<bool>("is_active"),
                //        Role=row.Field<string>("roles")
                //    });
                //}
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["id"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["is_active"].ColumnMapping = MappingType.Hidden;

                dataTable.Columns["id"].ColumnName = "Id";
                dataTable.Columns["first_name"].ColumnName = "FirstName";
                dataTable.Columns["user_name"].ColumnName = "UserName";
                dataTable.Columns["email"].ColumnName = "Email";
                dataTable.Columns["roles"].ColumnName = "Role";



            }
            //return dataTable;

            return (dataTable, totalRecords);
        }


        public DataTable GetUserListForDropdown()
        {
            DataTable dataTable = null;

            string query = @"SELECT id, user_name FROM users WHERE is_deleted = false";


            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["id"].ColumnName = "Id";
                dataTable.Columns["user_name"].ColumnName = "User Name";
            }

            return dataTable;
        }



        public string AddMenu(MenuRequsetDto model)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO menus (parent_id, title_key,path,ui_sref,icon,order_no,is_active,group_name)
	                            VALUES(@ParentId, @TitleKey,@Path,@UiSref,@Icon,@OrderNo,@IsActive,@GroupName)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@Path", model.Path);
            parameters.Add("@UiSref", model.UiSref);
            parameters.Add("@GroupName", model.GroupName);
            parameters.Add("@TitleKey", model.TitleKey);
            parameters.Add("@ParentId", model.ParentId);
            parameters.Add("@Icon", model.Icon);
            parameters.Add("@OrderNo", model.OrderNo);
            parameters.Add("@IsActive", model.IsActive);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            return identity.ToString();
        }

        /// <summary>
        /// This method is used to add utility menu
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public string AddUtilityMenu(UtilityMenuDto model)
        {
            int rowsInserted = 0;
            string sqlQuery = @"
        INSERT INTO utility_menus (utility_id, menu_id, is_active)
        VALUES (@UtilityId, @MenuId, @IsActive)
        ON CONFLICT (utility_id, menu_id) DO NOTHING";

            // Split comma-separated menu ids
            var menuIds = model.MenuIds.Split(',')
                                       .Select(x => x.Trim())
                                       .Where(x => !string.IsNullOrEmpty(x));


            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                foreach (var menuId in menuIds)
                {
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@UtilityId", model.UtilityId);
                    parameters.Add("@MenuId", Convert.ToInt32(menuId));
                    parameters.Add("@IsActive", model.IsActive);

                    //dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
                    int affected = (int)dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                    rowsInserted += affected;
                }
            }

            return rowsInserted.ToString();
        }


        public string AddRoles(string roleCode, string roleName)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO roles (role_code, role_name)
	                            VALUES(@role_code, @role_name)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@role_code", roleCode);
            parameters.Add("@role_name", roleName);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            return identity.ToString();
        }



        public string AddUtility(string utilityCode, string utilityName)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO utilities (utility_code, utility_name)
	                            VALUES(@utility_code, @utility_name)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@utility_code", utilityCode);
            parameters.Add("@utility_name", utilityName);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            return identity.ToString();
        }


        public bool Updaterole(int roleID, string roleCode, string roleName)
        {
            bool result = false;
            string pvquery = string.Empty;

            if (roleID > 0)
            {
                string sqlQuery = @"UPDATE roles SET role_code = @role_code, role_name = @role_name where id=@roleID";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@role_code", roleCode);
                parameters.Add("@role_name", roleName);
                parameters.Add("@roleID", roleID);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    if (!string.IsNullOrWhiteSpace(pvquery))
                    {
                        result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(pvquery, parameters, false));
                    }

                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }

            return result;
        }

        public bool UpdateUtility(int utilityID, string utilityCode, string utilityName)
        {
            bool result = false;
            string pvquery = string.Empty;

            if (utilityID > 0)
            {
                string sqlQuery = @"UPDATE utilities 
                                    SET utility_code = @utility_code, 
                                        utility_name = @utility_name where id=@utilityID";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@utility_code", utilityCode);
                parameters.Add("@utility_name", utilityName);
                parameters.Add("@utilityID", utilityID);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    if (!string.IsNullOrWhiteSpace(pvquery))
                    {
                        result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(pvquery, parameters, false));
                    }

                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }

            return result;
        }

        public bool UpdateMenus(MenuRequsetDto model)
        {
            bool result = false;
            string pvquery = string.Empty;

            if (model.Id > 0)
            {
                string sqlQuery = @"
                    UPDATE menus
                    SET
                        title_key = @TitleKey,
                        path = @Path,
                        ui_sref = @UiSref,
                        icon = @Icon,
                        order_no = @OrderNo,
                        is_active = @IsActive,
                        group_name = @GroupName
                        WHERE id = @Id  
                ";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@Id", model.Id);
                parameters.Add("@Path", model.Path);
                parameters.Add("@UiSref", model.UiSref);
                parameters.Add("@GroupName", model.GroupName);
                parameters.Add("@TitleKey", model.TitleKey);
                parameters.Add("@ParentId", model.ParentId);
                parameters.Add("@Icon", model.Icon);
                parameters.Add("@OrderNo", model.OrderNo);
                parameters.Add("@IsActive", model.IsActive);
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    if (!string.IsNullOrWhiteSpace(pvquery))
                    {
                        result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(pvquery, parameters, false));
                    }

                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }

            return result;
        }


        public DataTable GetALLMenus()
        {
            DataTable dataTable = null;

            string query = @"SELECT 
    m.*,
    rmp.can_view,
    rmp.can_add,
    rmp.can_edit,
    rmp.can_delete,
    rmp.role_id,
    rmp.utility_id,
rmp.menu_id
FROM menus m
JOIN utility_menus um 
    ON um.menu_id = m.id
JOIN role_menu_permissions rmp 
    ON rmp.menu_id = m.id
WHERE um.utility_id = 2
  AND rmp.utility_id = 2
  AND rmp.role_id = 2
  AND  m.is_active = TRUE
  AND rmp.can_view = true;
                ";


            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["path"].ColumnName = "Path";
                dataTable.Columns["title_key"].ColumnName = "Title Key";
                dataTable.Columns["order_no"].ColumnName = "order_no";
                dataTable.Columns["is_Active"].ColumnName = "IsActive";
                dataTable.Columns["icon"].ColumnName = "Icon";
                dataTable.Columns["group_name"].ColumnName = "group_name";
                dataTable.Columns["can_view"].ColumnName = "can_view";
                dataTable.Columns["can_add"].ColumnName = "can_add";
                dataTable.Columns["can_edit"].ColumnName = "can_edit";
                dataTable.Columns["can_delete"].ColumnName = "can_delete";
            }
            return dataTable;
        }

        public DataTable GetALLMenuPermission()
        {
            DataTable dataTable = null;

            string query = @"SELECT 
    m.path,
	m.title_key,
	m.order_no,
	m.is_Active,
	m.icon,
	m.group_name,
    m.ui_sref,
    rmp.id,
    rmp.role_id,
    rmp.utility_id,
    rmp.menu_id,
    rmp.can_view,
    rmp.can_add,
    rmp.can_edit,
    rmp.can_delete
FROM menus m
JOIN role_menu_permissions rmp 
    ON rmp.menu_id = m.id
WHERE rmp.utility_id = 2
  AND rmp.role_id = 2
  AND m.is_active = TRUE;
                ";


            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["path"].ColumnName = "Path";
                dataTable.Columns["title_key"].ColumnName = "Title Key";
                dataTable.Columns["order_no"].ColumnName = "order_no";
                dataTable.Columns["is_Active"].ColumnName = "IsActive";
                dataTable.Columns["icon"].ColumnName = "Icon";
                dataTable.Columns["ui_sref"].ColumnName = "ui_sref";
                dataTable.Columns["id"].ColumnName = "id";
                dataTable.Columns["role_id"].ColumnName = "role_id";
                dataTable.Columns["utility_id"].ColumnName = "utility_id";
                dataTable.Columns["menu_id"].ColumnName = "menu_id";
                dataTable.Columns["group_name"].ColumnName = "group_name";
                dataTable.Columns["can_view"].ColumnName = "can_view";
                dataTable.Columns["can_add"].ColumnName = "can_add";
                dataTable.Columns["can_edit"].ColumnName = "can_edit";
                dataTable.Columns["can_delete"].ColumnName = "can_delete";
            }
            return dataTable;
        }


        public string AddRoleMenuPermission(RoleUtilityMenuPermission model)
        {
            int identity;

            string sqlQuery = @"
    INSERT INTO role_menu_permissions
    (
        role_id,
        utility_id,
        menu_id,
        can_view,
        can_add,
        can_edit,
        can_delete
    )
    VALUES
    (
        @role_id,
        @utility_id,
        @menu_id,
        @can_view,
        @can_add,
        @can_edit,
        @can_delete
    )
    ON CONFLICT (role_id, utility_id, menu_id)
    DO NOTHING
    ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@role_id", model.RoleId);
            parameters.Add("@utility_id", model.UtilityId);
            parameters.Add("@menu_id", model.MenuId);
            parameters.Add("@can_view", model.CanView);
            parameters.Add("@can_add", model.CanAdd);
            parameters.Add("@can_edit", model.CanEdit);
            parameters.Add("@can_delete", model.CanDelete);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true)
                );
            }

            return identity.ToString();
        }

        public string DeleteRoleMenuPermission(int Id)
        {
            string sql = @"
        DELETE FROM role_menu_permissions
        WHERE id = @RoleId
          ";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@id", Id);


                int affected = (int)dataLibrary.SQLExecuteNonQuery(sql, parameters, false);
                return affected.ToString();
            }
        }

        public async Task<StatusResponse> SyncUser()
        {
            StatusResponse result = new StatusResponse();
            try
            {
                List<KeycloakUser> identityUsers = new();
                DataTable table;

                var query = @"SELECT 
                                u.id AS user_id,
                                u.username AS user_name,
                                u.email,
                                STRING_AGG(g.id::text, ',') AS group_id,
                                STRING_AGG(g.name, ',') AS group_name,
                                u.first_name,
                                u.last_name,
                                u.enabled,
                                u.email_verified,
                                to_timestamp(u.created_timestamp / 1000.0) as created_date,
                                CASE 
                                    WHEN EXISTS (
                                        SELECT 1 
                                        FROM public.credential c 
                                        WHERE c.user_id = u.id 
                                          AND c.type = 'otp'
                                    ) THEN true
                                    ELSE false
                                END AS totp_enabled
                            FROM 
                                public.user_entity u
                            LEFT JOIN 
                                public.user_group_membership ug ON ug.user_id = u.id
                            LEFT JOIN 
                                public.keycloak_group g ON g.id = ug.group_id
                            LEFT JOIN 
                                public.realm r ON r.id = u.realm_id
                            WHERE 
                                r.name = 'genuspower'
                            GROUP BY 
                                u.id, u.username, u.email, u.first_name, u.last_name, u.enabled, u.email_verified, u.created_timestamp
                            ORDER BY 
                                u.id;";
                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceForKeyKlockSync(keyKlockStore.ConnectionString))
                {
                    table = await Task.Run(() => dataLibrary.SQLGetDataTable(query, null));
                }

                identityUsers = table.AsEnumerable().Select(row => new KeycloakUser
                {
                    user_id = row.Field<string>("user_id"),
                    user_name = row.Field<string>("user_name"),
                    email = row.Field<string>("email"),
                    group_id = row.Field<string>("group_id"),
                    group_name = row.Field<string>("group_name"),
                    first_name = row.Field<string>("first_name"),
                    last_name = row.Field<string>("last_name"),
                    enabled = row.Field<bool>("enabled"),
                    email_verified = row.Field<bool>("email_verified"),
                    created_date = (DateTime)row.Field<DateTime?>("created_date"),
                    totp_enabled = row.Field<bool>("totp_enabled")
                }).ToList();


                var mdmUserList = GetExistingUser();

                var mdmUserIdSet = mdmUserList.Select(u => u.user_id).ToHashSet();
                var identityUserIdSet = identityUsers.Select(u => u.user_id).ToHashSet();

                var newUsers = identityUsers.Where(u => !mdmUserIdSet.Contains(u.user_id)).ToList();

                var deletedUsers = mdmUserList.Where(u => !identityUserIdSet.Contains(u.user_id)).ToList();

                var existingUsers = mdmUserList.Where(u => identityUserIdSet.Contains(u.user_id)).ToList();

                if (newUsers.Count() > 0)
                {
                    foreach (var newUser in newUsers)
                    {
                        var usr = new User();

                        usr.user_id = newUser.user_id;
                        usr.user_name = newUser.user_name.Trim();
                        usr.email = newUser.email;
                        usr.group_name = newUser.group_name;
                        usr.group_id = newUser.group_id;
                        usr.first_name = newUser.first_name;
                        usr.last_name = newUser.last_name;
                        usr.is_active = newUser.enabled;
                        usr.email_verified = newUser.email_verified;
                        usr.created_date = newUser.created_date;
                        usr.roles = null;
                        usr.audience = null;
                        usr.user_claims = null;
                        usr.priority_level = 0;
                        usr.first_login = null;
                        usr.last_login = null;
                        usr.session_logout_time = null;
                        usr.session_state = null;
                        usr.session_id = null;
                        usr.totp_enabled = newUser.totp_enabled;
                        AddUser(usr);
                    }
                }
                if (deletedUsers.Count() > 0)
                {
                    foreach (var user in deletedUsers)
                    {
                        user.updated_date = DateTime.Now;
                        user.updated_by = "Keycloak";
                        user.is_deleted = true;
                        user.remarks = "User Deleted from keycloak.";
                        SoftDeleteUser(user.user_id);
                    }
                }
                if (existingUsers.Count() > 0)
                {
                    var updatedUserCount = 0;
                    foreach (var user in existingUsers)
                    {
                        var idUser = identityUsers.Where(i => i.user_id == user.user_id).FirstOrDefault();
                        bool updated = false;
                        if (user.created_date != idUser.created_date)
                        {
                            user.created_date = idUser.created_date;
                            updated = true;
                        }
                        if (user.user_name.Trim() != idUser.user_name.Trim())
                        {
                            user.user_name = idUser.user_name.Trim();
                            updated = true;
                        }
                        if (!string.IsNullOrWhiteSpace(idUser.email) && user.email.Trim() != idUser.email?.Trim())
                        {
                            user.email = idUser.email.Trim();
                            updated = true;
                        }
                        if (!string.IsNullOrWhiteSpace(idUser.first_name) && user.first_name != idUser.first_name)
                        {
                            user.first_name = idUser.first_name;
                            updated = true;
                        }
                        if (!string.IsNullOrWhiteSpace(idUser.last_name) && user.last_name != idUser.last_name)
                        {
                            user.last_name = idUser.last_name;
                            updated = true;
                        }
                        if (user.is_active != idUser.enabled)
                        {
                            user.is_active = idUser.enabled;
                            updated = true;
                        }
                        if (user.email_verified != idUser.email_verified)
                        {
                            user.email_verified = idUser.email_verified;
                            updated = true;
                        }
                        if (!string.IsNullOrWhiteSpace(idUser.group_id) && user.group_id != idUser.group_id || user.group_name != idUser.group_name)
                        {
                            user.group_id = idUser.group_id;
                            user.group_name = idUser.group_name;
                            updated = true;
                        }
                        if (user.totp_enabled != idUser.totp_enabled)
                        {
                            user.totp_enabled = idUser.totp_enabled;
                            updated = true;
                        }
                        if (updated)
                        {
                            updatedUserCount += 1;
                            user.updated_date = DateTime.Now;
                            user.updated_by = "Keycloak";
                            UpdateUser(user);
                        }
                    }
                }
                result.status = HttpStatusCode.OK;
                result.message = "User Synced successfully";
            }
            catch (Exception)
            {
                result.status = HttpStatusCode.BadRequest;
                result.message = "An error occurred during sync.";
            }

            return result;
        }

        public List<User> GetExistingUser()
        {
            const string query = @"
        SELECT id, user_id, roles, audience, user_name, user_claims, email, first_login, last_login,
               session_logout_time, session_state, session_id, priority_level, group_name, group_id,
               first_name, last_name, is_active, email_verified, is_deleted, remarks, totp_enabled,
               login_password, config_password, config_pin
        FROM users
        WHERE is_deleted = false;";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                DataTable table = dataLibrary.SQLGetDataTable(query, null);

                return table.AsEnumerable().Select(row => new User
                {
                    id = row.Field<long>("id"),
                    user_id = row.Field<string>("user_id"),
                    roles = row.Field<string>("roles"),
                    audience = row.Field<string>("audience"),
                    user_name = row.Field<string>("user_name"),
                    user_claims = row.Field<string>("user_claims"),
                    email = row.Field<string>("email"),
                    first_login = row.Field<DateTime?>("first_login"),
                    last_login = row.Field<DateTime?>("last_login"),
                    session_logout_time = row.Field<DateTime?>("session_logout_time"),
                    session_state = row.Field<string>("session_state"),
                    session_id = row.Field<string>("session_id"),
                    priority_level = row.Field<int?>("priority_level"),
                    group_name = row.Field<string>("group_name"),
                    group_id = row.Field<string>("group_id"),
                    first_name = row.Field<string>("first_name"),
                    last_name = row.Field<string>("last_name"),
                    is_active = row.Field<bool>("is_active"),
                    email_verified = row.Field<bool>("email_verified"),
                    is_deleted = row.Field<bool>("is_deleted"),
                    remarks = row.Field<string>("remarks"),
                    totp_enabled = row.Field<bool>("totp_enabled"),
                    login_password = row.Field<string>("login_password"),
                    config_password = row.Field<string>("config_password"),
                    config_pin = row.Field<string>("config_pin")
                }).ToList();
            }
        }

        private void AddUser(User user)
        {
            const string sql = @"
        INSERT INTO users
        (
            user_id,
            user_name,
            email,
            group_id,
            group_name,
            first_name,
            last_name,
            is_active,
            email_verified,
            created_date,
            priority_level,
            totp_enabled,
            is_deleted
        )
        VALUES
        (
            @user_id,
            @user_name,
            @email,
            @group_id,
            @group_name,
            @first_name,
            @last_name,
            @is_active,
            @email_verified,
            @created_date,
            @priority_level,
            @totp_enabled,
            false
        );
    ";

            ParameterCollection p = new ParameterCollection();
            p.Add("@user_id", user.user_id);
            p.Add("@user_name", user.user_name);
            p.Add("@email", user.email);
            p.Add("@group_id", user.group_id);
            p.Add("@group_name", user.group_name);
            p.Add("@first_name", user.first_name);
            p.Add("@last_name", user.last_name);
            p.Add("@is_active", user.is_active);
            p.Add("@email_verified", user.email_verified);
            p.Add("@created_date", user.created_date);
            p.Add("@priority_level", user.priority_level);
            p.Add("@totp_enabled", user.totp_enabled);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sql, p, false);
            }
        }


        private void UpdateUser(User user)
        {
            const string sql = @"
        UPDATE users
        SET
            user_name = @user_name,
            email = @email,
            group_id = @group_id,
            group_name = @group_name,
            first_name = @first_name,
            last_name = @last_name,
            is_active = @is_active,
            email_verified = @email_verified,
            totp_enabled = @totp_enabled,
            updated_date = @updated_date,
            updated_by = @updated_by
        WHERE user_id = @user_id;
    ";

            ParameterCollection p = new ParameterCollection();
            p.Add("@user_id", user.user_id);
            p.Add("@user_name", user.user_name);
            p.Add("@email", user.email);
            p.Add("@group_id", user.group_id);
            p.Add("@group_name", user.group_name);
            p.Add("@first_name", user.first_name);
            p.Add("@last_name", user.last_name);
            p.Add("@is_active", user.is_active);
            p.Add("@email_verified", user.email_verified);
            p.Add("@totp_enabled", user.totp_enabled);
            p.Add("@updated_date", user.updated_date);
            p.Add("@updated_by", user.updated_by);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sql, p, false);
            }
        }


        private void SoftDeleteUser(string userId)
        {
            const string sql = @"
        UPDATE users
        SET
            is_deleted = true,
            remarks = 'User Deleted from keycloak',
            updated_date = @updated_date,
            updated_by = 'Keycloak'
        WHERE user_id = @user_id;
    ";

            ParameterCollection p = new ParameterCollection();
            p.Add("@user_id", userId);
            p.Add("@updated_date", DateTime.Now);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sql, p, false);
            }
        }

        #region Role Menu Permissions

        public async Task<(DataTable, int)> GetRoleMenuPermissions(RangeRequest rangeRequest)
        {
            DataTable dataTable = null;
            ParameterCollection parameters = new ParameterCollection();
            int totalRecords = 0;

            // Get UtilityId from appsettings.json
            int utilityId = _configuration.GetValue<int>("SysConfiguration:UtilityId", 0);

            string whereClause = string.Empty;
            if (utilityId > 0)
            {
                whereClause = " WHERE rmp.utility_id = @UtilityId";
                parameters.Add("@UtilityId", utilityId);
            }

            // Total count query
            string countQuery = @"SELECT COUNT(1) AS total FROM role_menu_permissions rmp" + whereClause;

            using (var dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                DataTable countDt = await dataLibrary.SQLGetDataTableAsync(countQuery, parameters);
                if (countDt.Rows.Count > 0)
                {
                    totalRecords = Convert.ToInt32(countDt.Rows[0]["total"]);
                }
            }

            string query = @"SELECT 
                                rmp.id,
                                r.role_name,
                                u.utility_name,
                                m.title_key,
                                rmp.is_active, 
                                rmp.can_view,
                                rmp.can_add,
                                rmp.can_edit,
                                rmp.can_delete
                            FROM role_menu_permissions rmp
                            LEFT JOIN roles r ON r.id = rmp.role_id
                            LEFT JOIN utilities u ON u.id = rmp.utility_id
                            LEFT JOIN menus m ON m.id = rmp.menu_id" + whereClause;

            query = PaginationQuery(query, "rmp.id", "asc", rangeRequest, parameters);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = await dataLibrary.SQLGetDataTableAsync(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["id"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["is_active"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["can_view"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["can_add"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["can_edit"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["can_delete"].ColumnMapping = MappingType.Hidden;

                dataTable.Columns["id"].ColumnName = "Id";
                dataTable.Columns["role_name"].ColumnName = "Role Name";
                dataTable.Columns["utility_name"].ColumnName = "Utility Name";
                dataTable.Columns["title_key"].ColumnName = "Menu Name";
                dataTable.Columns["is_active"].ColumnName = "Is Active";
                dataTable.Columns["can_view"].ColumnName = "Can View";
                dataTable.Columns["can_add"].ColumnName = "Can Add";
                dataTable.Columns["can_edit"].ColumnName = "Can Edit";
                dataTable.Columns["can_delete"].ColumnName = "Can Delete";
            }

            return (dataTable, totalRecords);
        }

        public async Task<bool> Update_RoleMenuPermission_IsActivePermission(int permissionId)
        {
            bool result = false;
            if (permissionId > 0)
            {
                string sqlQuery = @"UPDATE role_menu_permissions SET is_active = NOT is_active WHERE id = @permissionId";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@permissionId", permissionId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }
            return result;
        }

        public async Task<bool> Update_RoleMenuPermission_CanViewPermission(int permissionId)
        {
            bool result = false;
            if (permissionId > 0)
            {
                string sqlQuery = @"UPDATE role_menu_permissions SET can_view = NOT can_view WHERE id = @permissionId";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@permissionId", permissionId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }
            return result;
        }

        public async Task<bool> Update_RoleMenuPermission_CanAddPermission(int permissionId)
        {
            bool result = false;
            if (permissionId > 0)
            {
                string sqlQuery = @"UPDATE role_menu_permissions SET can_add = NOT can_add WHERE id = @permissionId";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@permissionId", permissionId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }
            return result;
        }

        public async Task<bool> Update_RoleMenuPermission_CanEditPermission(int permissionId)
        {
            bool result = false;
            if (permissionId > 0)
            {
                string sqlQuery = @"UPDATE role_menu_permissions SET can_edit = NOT can_edit WHERE id = @permissionId";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@permissionId", permissionId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }
            return result;
        }

        public async Task<bool> Update_RoleMenuPermission_CanDeletePermission(int permissionId)
        {
            bool result = false;
            if (permissionId > 0)
            {
                string sqlQuery = @"UPDATE role_menu_permissions SET can_delete = NOT can_delete WHERE id = @permissionId";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@permissionId", permissionId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }
            return result;
        }


        public async Task<bool> AssignRolesSmartUpdate(int userId, List<int> roleIdsToAdd, List<int> roleIdsToRemove)
        {
            bool result = false;
            if (userId > 0)
            {
                try
                {
                    using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                    {

                        try
                        {
                            // Delete only the roles that were removed
                            if (roleIdsToRemove != null && roleIdsToRemove.Count > 0)
                            {
                                foreach (int roleId in roleIdsToRemove)
                                {
                                    string deleteQuery = @"DELETE FROM user_roles WHERE user_id = @userId AND role_id = @roleId";
                                    ParameterCollection deleteParams = new ParameterCollection();
                                    deleteParams.Add("@userId", userId);
                                    deleteParams.Add("@roleId", roleId);
                                    dataLibrary.SQLExecuteNonQuery(deleteQuery, deleteParams, false);
                                }
                            }

                            // Insert only new roles (skip if already exists)
                            if (roleIdsToAdd != null && roleIdsToAdd.Count > 0)
                            {
                                foreach (int roleId in roleIdsToAdd)
                                {
                                    string insertQuery = @"
                                        INSERT INTO user_roles (user_id, role_id, created_at, updated_at, is_deleted)
                                        SELECT @userId, @roleId, NOW(), NOW(), false
                                        WHERE NOT EXISTS (
                                            SELECT 1 FROM user_roles 
                                            WHERE user_id = @userId AND role_id = @roleId
                                        )";

                                    ParameterCollection insertParams = new ParameterCollection();
                                    insertParams.Add("@userId", userId);
                                    insertParams.Add("@roleId", roleId);

                                    dataLibrary.SQLExecuteNonQuery(insertQuery, insertParams, false);
                                }
                            }

                            result = true;
                        }
                        catch (Exception)
                        {
                            // Rollback on error
                            throw;
                        }
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception($"Error updating user roles: {ex.Message}", ex);
                }
            }
            return result;
        }

        public async Task<List<object>> GetUserRoles(int userId)
        {
            List<object> userRoles = new List<object>();
            if (userId > 0)
            {
                string query = @"
                    SELECT ur.id, ur.user_id, ur.role_id, r.role_name, r.role_code
                    FROM user_roles ur
                    INNER JOIN roles r ON ur.role_id = r.id
                    WHERE ur.user_id = @userId AND ur.is_deleted = false";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@userId", userId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    DataTable dataTable = await dataLibrary.SQLGetDataTableAsync(query, parameters);
                    foreach (DataRow row in dataTable.Rows)
                    {
                        userRoles.Add(new
                        {
                            Id = row.Field<int>("id"),
                            UserId = row.Field<int>("user_id"),
                            RoleId = row.Field<int>("role_id"),
                            RoleName = row.Field<string>("role_name"),
                            RoleCode = row.Field<string>("role_code")
                        });
                    }
                }
            }
            return userRoles;
        }

        public async Task<UserRolesResponse> GetUserRolesByUsername(string userName)
        {
            UserRolesResponse response = new UserRolesResponse
            {
                UserName = userName,
                UserExists = false,
                RoleIds = new List<int>()
            };

            if (string.IsNullOrWhiteSpace(userName))
            {
                return response;
            }

            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    // Step 1: Get user by username
                    string userQuery = @"
                        SELECT id 
                        FROM users 
                        WHERE user_name = @userName";

                    ParameterCollection userParams = new ParameterCollection();
                    userParams.Add("@userName", userName);

                    DataTable userTable = await dataLibrary.SQLGetDataTableAsync(userQuery, userParams);

                    // Check if user exists
                    if (userTable == null || userTable.Rows.Count == 0)
                    {
                        return response;
                    }

                    // User exists
                    response.UserExists = true;
                    long userId = userTable.Rows[0].Field<long>("id");

                    // Step 2: Get role IDs for the user
                    string rolesQuery = @"
                        SELECT DISTINCT role_id 
                        FROM user_roles 
                        WHERE user_id = @userId AND is_deleted = false
                        ORDER BY role_id";

                    ParameterCollection rolesParams = new ParameterCollection();
                    rolesParams.Add("@userId", userId);

                    DataTable rolesTable = await dataLibrary.SQLGetDataTableAsync(rolesQuery, rolesParams);

                    // Extract role IDs
                    if (rolesTable != null && rolesTable.Rows.Count > 0)
                    {
                        foreach (DataRow row in rolesTable.Rows)
                        {
                            response.RoleIds.Add(row.Field<int>("role_id"));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving user roles by username: {ex.Message}", ex);
            }

            return response;
        }

        #endregion
    }
}