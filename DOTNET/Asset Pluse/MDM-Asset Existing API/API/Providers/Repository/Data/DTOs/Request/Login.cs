using System;
using System.Collections.Generic;

namespace Providers.Repository.Data.DTOs.Request
{
    public class Login
    {
        public string UserName { get; set; }
        public string Password  { get; set; }
    }

    public class LoginList
    {
        public List<Login> Login { get; set; }
    }
}