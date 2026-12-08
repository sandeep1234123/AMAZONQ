using API.Controllers;
using API.CustomeFilter;
using API.Validation;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data.Assets.Model;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.ConfigurationManagement;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Paddings;
using Org.BouncyCastle.Crypto.Parameters;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{

    public class HierarchyIntegartionController : BaseAssetMgmtController
    {
        private readonly IHierarchyIntegartionService service;
        private readonly ILogger<HierarchyIntegartionController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;


        public HierarchyIntegartionController(IHierarchyIntegartionService installationService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<HierarchyIntegartionController> logger)
        : base(installationService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = installationService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
        }
        [HttpGet]
        [Route("api/AssetMgmt/buildversion/GetVersion")]
        public IActionResult GetVersion()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "buildversion.txt");

            string version = "19.05.100326"; // default fallback
            if (System.IO.File.Exists(filePath))
            {
                version = System.IO.File.ReadAllText(filePath).Trim();
            }

            return Ok(new
            {
                sysConfiguration.AMISPCode,
                version,
                buildDate = DateTime.UtcNow.ToString("yyyy-MM-dd")
            });
        }
        [Obsolete(message: "Please refer to version V3")]
        [HttpPost]
        [Route("api/AssetMgmt/intergation/changelog/hierarchy")]
        public IActionResult SaveHierarchyChanges([FromBody] HierarchyChangeRequest request)
        {
            string requestId = request?.Id ?? Guid.NewGuid().ToString();
            return Ok(new
            {
                statusCode = 200,
                requestId,
                status = "RECEIVED",
                summary = "",
                details = ""
            });
            string statusRemarks = "Received";

            try
            {
                logger.LogInformation("Received hierarchy change request | RequestId: {RequestId} | Payload: {Payload}",
                    requestId, JsonSerializer.Serialize(request));

                // Initial validation
                if (request == null)
                {
                    statusRemarks = "Invalid Request";
                    return BadRequest(new
                    {
                        statusCode = 400,
                        message = "Request payload cannot be null.",
                        statusRemarks
                    });
                }

                if (string.IsNullOrWhiteSpace(request.Id))
                {
                    statusRemarks = "Missing ID";
                    return BadRequest(new
                    {
                        statusCode = 400,
                        message = "Request ID is required.",
                        statusRemarks
                    });
                }

                if (string.IsNullOrWhiteSpace(request.Operation))
                {
                    statusRemarks = "Missing Operation";
                    return BadRequest(new
                    {
                        statusCode = 400,
                        message = "Operation is required.",
                        statusRemarks
                    });
                }

                if (request.Changes == null || !request.Changes.Any())
                {
                    statusRemarks = "No Changes";
                    return BadRequest(new
                    {
                        statusCode = 400,
                        message = "Changes list cannot be null or empty.",
                        statusRemarks
                    });
                }

                // Process changes
                List<ChangeLogResponse> changeLogs = service.SaveHierarchyChanges(request);

                if (changeLogs == null || !changeLogs.Any())
                {
                    statusRemarks = "No Changes";
                    return StatusCode(204, new
                    {
                        statusCode = 204,
                        message = "No changes were applied. Data might be identical or already updated.",
                        statusRemarks
                    });
                }

                statusRemarks = "Success";
                logger.LogInformation("Hierarchy changes saved successfully | RequestId: {RequestId}", requestId);

                return Ok(new
                {
                    statusCode = 200,
                    message = "Hierarchy changes processed successfully.",
                    statusRemarks,
                    changeLogs
                });
            }
            catch (Exception ex)
            {
                statusRemarks = "Failed";
                logger.LogError(ex, "Error processing hierarchy changes | RequestId: {RequestId}", requestId);

                return StatusCode(500, new
                {
                    statusCode = 500,
                    message = "An error occurred while processing the request. " +
                              (ex?.ToString().Length > 200 ? ex.ToString().Substring(0, 200) + "..." : ex?.ToString()),
                    statusRemarks
                });
            }
        }

        //New Version of Hierarchy - Object array with Async
        [Obsolete(message: "Please refer to version V3")]
        [HttpPost("api/AssetMgmt/integration/changelog/async/hierarchy")]
        public async Task<IActionResult> SaveHierarchyChangesAsync([FromBody] IEnumerable<HierarchyChangeRequest> requests)
        {
            string requestId = Guid.NewGuid().ToString();
            return Ok(new
            {
                statusCode = 200,
                requestId,
                status = "RECEIVED",
                summary = "",
                details = ""
            });
            if (requests == null || !requests.Any())
            {
                return BadRequest(new
                {
                    statusCode = 400,
                    message = "Request payload cannot be null or empty.",
                    statusRemarks = "Invalid or Empty Payload"
                });
            }

            var responseList = new ConcurrentBag<object>();

            var tasks = requests.Select(async req =>
            {
                string operation = req?.Operation ?? "Unknown";
                string id = req?.Id?.ToString() ?? Guid.NewGuid().ToString();
                var resultArray = new List<ChangeLogResponse>();

                try
                {
                    if (req.Changes == null || !req.Changes.Any())
                    {
                        resultArray.Add(new ChangeLogResponse
                        {
                            ChangeType = "Unknown",
                            Operation = operation,
                            IsActive = false,
                            StatusRemarks = "Invalid Request",
                            Timestamp = DateTime.UtcNow
                        });
                    }
                    else
                    {
                        // Call your service here if required
                        var dbResults = await service.SaveHierarchyChangesAsync(req);

                        // Mock / derived success per ChangeType
                        foreach (var change in req.Changes)
                        {
                            resultArray.Add(new ChangeLogResponse
                            {
                                ChangeType = change.ChangeType ?? "Unknown",
                                Operation = operation,
                                IsActive = true,
                                StatusRemarks = "Success",
                                Timestamp = DateTime.UtcNow
                            });
                        }
                    }

                    responseList.Add(new
                    {
                        id,
                        operation,
                        results = resultArray
                    });
                }
                catch (Exception ex)
                {
                    // Try to detect ChangeType from request if available
                    string changeType = req?.Changes?.FirstOrDefault()?.ChangeType ?? "Unknown";

                    resultArray.Add(new ChangeLogResponse
                    {
                        ChangeType = changeType,
                        Operation = operation,
                        IsActive = false,
                        StatusRemarks = $"Failed: {ex.Message}",
                        Timestamp = DateTime.UtcNow
                    });

                    responseList.Add(new
                    {
                        id,
                        operation,
                        results = resultArray
                    });
                }
            });

            await Task.WhenAll(tasks);

            // summary
            var allResults = responseList
                .SelectMany(r => ((IEnumerable<ChangeLogResponse>)((dynamic)r).results))
                .ToList();

            var summary = new
            {
                totalRequests = requests.Count(),
                successCount = allResults.Count(r => r.StatusRemarks.Equals("Success", StringComparison.OrdinalIgnoreCase)),
                //noChangeCount = allResults.Count(r => r.StatusRemarks.Equals("No Change", StringComparison.OrdinalIgnoreCase)),
                failedCount = allResults.Count(r => r.StatusRemarks.StartsWith("Failed", StringComparison.OrdinalIgnoreCase)),
                invalidCount = allResults.Count(r => r.StatusRemarks.Equals("Invalid Request", StringComparison.OrdinalIgnoreCase))
            };

            return Ok(new
            {
                statusCode = 200,
                requestId,
                status = "RECEIVED",
                summary,
                details = responseList
            });
        }
        //New Version of Hierarchy - Object array with Async
        [Obsolete(message: "Please refer to version V3")]
        [HttpPost("api/v2/AssetMgmt/integration/changelog/async/hierarchy")]
        public async Task<IActionResult> SaveHierarchyChangesAsyncV2([FromBody] IEnumerable<HierarchyChangeRequest> requests)
        {
            string requestId = Guid.NewGuid().ToString();
            return Ok(new
            {
                statusCode = 200,
                requestId,
                status = "RECEIVED",
                summary="",
                details = ""
            });
            Stopwatch ab = new Stopwatch();

            ab.Start();

            if (requests == null || !requests.Any())
            {
                return BadRequest(new
                {
                    statusCode = 400,
                    message = "Request payload cannot be null or empty.",
                    statusRemarks = "Invalid or Empty Payload"
                });
            }

            var responseList = new ConcurrentBag<object>();

            var tasks = requests.Select(async req =>
            {
                string operation = req?.Operation ?? "Unknown";
                string id = req?.Id?.ToString() ?? Guid.NewGuid().ToString();
                var resultArray = new List<ChangeLogResponse>();

                try
                {
                    if (req.Changes == null || !req.Changes.Any())
                    {
                        resultArray.Add(new ChangeLogResponse
                        {
                            ChangeType = "Unknown",
                            Operation = operation,
                            IsActive = false,
                            StatusRemarks = "Invalid Request",
                            Timestamp = DateTime.UtcNow
                        });
                    }
                    else
                    {



                        // Call your service here if required
                        var dbResults = await service.SaveHierarchyChangesAsyncV2(req);

                        // Mock / derived success per ChangeType
                        foreach (var change in dbResults)
                        {
                            resultArray.Add(new ChangeLogResponse
                            {
                                ChangeType = change.ChangeType ?? "Unknown",
                                Operation = operation,
                                IsActive = true,
                                StatusRemarks = change.StatusRemarks,
                                Timestamp = DateTime.UtcNow
                            });
                        }

                    }

                    responseList.Add(new
                    {
                        id,
                        operation,
                        results = resultArray
                    });
                }
                catch (Exception ex)
                {
                    // Try to detect ChangeType from request if available
                    string changeType = req?.Changes?.FirstOrDefault()?.ChangeType ?? "Unknown";

                    resultArray.Add(new ChangeLogResponse
                    {
                        ChangeType = changeType,
                        Operation = operation,
                        IsActive = false,
                        StatusRemarks = $"Failed: {ex.Message}",
                        Timestamp = DateTime.UtcNow
                    });

                    responseList.Add(new
                    {
                        id,
                        operation,
                        results = resultArray
                    });
                }
            });

            await Task.WhenAll(tasks);

            // summary
            var allResults = responseList
                .SelectMany(r => ((IEnumerable<ChangeLogResponse>)((dynamic)r).results))
                .ToList();

            var summary = new
            {
                totalRequests = requests.Count(),
                successCount = allResults.Count(r => r.StatusRemarks.Equals("Success", StringComparison.OrdinalIgnoreCase)),
                //noChangeCount = allResults.Count(r => r.StatusRemarks.Equals("No Change", StringComparison.OrdinalIgnoreCase)),
                failedCount = allResults.Count(r => r.StatusRemarks.StartsWith("Failed", StringComparison.OrdinalIgnoreCase)),
                invalidCount = allResults.Count(r => r.StatusRemarks.Equals("Invalid Request", StringComparison.OrdinalIgnoreCase))
            };


            ab.Stop();
            Console.WriteLine(ab.ElapsedMilliseconds);

            return Ok(new
            {
                statusCode = 200,
                requestId,
                status = "RECEIVED",
                summary,
                details = responseList
            });
        }

        /// <summary>
        /// Save Hierarchy For Office, Network with Meter Sync Async
        /// </summary>
        /// <param name="requests"></param>
        /// <returns></returns>
        //[AllowAnonymous]
        [HttpPost("api/v3/AssetMgmt/integration/changelog/async/hierarchy")]
        public async Task<IActionResult> SyncHierarchyForOfficeNetworkWithMeterAsync([FromBody] IEnumerable<HierarchyChangeRequestModel> requests)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(HierarchyValidation.BuildDynamicErrorResponse(ModelState.Where(m => m.Value.Errors.Any()).ToList(), requests));
            }
            try
            {
                //logger.LogInformation("Received hierarchy change request | RequestId: | Payload: {Payload}",
                //  JsonSerializer.Serialize(requests));
                var responseList = new ConcurrentBag<object>();
                var tasks = requests.Select(async req =>
                {
                    responseList.Add(await service.SaveHierarchyChangesAsyncV3(req));
                });

                await Task.WhenAll(tasks);

                // summary
                //var allResults = responseList
                //    .SelectMany(r => ((IEnumerable<ChangeLogResponse>)((dynamic)r).results))
                //    .ToList();

                //var summary = new
                //{
                //    totalRequests = requests.Count(),
                //    successCount = allResults.Count(r => r.StatusRemarks.Equals("Success", StringComparison.OrdinalIgnoreCase)),
                //    //noChangeCount = allResults.Count(r => r.StatusRemarks.Equals("No Change", StringComparison.OrdinalIgnoreCase)),
                //    failedCount = allResults.Count(r => r.StatusRemarks.StartsWith("Failed", StringComparison.OrdinalIgnoreCase)),
                //    invalidCount = allResults.Count(r => r.StatusRemarks.Equals("Invalid Request", StringComparison.OrdinalIgnoreCase))
                //};

                return Ok(new
                {
                    statusCode = 200,
                    status = "RECEIVED",
                    //summary,
                    details = responseList
                });
            }
            catch (Exception ex)
            {
                var statusRemarks = "Failed";
                logger.LogError(ex, "Error processing hierarchy changes | RequestId:");

                return StatusCode(500, new
                {
                    statusCode = 500,
                    message = "An error occurred while processing the request. " +
                              (ex?.ToString()),
                    statusRemarks
                });
            }
        }

        [HttpGet("generate")]
        public IActionResult GenerateJwtToken()
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("qwertyuioplkjhgfdsazxcvbnmqwertlkjfdslkjflksjfklsjfklsjdflskjflyuioplkjhgfdsazxcvbnmmnbv"));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
            new Claim(JwtRegisteredClaimNames.Sub, "test-user"),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

            var token = new JwtSecurityToken(
                issuer: "assetmanagement-api",
                audience: "assetmanagement-api",
                claims: claims,
                expires: DateTime.Now.AddMinutes(60),
                signingCredentials: credentials);

            string tokenString = new JwtSecurityTokenHandler().WriteToken(token);

            return Ok(new { token = tokenString });
        }

        [Authorize(AuthenticationSchemes = "SimpleJwt")]
        [HttpPost]
        [Route("api/AssetMgmt/intergation/hierarchySync")]
        public IActionResult HierarchyChanges([FromBody] HierarchyChangeRequestSync request)
        {
            string requestId = request?.Dtcfdr ?? Guid.NewGuid().ToString();
            string statusRemarks = "Received";

            try
            {
                logger.LogInformation("Received hierarchy change request | RequestId: {RequestId} | Payload: {Payload}",
                    requestId, JsonSerializer.Serialize(request));

                // Initial validation
                if (request == null)
                {
                    statusRemarks = "Invalid Request";
                    return BadRequest(new
                    {
                        statusCode = 400,
                        message = "Request payload cannot be null.",
                        statusRemarks
                    });
                }

                if (string.IsNullOrWhiteSpace(request.Dtcfdr))
                {
                    statusRemarks = "Missing Dtcfdr";
                    return BadRequest(new
                    {
                        statusCode = 400,
                        message = "Request Dtcfdr is required.",
                        statusRemarks
                    });
                }

                if (string.IsNullOrWhiteSpace(request.OfficeHierarchy))
                {
                    statusRemarks = "Missing OfficeHierarchy";
                    return BadRequest(new
                    {
                        statusCode = 400,
                        message = "OfficeHierarchy is required.",
                        statusRemarks
                    });
                }
                List<ChangeLogResponse> changeLogs = service.HierarchyChangesSync(request);

                if (changeLogs == null || !changeLogs.Any())
                {
                    statusRemarks = "No Changes";
                    return BadRequest(new
                    {
                        statusCode = 400,
                        message = "No changes were applied. Data might be identical or already updated.",
                        statusRemarks
                    });
                }

                bool containsHierarchyRemark = changeLogs.Any(cl => !string.IsNullOrEmpty(cl.StatusRemarks) && cl.StatusRemarks.Contains("Office Hierarchy not found"));

                if (!containsHierarchyRemark)
                {
                    statusRemarks = "Success";
                    logger.LogInformation("Hierarchy changes saved successfully | RequestId: {RequestId}", requestId);
                    return Ok(new
                    {
                        statusRemarks,
                        message = "Hierarchy changes processed successfully."
                    });
                }
                else
                {
                    statusRemarks = "Failed";
                    logger.LogInformation("Hierarchy changes saved Failed | RequestId: {RequestId}", requestId);
                    return BadRequest(new
                    {
                        statusCode = 400,
                        message = "Office Hierarchy not found!!!",
                        statusRemarks

                    });
                }



            }
            catch (Exception ex)
            {
                statusRemarks = "Failed";
                logger.LogError(ex, "Error processing hierarchy changes | RequestId: {RequestId}", requestId);

                return StatusCode(500, new
                {
                    statusCode = 500,
                    message = "An error occurred while processing the request. " +
                              (ex?.ToString().Length > 200 ? ex.ToString().Substring(0, 200) + "..." : ex?.ToString()),
                    statusRemarks
                });
            }
        }


    }
}