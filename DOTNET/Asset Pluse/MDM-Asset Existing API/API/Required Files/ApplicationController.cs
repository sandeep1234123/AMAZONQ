using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Text.Json.Serialization;
using Genus.IoT.Essentials.ConfigurationManagement;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Web
{
    [ApiController]
    public class ApplicationController : Controller
    {
        protected virtual string Title
        {
            get
            {
                return this.GetType().Name;
            }
        }
        protected IConfiguration Configuration { get; }
        protected IContextBoundService Service { get; }
        protected ApplicationUser ApplicationUser { get; }
        protected TenantConfiguration TenantConfiguration
        {
            get
            {
                return this.ApplicationUser.Configuration;
            }
        }
        protected AuthenticationResult ReAuthenticationResult
        {
            get
            {
                AuthenticationResult results = AuthenticationResult.None;
                if (this.HttpContext.Items.ContainsKey("reAuthentication"))
                {
                    results = (AuthenticationResult)this.HttpContext.Items["reAuthentication"];
                }
                return results;
            }
        }
        private ILogger Logger { get; }
        protected ApplicationController(IContextBoundService service, ApplicationUser user,
            IConfiguration configuration, ILogger logger)
        {
            ApplicationUser = user;
            Configuration = configuration;
            Logger = logger;
            Service = service;
        }
        protected OkObjectResult PackageAsOkResponse(object requestDetails, object data,
            OperationStatus status = OperationStatus.Success, string[] messages = null, DateTime? date = null)
        {
            DefaultResponse response = new DefaultResponse()
            {
                Title = Title,
                RequestDetails = requestDetails,
                Data = data,
                Operation = new OperationDetails
                {
                    Status = status,
                    Messages = messages,
                    Date = date.HasValue ? date.Value : DateTime.Now
                }
            };
            
            return new OkObjectResult(response);
        }
        protected OkObjectResult PackageAsPartialView(RangeRequest requestDetails, View view,
           OperationStatus status = OperationStatus.Success, string[] messages = null, DateTime? date = null)
        {
            DefaultResponse response = new DefaultResponse
            {
                Title = Title,
                RequestDetails = requestDetails,
                View = view,
                Operation = new OperationDetails
                {
                    Status = status,
                    Messages = messages,
                    Date = date.HasValue ? date.Value : DateTime.Now
                }
            };

            if (!String.IsNullOrWhiteSpace(ApplicationUser?.Configuration?.OrgConfig?.CultureInfo?.DateTimeFormats?.FullDateTimePattern))
            {
                response.LastLoadTime = DateTime.Now.ToString(ApplicationUser.Configuration.OrgConfig.CultureInfo.DateTimeFormats.FullDateTimePattern,
                    System.Globalization.CultureInfo.InvariantCulture);
            }

            return new OkObjectResult(response);
        }
        protected CreatedResult PackageAsAddResponse(string identity,
           OperationStatus status, string[] messages = null, DateTime? date = null)
        {
            DefaultResponse responsePacket = new DefaultResponse()
            {
                Title = Title,
                Data = identity,
                Operation = new OperationDetails
                {
                    Status = status,
                    Messages = messages,
                    Date = date.HasValue ? date.Value : DateTime.Now
                }
            };

            return new CreatedResult(identity, responsePacket);
        }
        public class CreatedResult_MI
        {
            public string REQUEST_ID { get; set; }
            public string STATUS { get; set; }
            public string DESCRIPTION { get; set; }

            public CreatedResult_MI(string requestId, string status, string description)
            {
                REQUEST_ID = requestId;
                STATUS = status;
                DESCRIPTION = description;
            }
        }
        protected List<CreatedResult_MI> PackageAsAddResponseMI(List<ResponseArray1> responsePackets)
        {
            List<CreatedResult_MI> results = new List<CreatedResult_MI>();

            foreach (var responsePacket in responsePackets)
            {
                var customResponse = new Dictionary<string, string>
                {
                    { "REQUEST_ID", responsePacket.REQUEST_ID },
                    { "STATUS", responsePacket.STATUS },
                    { "DESCRIPTION", responsePacket.DESCRIPTION }
                };

                results.Add(new CreatedResult_MI(customResponse["REQUEST_ID"], customResponse["STATUS"], customResponse["DESCRIPTION"]));
            }
            return results;
        }

        protected BadRequestObjectResult PackageAsBadResponse(string identity,
          OperationStatus status, string[] messages = null, DateTime? date = null)
        {
            DefaultResponse responsePacket = new DefaultResponse()
            {
                Title = Title,
                Data = identity,
                Operation = new OperationDetails
                {
                    Status = status,
                    Messages = messages,
                    Date = date.HasValue ? date.Value : DateTime.Now
                }
            };

            return new BadRequestObjectResult(responsePacket);
        }
        protected ObjectResult PackageAsServerErrorResponse(string errorMessage)
        {
            ObjectResult internalServerError = new ObjectResult(
                new Dictionary<string, string>() { { "error", errorMessage } });
            internalServerError.StatusCode = 500;

            return internalServerError;
        }
        protected virtual JsonSerializerOptions GetSerializerOptions()
        {
            JsonSerializerOptions serializerOptions = new JsonSerializerOptions()
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
                IncludeFields = true,
            };
            return serializerOptions;
        }
        protected virtual object GetValueFromJson(string key, object jsonObject)
        {
            object returnValue = null;
            JsonElement jsonValue = (JsonElement)jsonObject;
            JsonValueKind jsonValueKind = jsonValue.ValueKind;

            switch (jsonValueKind)
            {
                case JsonValueKind.Array:
                case JsonValueKind.Object:
                    {
                        returnValue = jsonValue;
                        break;
                    }
                case JsonValueKind.String:
                    {
                        returnValue = jsonValue.GetString();
                        break;
                    }
                case JsonValueKind.Number:
                    {
                        returnValue = jsonValue.GetInt32();
                        break;
                    }
                case JsonValueKind.True:
                case JsonValueKind.False:
                    {
                        returnValue = jsonValue.GetBoolean();
                        break;
                    }
                case JsonValueKind.Null:
                    {
                        returnValue = null;
                        break;
                    }

                case JsonValueKind.Undefined:
                default:
                    {
                        throw new NotImplementedException($"JsonValueKind: {jsonValueKind} for key :{key} not supported");
                    }
            }

            return returnValue;
        }

        protected DateTime GetDateTimeFromJsonFixFormat(string dateTimeAsString)
        {
            return DateTime.ParseExact(dateTimeAsString, "yyyy-MM-ddTHH:mm:sszzz", null);
        }

    }
}