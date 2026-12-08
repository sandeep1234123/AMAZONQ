using System;

namespace Providers.Repository.Data.Model
{
    public class KeycloakUser
    {
        public string user_id { get; set; }
        public string user_name { get; set; }
        public string email { get; set; }
        public string group_id { get; set; }
        public string group_name { get; set; }
        public string first_name { get; set; }
        public string last_name { get; set; }
        public bool enabled { get; set; }
        public bool email_verified { get; set; }
        public DateTime created_date { get; set; }

        public bool totp_enabled { get; set; }
    }
}
