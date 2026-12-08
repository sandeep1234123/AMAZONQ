using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace BusinessIntelligence
{
    public class AdminService : BaseApplicationService, IAdminService
    {
        private readonly IAdminRepository repository;

        public AdminService(IAdminRepository adminRepository, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            repository = adminRepository;
        }

        #region Get


        public DataTable GetUtility()
        {
            return repository.GetUtility();
        }
        public DataTable GetMenuList()
        {
            return repository.GetMenuList();
        }
        public bool GetMenuListById(int menuId)
        {
            return repository.GetMenuListById(menuId);
        }

        public DataTable Get_NotAddedMenus_InUtility(int utilityId)
        {
            return repository.Get_NotAddedMenus_InUtility(utilityId);
        }


        public DataTable Get_NotAddedMenus_InRoleMenuPermission(int utilityId)
        {
            return repository.Get_NotAddedMenus_InRoleMenuPermission(utilityId);
        }
        public DataTable GetRolesList()
        {
            return repository.GetRolesList();
        }

        public DataTable GetUserListForDropdown()
        {
            return repository.GetUserListForDropdown();
        }

        public async Task<(DataTable UtilityMenus, int TotalRecords)> GetUtilityMenu(RangeRequest rangeRequest)
        {
            var result= await repository.GetUtilityMenu(rangeRequest);
            return (result.Item1, result.Item2);
        }
        public async Task<bool> Update_UtilityMenu_IsActivePermission(int menuId)
        {
            return await repository.Update_UtilityMenu_IsActivePermission(menuId);
        }

        public async Task<bool> Update_UtilityMenu_CanViewPermission(int menuId)
        {
            return await repository.Update_UtilityMenu_CanViewPermission(menuId);
        }

        public async Task<bool> Update_UtilityMenu_CanAddPermission(int menuId)
        {
            return await repository.Update_UtilityMenu_CanAddPermission(menuId);
        }

        public async Task<bool> Update_UtilityMenu_CanEditPermission(int menuId)
        {
            return await repository.Update_UtilityMenu_CanEditPermission(menuId);
        }

        public async Task<bool> Update_UtilityMenu_CanDeletePermission(int menuId)
        {
            return await repository.Update_UtilityMenu_CanDeletePermission(menuId);
        }

        //public DataTable GetUserList()
        //{
        //    return repository.GetUserList();
        //}
       
        public async Task<(DataTable UserData, int TotalRecords)> GetUserList(RangeRequest rangeRequest)
        {
            //return repository.GetUserList(rangeRequest, isCountRequired);
            var result = await repository.GetUserList(rangeRequest);
            return (result.Item1, result.Item2);
        }


        #endregion

        #region Add


        public string AddUtility(string utilityCode, string utilityName)
        {

            string result = repository.AddUtility(utilityCode, utilityName);
            return result;
        }

        public string AddMenus(MenuRequsetDto model)
        {

            string result = repository.AddMenu(model);
            return result;
        }
        public string AddUtilityMenu(UtilityMenuDto model)
        {
            string result = repository.AddUtilityMenu(model);
            return result;
        }

        #endregion Add

        #region Update

        public bool UpdateUtility(int utilityID, string utilityCode, string utilityName)
        {
            return repository.UpdateUtility(utilityID, utilityCode, utilityName);
        }

        public bool UpdateMenus(MenuRequsetDto model)
        {
            return repository.UpdateMenus(model);
        }

        #endregion

        public DataTable GetAllMenus()
        {
            return repository.GetALLMenus();
        }

        public DataTable GetAllUtilityMenuList()
        {
            return repository.GetAllUtilityMenuList();
        }

        public DataTable GetAllRoleMenuPermissionList()
        {
            return repository.GetAllRoleMenuPermissionList();
        }

        public DataTable GetALLMenuPermission()
        {
            return repository.GetALLMenuPermission();
        }

        public string AddRole(string roleCode, string roleName)
        {
            string result = repository.AddRoles(roleCode, roleName);
            return result;
        }

        public bool UpdateRole(int roleID, string roleCode, string roleName)
        {
            return repository.Updaterole(roleID, roleCode, roleName);
        }

        public string AddRoleMenuPermission(RoleUtilityMenuPermission model)
        {
            string result = repository.AddRoleMenuPermission(model);
            return result;
        }

        public async Task<StatusResponse> SyncUser()
        {
            return await repository.SyncUser();
        }

        #region Role Menu Permissions

        public async Task<(DataTable RoleMenuPermissions, int TotalRecords)> GetRoleMenuPermissions(RangeRequest rangeRequest)
        {
            var result = await repository.GetRoleMenuPermissions(rangeRequest);
            return (result.Item1, result.Item2);
        }

        public async Task<bool> Update_RoleMenuPermission_IsActivePermission(int permissionId)
        {
            return await repository.Update_RoleMenuPermission_IsActivePermission(permissionId);
        }

        public async Task<bool> Update_RoleMenuPermission_CanViewPermission(int permissionId)
        {
            return await repository.Update_RoleMenuPermission_CanViewPermission(permissionId);
        }

        public async Task<bool> Update_RoleMenuPermission_CanAddPermission(int permissionId)
        {
            return await repository.Update_RoleMenuPermission_CanAddPermission(permissionId);
        }

        public async Task<bool> Update_RoleMenuPermission_CanEditPermission(int permissionId)
        {
            return await repository.Update_RoleMenuPermission_CanEditPermission(permissionId);
        }

        public async Task<bool> Update_RoleMenuPermission_CanDeletePermission(int permissionId)
        {
            return await repository.Update_RoleMenuPermission_CanDeletePermission(permissionId);
        }
        public async Task<bool> AssignRolesSmartUpdate(int userId, List<int> roleIdsToAdd, List<int> roleIdsToRemove)
        {
            return await repository.AssignRolesSmartUpdate(userId, roleIdsToAdd, roleIdsToRemove);
        }

        public async Task<List<object>> GetUserRoles(int userId)
        {
            return await repository.GetUserRoles(userId);
        }

        public async Task<UserRolesResponse> GetUserRolesByUsername(string userName)
        {
            return await repository.GetUserRolesByUsername(userName);
        }

        

        #endregion
    }
}
