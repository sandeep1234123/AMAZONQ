using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IAdminRepository
    {
        DataTable GetUtility();
        DataTable GetMenuList();
        bool GetMenuListById(int menuId);
        DataTable Get_NotAddedMenus_InUtility(int utilityId);
        Task<(DataTable, int)> GetUtilityMenu(RangeRequest rangeRequest);
        Task<bool> Update_UtilityMenu_IsActivePermission(int menuId);
        Task<bool> Update_UtilityMenu_CanViewPermission(int menuId);
        Task<bool> Update_UtilityMenu_CanAddPermission(int menuId);
        Task<bool> Update_UtilityMenu_CanEditPermission(int menuId);
        Task<bool> Update_UtilityMenu_CanDeletePermission(int menuId);
        //Task<(List<UserData>, int)> GetUserList(RangeRequest rangeRequest);
        Task<(DataTable, int)> GetUserList(RangeRequest rangeRequest);
        string AddUtility(string utilityCode, string utilityName);
        string AddRoleMenuPermission(RoleUtilityMenuPermission model);
        string AddMenu(MenuRequsetDto model);
        string AddRoles(string roleCode, string roleName);
        bool Updaterole(int roleID, string roleCode, string roleName);
        bool UpdateUtility(int utilityID, string utilityCode, string utilityName);

        bool UpdateMenus(MenuRequsetDto model);
        string AddUtilityMenu(UtilityMenuDto model);

        DataTable GetALLMenus();
        DataTable GetAllUtilityMenuList();
        DataTable GetAllRoleMenuPermissionList();
        DataTable GetALLMenuPermission();
        DataTable GetRolesList();
        DataTable GetUserListForDropdown();
        Task<StatusResponse> SyncUser();
        
        // Role Menu Permissions methods
        Task<(DataTable, int)> GetRoleMenuPermissions(RangeRequest rangeRequest);
        DataTable Get_NotAddedMenus_InRoleMenuPermission(int utilityId);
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