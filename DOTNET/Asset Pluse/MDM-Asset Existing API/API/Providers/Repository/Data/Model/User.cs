using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Providers.Repository.Data.Model
{
    public class User : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
        public string user_id { get; set; }
        public string roles { get; set; }
        public string audience { get; set; }
        public string user_name { get; set; }
        public string user_claims { get; set; }
        public string email { get; set; }
        public DateTime? first_login { get; set; }
        public DateTime? last_login { get; set; }
        public DateTime? session_logout_time { get; set; }
        public string session_state { get; set; }
        public string session_id { get; set; }
        public int? priority_level { get; set; } = 0;
        public string group_name { get; set; }
        public string group_id { get; set; }

        public string first_name { get; set; }
        public string last_name { get; set; }
        public bool is_active { get; set; }
        public bool email_verified { get; set; } = false;
        public bool is_deleted { get; set; } = false;

        [MaxLength(500)]
        public string remarks { get; set; }
        public bool totp_enabled { get; set; } = false;

        public string login_password { get; set; }
        public string config_password { get; set; }
        [MaxLength(10)]
        public string config_pin { get; set; }


    }

    public class AuditableEntity
    {
        public DateTime? created_date { get; set; }
        [MaxLength(100)]
        public string created_by { get; set; }
        public DateTime? updated_date { get; set; }
        [MaxLength(100)]
        public string updated_by { get; set; }
    }
}
