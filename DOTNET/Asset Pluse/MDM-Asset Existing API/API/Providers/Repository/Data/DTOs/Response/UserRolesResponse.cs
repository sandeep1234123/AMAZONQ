using System.Collections.Generic;

namespace Providers.Repository.Data.DTOs.Response
{
    public class UserRolesResponse
    {
        public string UserName { get; set; }
        public List<int> RoleIds { get; set; }
        public bool UserExists { get; set; }

        public UserRolesResponse()
        {
            RoleIds = new List<int>();
        }
    }
}
