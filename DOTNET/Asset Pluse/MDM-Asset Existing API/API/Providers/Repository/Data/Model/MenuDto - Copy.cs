using System.Collections.Generic;

namespace Providers.Repository.Data.Model
{
    public class MenuRequsetDto
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string? Path { get; set; }
        public string? TitleKey { get; set; }
        public string? UiSref { get; set; }
        public string? Icon { get; set; }
        public int? OrderNo { get; set; }
        public bool? IsActive { get; set; }
        public string? GroupName { get; set; }

    }
    public class MenuGroupDto
    {
        public List<MenuItemDto> AssetMgmtItems { get; set; }
    }

    public class MenuItemDto
    {
        public string UiSref { get; set; }
        public bool IsDisableClass { get; set; }
        public string PageNameConstant { get; set; }
        public string GroupName { get; set; }
        public int NgGroupOrderNumber { get; set; }
        public bool CanView { get; set; }
        public bool CanAdd { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }

    public class MenuDto
    {
        public int Id { get; set; }
        public string Path { get; set; }
        public string UiSref { get; set; }
        public string PageNameConstant { get; set; }
        public string Icon { get; set; }
        public int NgGroupOrderNumber { get; set; }
        public int RoleId { get; set; }
        public int UtilityId { get; set; }
        public int MenuId { get; set; }
        public bool IsDisableClass { get; set; }
        public string GroupName { get; set; }
        public bool CanView { get; set; }
        public bool CanAdd { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }

    }

    public class UtilityMenuDto
    {
        public int? Id { get; set; }

        public int? UtilityId { get; set; }

        public string? MenuIds { get; set; }

        public bool? IsActive { get; set; }
        public bool CanView { get; set; }

        public bool CanAdd { get; set; }

        public bool CanEdit { get; set; }

        public bool CanDelete { get; set; }
    }

    public class RoleUtilityMenuPermission
    {
        public int Id { get; set; }

        public int RoleId { get; set; }

        public int UtilityId { get; set; }

        public int MenuId { get; set; }
        public bool? IsActive { get; set; }
        public bool CanView { get; set; }

        public bool CanAdd { get; set; }

        public bool CanEdit { get; set; }

        public bool CanDelete { get; set; }
    }


    public class RoleUtilityMenuPermissionDto
    {
        public int Id { get; set; }

        public int RoleId { get; set; }

        public int UtilityId { get; set; }

        public int MenuId { get; set; }
        public bool? IsActive { get; set; }
        public bool CanView { get; set; }

        public bool CanAdd { get; set; }

        public bool CanEdit { get; set; }

        public bool CanDelete { get; set; }
    }



}
