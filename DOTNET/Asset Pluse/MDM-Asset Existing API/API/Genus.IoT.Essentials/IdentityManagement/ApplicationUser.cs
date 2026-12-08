using Genus.IoT.Essentials.ConfigurationManagement;

namespace Genus.IoT.Essentials.IdentityManagement
{
    public class ApplicationUser
    {
        public string Name { get; }

        public int UserID { get; }

        public string MobileNumber { get; set; }

        public string Email { get; set; }

        public string RoleID { get; }

        public int TenantID { get; }

        public bool IsDebuggingEnabled { get; set; }

        public TenantConfiguration Configuration { get; set; }

        public ApplicationUser(int userID, string name, string roleID, int tenantID, bool isDebuggingEnabled)
        {
            this.UserID = userID;
            this.Name = name;
            this.RoleID = roleID;
            this.TenantID = tenantID;
            this.IsDebuggingEnabled = isDebuggingEnabled;
        }
    }
}
