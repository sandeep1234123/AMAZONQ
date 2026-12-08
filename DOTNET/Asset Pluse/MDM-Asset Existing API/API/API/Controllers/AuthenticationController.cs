using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Text;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    public class AuthenticationController : BaseAssetMgmtController
    {
        private readonly ILogger<AuthenticationController> logger;
        private readonly ReadConfigurationfile readConfigurationfile;
        private readonly IConfiguration configuration;
        private readonly IAdminService service;

        public AuthenticationController(ReadConfigurationfile readConfigurationfile, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<AuthenticationController> logger,
            IAdminService adminService)
        : base(null, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.readConfigurationfile = readConfigurationfile;
            this.configuration = configuration;
            this.service = adminService;
        }

        [AllowAnonymous]
        [HttpPost("api/Token")]
        public IActionResult Login([FromBody] Login login)
        {
            IActionResult response = null;

            string tenantConfigurationStore = configuration["TenantConfigurationStore"];

            logger.LogError($"tenantConfigurationStore - {tenantConfigurationStore}");
            //try
            //{
            //    writeLog("In Login");
            //    string json = readConfigurationfile.GetJson("Login");

            //    LoginList loginData = JsonConvert.DeserializeObject<LoginList>(json);
            //    writeLog("AfterLoginData");
            //    List<Login> users = loginData.Login;
            //    writeLog("3");

            //    var user = users.Find(u => u.UserName == login.UserName && u.Password == login.Password);
            //    writeLog("4");
            //    if (user != null)
            //    {
            //        writeLog("4.1");
            //        var token = GenerateJwtToken(login.UserName, "Admin,User");
            //        response = base.PackageAsOkResponse(null, token);
            //    }
            //    else
            //    {
            //        writeLog("4.2");

            //        response = PackageAsBadResponse(null, OperationStatus.Failure, new string[] { "Invalid credentials." });
            //    }
            //}
            //catch (Exception exception)
            //{
            //    writeLog("5");
            //    response = PackageAsBadResponse(null, OperationStatus.Failure, new string[] { exception.Message });

            //    writeLog("Login Error", exception);
            //    logger.LogError(exception, "Login Failure");
            //}

            var token = GenerateJwtToken(login.UserName, "Admin,User");
            response = base.PackageAsOkResponse(null, token);

            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/UserDetail")]
        public IActionResult UserProfile()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            string json = readConfigurationfile.GetJson("date-MasterData");
            object jsonObject = JsonConvert.DeserializeObject(json);
            return Content(jsonObject.ToString(), "application/json", Encoding.UTF8);
        }

        [HttpGet]
        [Route("api/Account/Logout")]
        public IActionResult Logout()
        {
            //IActionResult response = null;
            //try
            //{
            //    return base.PackageAsOkResponse(null, true);
            //}
            //catch (SecurityTokenExpiredException)
            //{
            //    return Unauthorized("Token has expired. You are already logged out.");
            //}
            //catch (Exception exception)
            //{
            //    response = PackageAsBadResponse(null, OperationStatus.Failure, new string[] { exception.Message });
            //}

            return base.PackageAsOkResponse(null, true);
        }


        [HttpGet]
        [Route("api/AssetMgmt/Menu")]
        public IActionResult Menus()
        {
            string json = readConfigurationfile.GetJson("Menu");
            object jsonObject = JsonConvert.DeserializeObject(json);
            return Content(jsonObject.ToString(), "application/json", Encoding.UTF8);
        }
        [HttpGet]
        [Route("api/AssetMgmt/MenuList")]
        public IActionResult MenuList()
        {
            var result = service.GetMenuList();
            return Ok(result);
            //string json = readConfigurationfile.GetJson("Menu");
            //object jsonObject = JsonConvert.DeserializeObject(json);
            //return Content(jsonObject.ToString(), "application/json", Encoding.UTF8);
        }


        [HttpGet]
        [Route("api/AssetMgmt/VerticalMenu")]
        public IActionResult VerticalMenu()
        {
            string json = readConfigurationfile.GetJson("Vertical");
            object jsonObject = JsonConvert.DeserializeObject(json);
            return Content(jsonObject.ToString(), "application/json", Encoding.UTF8);
        }

        private string GenerateJwtToken(string username, string userRoles)
        {
            //var tokenHandler = new JwtSecurityTokenHandler();
            //var key = Encoding.UTF8.GetBytes(configuration["Jwt:Key"]);
            //var secretKey = Encoding.UTF8.GetBytes(configuration["Jwt:SecretKey"]);

            //var tokenDescriptor = new SecurityTokenDescriptor
            //{
            //    Subject = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, username.ToString(CultureInfo.CurrentCulture)), new Claim(ClaimTypes.Role, userRoles) }),
            //    Expires = DateTime.UtcNow.AddMinutes(Convert.ToDouble(configuration["Jwt:tokenExpirationMinutes"])),
            //    SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256),
            //    Audience = "AssetsManagement",
            //    Issuer = configuration["Jwt:Issuer"]
            //    //EncryptingCredentials = new EncryptingCredentials(new SymmetricSecurityKey(secretKey), SecurityAlgorithms.Aes128KW, SecurityAlgorithms.Aes128CbcHmacSha256)
            //};

            //var token = tokenHandler.CreateJwtSecurityToken(tokenDescriptor);
            //return tokenHandler.WriteToken(token);

            return "token";
        }
    }
}
