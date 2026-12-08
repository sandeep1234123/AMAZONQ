using Providers.Common.Data;
using System.Collections.Generic;

namespace Providers.Repository.Data.DTOs.Response
{
    public class UserData
    {
        public int Id { get; set; }
        public string? FirstName{ get; set; }
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public bool IsActive { get; set; }
        public string Role { get; set; }
        //public string? Password { get; set; }
        //public string? UserRoles { get; set; }
        
    }
}