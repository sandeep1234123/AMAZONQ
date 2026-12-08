using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Prepayment;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Essentials.Web.Views;
using iText.Kernel.Geom;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using Org.BouncyCastle.Utilities;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing.Printing;
using System.Linq;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    //[Authorize]
    public class AdminController : BaseAssetMgmtController
    {
        private readonly IAdminService service;
        private readonly ILogger<VendorController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;

        public AdminController(IAdminService adminService, MasterDataConfiguration masterDataConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<VendorController> logger)
        : base(adminService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = adminService;
            this.masterDataConfiguration = masterDataConfiguration;
        }

        [HttpGet]
        [Route("api/AssetMgmt/GetUtility")]
        public IActionResult List()
        {
            IActionResult response = null;

            DataTable dataTable = service.GetUtility();
            response = base.PackageAsOkResponse(null, dataTable);


            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/GetMenuList")]
        public IActionResult GetMenuList()
        {
            IActionResult response = null;

            DataTable dataTable = service.GetMenuList();
            response = base.PackageAsOkResponse(null, dataTable);


            return response;
        }

        [HttpPut]
        [Route("api/AssetMgmt/UpdateMenuStatus/{menuId}")]
        public IActionResult UpdateMenuStatus(int menuId)
        {
            try
            {
                var result =  service.GetMenuListById(menuId);

                if (result)
                {
                    return Ok(new
                    {
                        success = true,
                        message = "Menu status updated successfully."
                    });
                }

                return BadRequest(new
                {
                    success = false,
                    message = "Unable to update menu status."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpGet]
        [Route("api/AssetMgmt/Get_NotAddedMenus_InUtility/{utilityId}")]
        public IActionResult Get_NotAddedMenus_InUtility(int utilityId)
        {
            IActionResult response = null;

            DataTable dataTable = service.Get_NotAddedMenus_InUtility(utilityId);
            response = base.PackageAsOkResponse(null, dataTable);


            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/Get_NotAddedMenus_InRoleMenuPermission/{utilityId}")]
        public IActionResult Get_NotAddedMenus_InRoleMenuPermission(int utilityId)
        {
            IActionResult response = null;

            DataTable dataTable = service.Get_NotAddedMenus_InRoleMenuPermission(utilityId);
            response = base.PackageAsOkResponse(null, dataTable);


            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/GetRolesList")]
        public IActionResult GetRolesList()
        {
            IActionResult response = null;

            DataTable dataTable = service.GetRolesList();
            response = base.PackageAsOkResponse(null, dataTable);


            return response;
        }


        [HttpGet]
        [Route("api/AssetMgmt/GetUserListForDropdown")]
        public IActionResult GetUserListForDropdown()
        {
            IActionResult response = null;

            DataTable dataTable = service.GetUserListForDropdown();
            response = base.PackageAsOkResponse(null, dataTable);
            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/GetUtilityMenu")]
        public IActionResult GetUtilityMenu([FromQuery] string filter)
        {
            IActionResult response = null;
            RangeRequest rangeRequest;

            // Handle null or empty filter - set default values
            if (string.IsNullOrWhiteSpace(filter))
            {
                int? start = 1;
                int? end = 20;
                rangeRequest = base.BuildRangeRequest(null, start, end, null, null, null);
            }
            else
            {
                rangeRequest = BuildRangeRequest(filter);
            }

            var resultData = service.GetUtilityMenu(rangeRequest);
            DataTable dataTable = new DataTable();
            List<Actions> actions = null;
            if (resultData.Result.TotalRecords == null || resultData.Result.TotalRecords == 0)
            {
                AddNoRecordFoundRow(dataTable);
            }
            else
            {

                rangeRequest.TotalRecords=resultData.Result.TotalRecords;
                dataTable= resultData.Result.UtilityMenus;

                
                actions= actions ?? new List<Actions>();
                actions.Add(new Actions { Label = "Is Active", ActionName = "Is_Active" });
                actions.Add(new Actions { Label = "Can View", ActionName = "Can_View" });
                actions.Add(new Actions { Label = "Can Edit", ActionName = "Can_Edit" });
                actions.Add(new Actions { Label = "Can Add", ActionName = "Can_Add" });
                actions.Add(new Actions { Label = "Can Delete", ActionName = "Can_Delete" });
            }
            View view = new View
            {
                DataGrid =base.BuildGridPartialView(rangeRequest, dataTable, null,actions)
            };
            response = base.PackageAsPartialView(null, view);
            return response;
        }

        [HttpPut]
        [Route("api/AssetMgmt/Update_UtilityMenu_IsActivePermission/{menuId}")]
        public IActionResult Update_UtilityMenu_IsActivePermission([FromRoute] int menuId)
        {

            if (menuId==0)
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "Menu is required" });
            }
            var resultData = service.Update_UtilityMenu_IsActivePermission(menuId);
            return Ok(resultData);
        }

        [HttpPut]
        [Route("api/AssetMgmt/Update_UtilityMenu_CanViewPermission/{menuId}")]
        public IActionResult Update_UtilityMenu_CanViewPermission([FromRoute] int menuId)
        {

            if (menuId==0)
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "Menu is required" });
            }
            var resultData = service.Update_UtilityMenu_CanViewPermission(menuId);
            return Ok(resultData);
        }

        [HttpPut]
        [Route("api/AssetMgmt/Update_UtilityMenu_CanAddPermission/{menuId}")]
        public IActionResult Update_UtilityMenu_CanAddPermission([FromRoute] int menuId)
        {

            if (menuId==0)
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "Menu is required" });
            }
            var resultData = service.Update_UtilityMenu_CanAddPermission(menuId);
            return Ok(resultData);
        }

        [HttpPut]
        [Route("api/AssetMgmt/Update_UtilityMenu_CanEditPermission/{menuId}")]
        public IActionResult Update_UtilityMenu_CanEditPermission([FromRoute] int menuId)
        {

            if (menuId==0)
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "Menu is required" });
            }
            var resultData = service.Update_UtilityMenu_CanEditPermission(menuId);
            return Ok(resultData);
        }

        [HttpPut]
        [Route("api/AssetMgmt/Update_UtilityMenu_CanDeletePermission/{menuId}")]
        public IActionResult Update_UtilityMenu_CanDeletePermission([FromRoute] int menuId)
        {

            if (menuId==0)
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "Menu is required" });
            }
            var resultData = service.Update_UtilityMenu_CanDeletePermission(menuId);
            return Ok(resultData);
        }

        [HttpGet]
        [Route("api/AssetMgmt/GetUserList")]
        public async Task<IActionResult > GetUserList([FromQuery] string filter)
        {
            try
            {

                IActionResult response = null;
                RangeRequest rangeRequest;

                // Handle null or empty filter - set default values
                if (string.IsNullOrWhiteSpace(filter))
                {
                    int? start = 1;
                    int? end = 20;
                    rangeRequest = base.BuildRangeRequest(null, start, end, null, null, null);
                }
                else
                {
                    rangeRequest = BuildRangeRequest(filter);
                }

                var resultData = await service.GetUserList(rangeRequest);
                DataTable dataTable = new DataTable();
                List<Actions> actions = null;
                if (resultData.TotalRecords == 0)
                {
                    AddNoRecordFoundRow(dataTable);
                }
                else
                {

                    rangeRequest.TotalRecords=resultData.TotalRecords;
                    dataTable= resultData.UserData;
                    actions= actions ?? new List<Actions>(); 
                }
                View view = new View
                {
                    DataGrid =base.BuildGridPartialView(rangeRequest, dataTable, null, actions)
                };
                response = base.PackageAsPartialView(null, view);
                return response;


            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Error = "Failed to fetch User details",
                    Exception = ex.Message
                });
            }
        }

        //[HttpGet]
        //[Route("api/AssetMgmt/GetUsersForDropdown")]
        //public async Task<IActionResult> GetUsersForDropdown()
        //{
        //    try
        //    {
        //        // Create a simple range request to get all active users
        //        var pageReq = new RangeRequest
        //        {
        //            Start = 1,
        //            End = 10000 // Get all users
        //        };

        //        var resultData = await service.GetUserList(pageReq);

        //        if (resultData.Records == null || resultData.Records.Count == 0)
        //        {
        //            return Ok(new
        //            {
        //                operation = new
        //                {
        //                    status = "Success",
        //                    message = "No users found"
        //                },
        //                data = new List<object>()
        //            });
        //        }

        //        // Map to simple user list with only needed fields
        //        var userList = resultData.Records.Select(user => new
        //        {
        //            Id = user.Id,
        //            UserName = user.UserName,
        //            Email = user.Email,
        //            FirstName = user.FirstName
        //        }).ToList();

        //        return Ok(new
        //        {
        //            operation = new
        //            {
        //                status = "Success",
        //                message = "Users retrieved successfully"
        //            },
        //            data = userList
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new
        //        {
        //            operation = new
        //            {
        //                status = "Error",
        //                message = "Failed to fetch users"
        //            },
        //            error = ex.Message
        //        });
        //    }
        //}

        [HttpPost]
        [Route("api/AssetMgmt/AssignRoleToUser")]
        public async Task<IActionResult> AssignRoleToUser([FromBody] AssignRoleRequest request)
        {
            try
            {
                if (request == null || request.UserId <= 0)
                {
                    return BadRequest(new
                    {
                        operation = new
                        {
                            status = "Error",
                            message = "Invalid request. UserId is required."
                        }
                    });
                }

                bool result;
                
                // Smart insert/delete approach - only add/remove what changed
                if ((request.RoleIdsToAdd != null && request.RoleIdsToAdd.Count > 0) || 
                    (request.RoleIdsToRemove != null && request.RoleIdsToRemove.Count > 0))
                {
                    result = await service.AssignRolesSmartUpdate(request.UserId, request.RoleIdsToAdd, request.RoleIdsToRemove);
                }
                else
                {
                    return BadRequest(new
                    {
                        operation = new
                        {
                            status = "Error",
                            message = "At least one role must be provided."
                        }
                    });
                }

                if (result)
                {
                    return Ok(new
                    {
                        operation = new
                        {
                            status = "Success",
                            message = "Roles assigned to user successfully"
                        }
                    });
                }
                else
                {
                    return StatusCode(500, new
                    {
                        operation = new
                        {
                            status = "Error",
                            message = "Failed to assign role(s) to user"
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    operation = new
                    {
                        status = "Error",
                        message = "An error occurred while assigning role(s)"
                    },
                    error = ex.Message
                });
            }
        }

        [HttpGet]
        [Route("api/AssetMgmt/GetUserRoles/{userId}")]
        public async Task<IActionResult> GetUserRoles(int userId)
        {
            try
            {
                if (userId <= 0)
                {
                    return BadRequest(new
                    {
                        operation = new
                        {
                            status = "Error",
                            message = "Invalid userId"
                        }
                    });
                }

                var userRoles = await service.GetUserRoles(userId);

                return Ok(new
                {
                    operation = new
                    {
                        status = "Success",
                        message = "User roles retrieved successfully"
                    },
                    data = userRoles
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    operation = new
                    {
                        status = "Error",
                        message = "Failed to fetch user roles"
                    },
                    error = ex.Message
                });
            }
        }

        [HttpGet]
        [Route("api/AssetMgmt/GetUserRolesByUsername")]
        public async Task<IActionResult> GetUserRolesByUsername([FromQuery] string userName)
        {
            try
            {
                // Validate userName parameter
                if (string.IsNullOrWhiteSpace(userName))
                {
                    return BadRequest(new
                    {
                        operation = new
                        {
                            status = "Error",
                            message = "Username parameter is required"
                        }
                    });
                }

                // Call service to get user roles by username
                var result = await service.GetUserRolesByUsername(userName);

                // Check if user exists
                //if (!result.UserExists)
                //{
                //    return NotFound(new
                //    {
                //        operation = new
                //        {
                //            status = "Error",
                //            message = $"User not found with username: {userName}"
                //        }
                //    });
                //}

                // Return success response
                return Ok(new
                {
                    operation = new
                    {
                        status = "Success",
                        message = result.RoleIds.Count > 0
                            ? "User roles retrieved successfully"
                            : "User has no roles assigned"
                    },
                    //data = new
                    //{
                    //    userName = result.UserName,
                    //    roleIds = result.RoleIds
                    //}
                    data = new
                    {
                        userName = "amar",
                        roleIds = 1
                    }
                });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"Error retrieving roles for username: {userName}");
                return StatusCode(500, new
                {
                    operation = new
                    {
                        status = "Error",
                        message = "Failed to retrieve user roles"
                    },
                    error = ex.Message
                });
            }
        }

        #region Role Menu Permissions

        [HttpGet]
        [Route("api/AssetMgmt/GetRoleMenuPermissions")]
        public IActionResult GetRoleMenuPermissions([FromQuery] string filter)
        {
            IActionResult response = null;
            RangeRequest rangeRequest;

            // Handle null or empty filter - set default values
            if (string.IsNullOrWhiteSpace(filter))
            {
                int? start = 1;
                int? end = 20;
                rangeRequest = base.BuildRangeRequest(null, start, end, null, null, null);
            }
            else
            {
                rangeRequest = BuildRangeRequest(filter);
            }

            var resultData = service.GetRoleMenuPermissions(rangeRequest);
            DataTable dataTable = new DataTable();
            List<Actions> actions = null;
            if (resultData.Result.TotalRecords == null || resultData.Result.TotalRecords == 0)
            {
                AddNoRecordFoundRow(dataTable);
            }
            else
            {

                rangeRequest.TotalRecords=resultData.Result.TotalRecords;
                dataTable= resultData.Result.RoleMenuPermissions;

                actions = actions ?? new List<Actions>();
                actions.Add(new Actions { Label = "Is Active", ActionName = "Is_Active" });
                actions.Add(new Actions { Label = "Can View", ActionName = "Can_View" });
                actions.Add(new Actions { Label = "Can Edit", ActionName = "Can_Edit" });
                actions.Add(new Actions { Label = "Can Add", ActionName = "Can_Add" });
                actions.Add(new Actions { Label = "Can Delete", ActionName = "Can_Delete" });
            }
            View view = new View
            {
                DataGrid = base.BuildGridPartialView(rangeRequest, dataTable, null, actions)
            };
            response = base.PackageAsPartialView(null, view);
            return response;
        }

        [HttpPut]
        [Route("api/AssetMgmt/Update_RoleMenuPermission_IsActivePermission/{permissionId}")]
        public IActionResult Update_RoleMenuPermission_IsActivePermission([FromRoute] int permissionId)
        {
            if (permissionId == 0)
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "Permission ID is required" });
            }
            var resultData = service.Update_RoleMenuPermission_IsActivePermission(permissionId);
            return Ok(resultData);
        }

        [HttpPut]
        [Route("api/AssetMgmt/Update_RoleMenuPermission_CanViewPermission/{permissionId}")]
        public IActionResult Update_RoleMenuPermission_CanViewPermission([FromRoute] int permissionId)
        {
            if (permissionId == 0)
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "Permission ID is required" });
            }
            var resultData = service.Update_RoleMenuPermission_CanViewPermission(permissionId);
            return Ok(resultData);
        }

        [HttpPut]
        [Route("api/AssetMgmt/Update_RoleMenuPermission_CanAddPermission/{permissionId}")]
        public IActionResult Update_RoleMenuPermission_CanAddPermission([FromRoute] int permissionId)
        {
            if (permissionId == 0)
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "Permission ID is required" });
            }
            var resultData = service.Update_RoleMenuPermission_CanAddPermission(permissionId);
            return Ok(resultData);
        }

        [HttpPut]
        [Route("api/AssetMgmt/Update_RoleMenuPermission_CanEditPermission/{permissionId}")]
        public IActionResult Update_RoleMenuPermission_CanEditPermission([FromRoute] int permissionId)
        {
            if (permissionId == 0)
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "Permission ID is required" });
            }
            var resultData = service.Update_RoleMenuPermission_CanEditPermission(permissionId);
            return Ok(resultData);
        }

        [HttpPut]
        [Route("api/AssetMgmt/Update_RoleMenuPermission_CanDeletePermission/{permissionId}")]
        public IActionResult Update_RoleMenuPermission_CanDeletePermission([FromRoute] int permissionId)
        {
            if (permissionId == 0)
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "Permission ID is required" });
            }
            var resultData = service.Update_RoleMenuPermission_CanDeletePermission(permissionId);
            return Ok(resultData);
        }

        [HttpPost]
        [Route("api/AssetMgmt/AddRoleMenuPermission")]
        public IActionResult AddRoleMenuPermission(RoleUtilityMenuPermission model)
        {
            IActionResult response = null;

            string result = service.AddRoleMenuPermission(model);
            response = base.PackageAsOkResponse(null, result);
            return response;
        }

        #endregion

        [HttpPost]
        [Route("api/AssetMgmt/AddUtility")]
        public IActionResult List(string utilityCode, string utilityName)
        {
            IActionResult response = null;
            string result = service.AddUtility(utilityCode, utilityName);
            response = base.PackageAsOkResponse(null, result);
            return response;
        }

        [HttpPost]
        [Route("api/AssetMgmt/AddRole")]
        public IActionResult AddRole(string roleCode, string roleName)
        {
            IActionResult response = null;

            string result = service.AddRole(roleCode, roleName);
            response = base.PackageAsOkResponse(null, result);


            return response;
        }

        [HttpPost]
        [Route("api/AssetMgmt/AddUtilityMenu")]
        public IActionResult AddUtilityMenu(UtilityMenuDto model)
        {
            IActionResult response = null;

            string result = service.AddUtilityMenu(model);
            response = base.PackageAsOkResponse(null, result);


            return response;
        }

        //[HttpPost]
        //[Route("api/AssetMgmt/UpdateRoleMenuPermission")]
        //public IActionResult UpdateRoleMenuPermission(RoleUtilityMenuPermission model)
        //{
        //    IActionResult response = null;

        //    string result = service.UpdateRoleMenuPermission(model);
        //    response = base.PackageAsOkResponse(null, result);


        //    return response;
        //}

        [HttpPost]
        [Route("api/AssetMgmt/AddMenus")]
        public IActionResult AddMenus(MenuRequsetDto model)
        {
            IActionResult response = null;

            string result = service.AddMenus(model);
            response = base.PackageAsOkResponse(null, result);


            return response;
        }

        //[HttpPost]
        //[Route("api/AssetMgmt/AddRoleMenuPermission")]
        //public IActionResult AddRoleMenuPermission(RoleUtilityMenuPermission model)
        //{
        //    IActionResult response = null;

        //    string result = service.AddRoleMenuPermission(model);
        //    response = base.PackageAsOkResponse(null, result);


        //    return response;
        //}

        [HttpPost]
        [Route("api/AssetMgmt/UpdateUtility")]
        public IActionResult UpdateUtility(int id, string utilityCode, string utilityName)
        {
            IActionResult response = null;

            bool result = service.UpdateUtility(id, utilityCode, utilityName);
            response = base.PackageAsOkResponse(null, result);


            return response;
        }

        [HttpPost]
        [Route("api/AssetMgmt/UpdateRole")]
        public IActionResult UpdateRole(int id, string roleCode, string roleName)
        {
            IActionResult response = null;

            bool result = service.UpdateRole(id, roleCode, roleName);
            response = base.PackageAsOkResponse(null, result);


            return response;
        }

        [HttpPost]
        [Route("api/AssetMgmt/UpdateMenu")]
        public IActionResult UpdateMenu(MenuRequsetDto model)
        {
            IActionResult response = null;

            bool result = service.UpdateMenus(model);
            response = base.PackageAsOkResponse(null, result);


            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/AllMenu")]
        public IActionResult VerticalMenu()
        {
            DataTable json = service.GetAllMenus();
            var menuList = ConvertToAssetMgmtJson(json);
            return Ok(menuList);
        }

        [HttpGet]
        [Route("api/AssetMgmt/GetAllUtilityMenuList")]
        public IActionResult GetAllUtilityMenuList()
        {
            DataTable json = service.GetAllUtilityMenuList();
            var menuList = ConvertToAssetMgmtJson(json);
            return Ok(menuList);
        }

        [HttpGet]
        [Route("api/AssetMgmt/GetAllRoleMenuPermissionList")]
        public IActionResult GetAllRoleMenuPermissionList()
        {
            DataTable json = service.GetAllRoleMenuPermissionList();
            var menuList = ConvertToAssetMgmtJson(json);
            return Ok(menuList);
        }



        //[HttpGet]
        //[Route("api/AssetMgmt/GetALLMenuPermission")]
        //public IActionResult GetALLMenuPermission()
        //{
        //    DataTable json = service.GetALLMenuPermission();
        //    List<MenuDto> menuList = ConvertToList(json);
        //    return Ok(menuList);
        //}

        //Sync user from keyclaok to mstr.users table
        //[Authorize(Policy = "UserManagementPermission")]
        [Route("api/AssetMgmt/SyncUser")]
        [HttpGet]
        public async Task<Response_Body> SyncUser()
        {
            Response_Body response = new Response_Body();
            response.status = System.Net.HttpStatusCode.NotFound;
            response.message = "Unable to Sync User Details";
            try
            {
                var resp = await service.SyncUser();
                response.status = resp.status;
                response.message = resp.message;
            }
            catch (Exception ex)
            {
                //_logger.LogError($"SyncUser :: {ex.Message} {Environment.NewLine} {ex.StackTrace}");
                response.status = System.Net.HttpStatusCode.BadRequest;
                response.message = ex.Message;
            }
            return response;
        }

        public static List<MenuDto> ConvertToList(DataTable table)
        {
            return table.AsEnumerable().Select(row => new MenuDto
            {
                Id = row.Field<int>("id"),
                Path = row.Field<string>("Path"),
                UiSref = row.Field<string>("ui_sref"),
                PageNameConstant = row.Field<string>("Title Key"),
                Icon = row.Field<string>("Icon"),
                //RoleId = row.Field<int>("role_id"),
                //UtilityId = row.Field<int>("utility_id"),
                //MenuId = row.Field<int>("menu_id"),
                NgGroupOrderNumber = row.Field<int>("order_no"),
                IsDisableClass = row.Field<bool>("IsActive"),
                CanAdd = row.Field<bool>("can_add"),
                CanDelete = row.Field<bool>("can_delete"),
                CanEdit = row.Field<bool>("can_edit"),
                CanView = row.Field<bool>("can_view"),
                GroupName = row.Field<string>("group_name")
            }).ToList();
        }

        public static object ConvertToAssetMgmtJson(DataTable table)
        {
            var menuList = ConvertToList(table);

            var result = new
            {
                assetMgmtItems = menuList
                    .OrderBy(x => x.NgGroupOrderNumber)
                    .Select(x => new
                    {
                        uiSref = x.UiSref,
                        path = x.Path,
                        isDisableClass = x.IsDisableClass,
                        pageNameConstant = x.PageNameConstant,
                        groupName = x.GroupName,
                        ngGroupOrderNumber = x.NgGroupOrderNumber,
                        canView = x.CanView,
                        canAdd = x.CanAdd,
                        canEdit = x.CanEdit,
                        canDelete = x.CanDelete
                    })
                    .ToList()
            };

            return result;
        }

        protected object BuildUserDetailView(List<object> records, int page, int pageSize, int totalRecords)
        {
            if (records == null || records.Count == 0)
                return null;

            List<object> rowData = new List<object>();

            foreach (var record in records)
            {
                AddRowData(record, rowData);
            }

            var headingData = new List<object>
    {
        //new { name = "Id", visible = true, columnName = "Id" },
        new { name = "FirstName", visible = true, columnName = "FirstName" },
        new { name = "UserName", visible = true, columnName = "UserName" },
        new { name = "Email", visible = true, columnName = "Email" },
        new { name = "IsActive", visible = false, columnName = "IsActive" },
         new { name = "Role", visible = true, columnName = "Role" }
    };

            var actions = new List<object> { };
            return new
            {
                title = "User Details",
                lastLoadTime = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                view = new
                {
                    dataGrid = new
                    {
                        headingData,
                        options = new
                        {
                            isShowSrNo = true,
                            isEnableTranslation = true,
                            showPaginationRow = true,
                            serverPagination = true
                        },
                        rowData,
                        actions,
                        pagination = new
                        {
                            currentPage = page,
                            pageSize,
                            totalRecords
                        }
                    }
                },
                operation = new
                {
                    status = "Success",
                    date = DateTime.Now
                }
            };
        }



        private void AddRowData(object raw, List<object> rowData)
        {
            if (raw == null) return;

            // Convert object → JObject for flexible mapping
            var token = JToken.FromObject(raw);

            var obj = token.Children<JProperty>()
                .ToDictionary(
                    prop => prop.Name,
                    prop => (object)(prop.Value?.ToString() ?? "")
                );

            rowData.Add(obj);
        }

        protected DataGridPartialView BuildUtilityMenuList(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null)
        {
            return base.BuildGridPartialView(rangeRequest, dataTable, options);
        }

        protected virtual void AddNoRecordFoundRow(DataTable viewTable)
        {
            DataColumn messageColumn = viewTable.Columns.Add("Message");
            messageColumn.DefaultValue = "No Record Found.";
            messageColumn.SetOrdinal(0);
            DataRow dataRow = viewTable.NewRow();
            viewTable.Rows.Add(dataRow);
        }

    }
}
