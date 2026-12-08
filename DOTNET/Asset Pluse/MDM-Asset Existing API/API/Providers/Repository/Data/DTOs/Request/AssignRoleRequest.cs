using System.Collections.Generic;

namespace Providers.Repository.Data.DTOs.Request
{
    public class AssignRoleRequest
    {
        public int UserId { get; set; }
        public int RoleId { get; set; } // For backward compatibility (single role)
        public List<int> RoleIds { get; set; } // For multiple roles (old approach - delete all then insert)
        public List<int> RoleIdsToAdd { get; set; } // For smart insert - only new roles
        public List<int> RoleIdsToRemove { get; set; } // For smart delete - only removed roles
    }
}
