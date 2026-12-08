using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IAdminService : IBaseApplicationService
    {
        DataTable GetUtility();
        Task<(DataTable UtilityMenus, int TotalRecords)> GetUtilityMenu(RangeRequest rangeRequest);
        Task<bool> Update_UtilityMenu_IsActivePermission(int menuId);
        Task<bool> Update_UtilityMenu_CanViewPermission(int menuId);
        Task<bool> Update_UtilityMenu_CanAddPermission(int menuId);
        Task<bool> Update_UtilityMenu_CanEditPermission(int menuId);
        Task<bool> Update_UtilityMenu_CanDeletePermission(int menuId);
        DataTable GetMenuList();
        bool GetMenuListById(int menuId);
        DataTable Get_NotAddedMenus_InUtility(int utilityId);
        DataTable Get_NotAddedMenus_InRoleMenuPermission(int utilityId);
        DataTable GetRolesList();
        DataTable GetUserListForDropdown();
        //Task<(List<UserData> Records, int TotalRecords)> GetUserList(RangeRequest rangeRequest);
        Task<(DataTable UserData, int TotalRecords)> GetUserList(RangeRequest rangeRequest);
        string AddUtility(string utilityCode, string utilityName);
        string AddRole(string roleCode, string roleName);
        string AddMenus(MenuRequsetDto model);
        bool UpdateUtility(int utilityID, string utilityCode, string utilityName);
        bool UpdateRole(int roleID, string roleCode, string roleName);
        string AddRoleMenuPermission(RoleUtilityMenuPermission model);
        bool UpdateMenus(MenuRequsetDto model);
        string AddUtilityMenu(UtilityMenuDto model);

        DataTable GetAllMenus();
        DataTable GetAllUtilityMenuList();
        DataTable GetAllRoleMenuPermissionList();
        DataTable GetALLMenuPermission();
        Task<StatusResponse> SyncUser();
        
        // Role Menu Permissions methods
        Task<(DataTable RoleMenuPermissions, int TotalRecords)> GetRoleMenuPermissions(RangeRequest rangeRequest);
        Task<bool> Update_RoleMenuPermission_IsActivePermission(int permissionId);
        Task<bool> Update_RoleMenuPermission_CanViewPermission(int permissionId);
        Task<bool> Update_RoleMenuPermission_CanAddPermission(int permissionId);
        Task<bool> Update_RoleMenuPermission_CanEditPermission(int permissionId);
        Task<bool> Update_RoleMenuPermission_CanDeletePermission(int permissionId);
       
        Task<bool> AssignRolesSmartUpdate(int userId, List<int> roleIdsToAdd, List<int> roleIdsToRemove);
        Task<List<object>> GetUserRoles(int userId);
        Task<UserRolesResponse> GetUserRolesByUsername(string userName);
    }
}
