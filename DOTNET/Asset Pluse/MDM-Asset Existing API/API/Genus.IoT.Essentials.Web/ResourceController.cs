using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Data;
using System.Text;
using System.Text.Json;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Logging;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Npgsql;
using IResourceService = Genus.IoT.Essentials.Services.IResourceService;

namespace Genus.IoT.Essentials.Web
{
    public class ResourceController : ApplicationController
    {
        private IResourceService ResourceService { get; }
        private ILogger Logger { get; }

        protected ResourceController(IResourceService service, ApplicationUser user,
            IConfiguration configuration, ILogger logger)
            : base(service as IContextBoundService, user, configuration, logger)
        {
            ResourceService = service;
            Logger = logger;
        }
        protected IActionResult GetList(RangeRequest rangeRequest)
        {
            DataTable dataTable = ResourceService.GetList(rangeRequest);

            ImportPartialView importPartialView = BuildImportPartialView();
            DataGridPartialView gridPartialView = BuildGridPartialView(rangeRequest, dataTable);

            View view = new View()
            {
                Import = importPartialView,
                DataGrid = gridPartialView
            };

            return PackageAsPartialView(rangeRequest, view);
        }
        protected IActionResult GetMCOResyncList(RangeRequest request, bool download = false, string format = "xls")
        {
            DataTable dataTable = ResourceService.GetMCOList(request);

            ImportPartialView importPartialView = BuildImportPartialView();
            DataGridPartialView gridPartialView = BuildGridPartialView(request, dataTable);

            View view = new View()
            {
                Import = importPartialView,
                DataGrid = gridPartialView
            };

            return PackageAsPartialView(request, view);
        }
        protected IActionResult GetNSCList(RangeRequest rangeRequest,string type,string p_offhierarchy, string p_offhierarchy_name)
        {
            DataTable dataTable = ResourceService.GetNSCList(rangeRequest, type, p_offhierarchy, p_offhierarchy_name);

            ImportPartialView importPartialView = BuildImportPartialView();
            DataGridPartialView gridPartialView = BuildGridPartialView(rangeRequest, dataTable);

            View view = new View()
            {
                Import = importPartialView,
                DataGrid = gridPartialView
            };

            return PackageAsPartialView(rangeRequest, view);
        }
        protected IActionResult GetErrorList(RangeRequest rangeRequest)
        {
            DataTable dataTable = ResourceService.GetErrorList(rangeRequest);

            ImportPartialView importPartialView = BuildImportPartialView();
            DataGridPartialView gridPartialView = BuildGridPartialView(rangeRequest, dataTable);

            View view = new View()
            {
                Import = importPartialView,
                DataGrid = gridPartialView
            };

            return PackageAsPartialView(rangeRequest, view);
        }
        protected IActionResult GetErrorListSM(RangeRequest rangeRequest)
        {
            DataTable dataTable = ResourceService.GetErrorListSM(rangeRequest);

            ImportPartialView importPartialView = BuildImportPartialView();
            DataGridPartialView gridPartialView = BuildGridPartialView(rangeRequest, dataTable);

            View view = new View()
            {
                Import = importPartialView,
                DataGrid = gridPartialView
            };

            return PackageAsPartialView(rangeRequest, view);
        }
        protected IActionResult GetListSm(RangeRequest rangeRequest)
        {
            DataTable dataTable = ResourceService.GetListSm(rangeRequest);

            ImportPartialView importPartialView = BuildImportPartialView();
            DataGridPartialView gridPartialView = BuildGridPartialView(rangeRequest, dataTable);

            View view = new View()
            {
                Import = importPartialView,
                DataGrid = gridPartialView
            };

            return PackageAsPartialView(rangeRequest, view);
        }
        protected virtual ImportPartialView BuildImportPartialView()
        {
            return null;
        }
        protected virtual DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            Paging pagination = new Paging();
            pagination.PageSize = rangeRequest.End.Value - rangeRequest.Start.Value + 1;
            pagination.TotalRecords = rangeRequest.TotalRecords.HasValue ? rangeRequest.TotalRecords.Value : 0;
            pagination.CurrentPage = (rangeRequest.Start.Value / pagination.PageSize) + 1;
            if (!String.IsNullOrWhiteSpace(TenantConfiguration?.OrgConfig?.CultureInfo?.DateTimeFormats?.FullDateTimePattern))
            {
                dataTable.ExtendedProperties["fullDateTimeFormat"] = TenantConfiguration.OrgConfig.CultureInfo.DateTimeFormats.FullDateTimePattern;
            }
            DataGridPartialView dataGridView = DataGridPartialView.Build(dataTable, paging: pagination, options: options, actions: actions);
            return dataGridView;
        }

        protected virtual IActionResult AddResource_MSEDCL(Object entity, string operation = null)
        {
            IActionResult result = null;
            string identity = null;
            OperationStatus status = OperationStatus.Success;
            string[] errorMessages = null;
            RequestContext requestContext = GetRequestContextInstance();
            Dictionary<string, object> parameters = new Dictionary<string, object>();
            parameters.Add("Entity", entity);
            try
            {
                identity = ResourceService.AddInitialMaster_MSEDCL(requestContext, operation, parameters);
                result = PackageAsAddResponse(identity, status, null);
            }
            catch (Exception exception)
            {
                string errorMessage = $"Unexpected error while executing the request";
                result = PackageAsServerErrorResponse(errorMessage);
            }

            return result;
        }
        protected virtual RangeRequest BuildRangeRequest(string filterAsBase64JsonString,
            Int32? start = null, Int32? end = null, Int32? totalRecords = null,
            Dictionary<string, string> search = null, Dictionary<string, Object> filters = null)
        {
            RangeRequest rangeRequest = null;

            if (!String.IsNullOrWhiteSpace(filterAsBase64JsonString))
            {
                string decodedJson = Encoding.UTF8.GetString(Convert.FromBase64String(filterAsBase64JsonString));
                rangeRequest = JsonConvert.DeserializeObject<RangeRequest>(decodedJson);

                if (rangeRequest.Filters is not null)
                {
                    foreach (var parameter in rangeRequest.Filters)
                    {
                        if (parameter.Value is JsonElement && parameter.Value is not null)
                        {
                            rangeRequest.Filters[parameter.Key] = GetValueFromJson(parameter.Key, parameter.Value);
                        }
                    }
                }
            }
            else
            {
                rangeRequest = new RangeRequest(start, end, totalRecords, search, filters);
            }
            return rangeRequest;
        }
        //protected virtual IActionResult AddResource(Object entity, string operation = null)
        //{
        //    IActionResult result = null;
        //    string identity = null;
        //    OperationStatus status = OperationStatus.Success;
        //    string[] errorMessages = null;

        //    RequestContext requestContext = GetRequestContextInstance();
        //    Dictionary<string, object> parameters = new Dictionary<string, object>
        //     {
        //        { "Entity", entity }
        //     };

        //    try
        //    {
        //        identity = ResourceService.Add(requestContext, operation, parameters);
        //        result = PackageAsAddResponse(identity, status, null);
        //    }
        //    catch (ServiceValidationException exception)
        //    {
        //        status = OperationStatus.ValidationFailure;
        //        errorMessages = exception.ValidationErrors;
        //        result = PackageAsBadResponse(identity, status, errorMessages);
        //    }
        //    catch (Npgsql.PostgresException pgException)
        //    {
        //        Error error = new Error()
        //        {
        //            MessageID = requestContext.TransactionUniqueID,
        //            ReportingProcessLogical = Title,
        //            ProcessingStage = "Adding New Resource",
        //            InterpretedErrorMessage = "Error adding a new resource",
        //            Exception = pgException
        //        };
        //        Logger.Error(error);
        //        string postgresErrorMessage = pgException.MessageText;
        //        string severity = pgException.Severity;
        //        string sqlState = pgException.SqlState;
        //        string detail = pgException.Detail;
        //        string schemaName = pgException.SchemaName;
        //        string tableName = pgException.TableName;
        //        string constraintName = pgException.ConstraintName;
        //        string errorMessage = $"Unexpected error while executing the request, please retry after sometime. " +
        //                              $"If you have already retried, please contact administrator with id: {requestContext.TransactionUniqueID}";
        //        if (ApplicationUser.IsDebuggingEnabled)
        //        {
        //            errorMessage += Environment.NewLine + Environment.NewLine + "Debugging Details";
        //            errorMessage += Environment.NewLine + $"Postgres Error: {postgresErrorMessage}";
        //            errorMessage += Environment.NewLine + $"Severity: {severity}, SqlState: {sqlState}, Detail: {detail}, Schema: {schemaName}, Table: {tableName}, Constraint: {constraintName}";
        //            errorMessage += Environment.NewLine + error.ToString();
        //        }
        //        status = OperationStatus.Failure;
        //        //result = PackageAsServerErrorResponse(errorMessage);
        //        result = PackageAsBadResponse(identity, status, errorMessages);
        //    }
        //    catch (Exception exception)
        //    {
        //        Error error = new Error()
        //        {
        //            MessageID = requestContext.TransactionUniqueID,
        //            ReportingProcessLogical = Title,
        //            ProcessingStage = "Adding New Resource",
        //            InterpretedErrorMessage = "Error adding a new resource",
        //            Exception = exception
        //        };

        //        Logger.Error(error);

        //        string errorMessage = "Unexpected error while executing the request. If the issue persists, please contact the administrator with the following ID: " + requestContext.TransactionUniqueID;

        //        if (ApplicationUser.IsDebuggingEnabled)
        //        {
        //            errorMessage += "\\nDebugging Details:\n" + error.ToString();
        //            status = OperationStatus.Failure;
        //            // Check if InnerException is a PostgresException
        //            // Check if InnerException is a PostgresException
        //            if (exception.InnerException is Npgsql.PostgresException pgException)
        //            {
        //                // Extract necessary information from the PostgresException
        //                string postgresErrorMessage = pgException.MessageText;
        //                string severity = pgException.Severity;
        //                string sqlState = pgException.SqlState;
        //                string detail = pgException.Detail;
        //                string schemaName = pgException.SchemaName;
        //                string tableName = pgException.TableName;
        //                string constraintName = pgException.ConstraintName;

        //                // Build a custom error message
        //                errorMessage += "Genus.IoT.Essentials.Logging.Error\n" +
        //                               $"Postgres Error: {postgresErrorMessage}\n" +
        //                               $"Severity: {severity}\n" +
        //                               $"SqlState: {sqlState}\n" +
        //                               $"Detail: Detail redacted as it may contain sensitive data.\n" +
        //                               $"Schema: {schemaName}\n" +
        //                               $"Table: {tableName}\n" +
        //                               $"Constraint: {constraintName}";

        //                // Check if the error is due to a duplicate key constraint
        //                if (sqlState == "23505" && !string.IsNullOrEmpty(constraintName))
        //                {
        //                    errorMessage = "Unexpected error while executing the request. " +
        //                                   "Debugging Details: " +
        //                                   "A duplicate entry was found in the database. Please check the input data for duplicates. " +
        //                                   $"Affected Table: {tableName} " +
        //                                   $"Affected Constraint: {constraintName}";
        //                }
        //            }
        //        }
        //        //result = PackageAsServerErrorResponse(errorMessage);
        //        result = PackageAsBadResponse(identity, status, errorMessage.Split(new[] { "; " }, StringSplitOptions.None));
        //    }
        //    return result;
        //}


        protected virtual IActionResult AddResource(Object entity, string operation = null)
        {
            IActionResult result = null;
            string identity = null;
            OperationStatus status = OperationStatus.Success;
            string[] errorMessages = null;

            RequestContext requestContext = GetRequestContextInstance();

            Dictionary<string, object> parameters = new Dictionary<string, object>
    {
        { "Entity", entity }
    };

            try
            {
                identity = ResourceService.Add(requestContext, operation, parameters);

                result = PackageAsAddResponse(identity, status, null);
            }

            // ================================
            // Validation Errors (Business Logic)
            // ================================
            catch (ServiceValidationException exception)
            {
                status = OperationStatus.ValidationFailure;

                errorMessages = exception.ValidationErrors;

                result = PackageAsBadResponse(identity, status, errorMessages);
            }

            // ================================
            // Direct PostgreSQL Exception
            // ================================
            catch (Npgsql.PostgresException pgException)
            {
                Error error = new Error()
                {
                    MessageID = requestContext.TransactionUniqueID,
                    ReportingProcessLogical = Title,
                    ProcessingStage = "Adding New Resource",
                    InterpretedErrorMessage = "Error adding a new resource",
                    Exception = pgException
                };

                Logger.Error(error);

                string postgresErrorMessage = pgException.MessageText;
                string severity = pgException.Severity;
                string sqlState = pgException.SqlState;
                string detail = pgException.Detail;
                string schemaName = pgException.SchemaName;
                string tableName = pgException.TableName;
                string constraintName = pgException.ConstraintName;

                string errorMessage =
                    $"Unexpected error while executing the request, please retry after sometime. " +
                    $"If you have already retried, please contact administrator with id: {requestContext.TransactionUniqueID}";

                // Show debugging details only if debugging is enabled
                if (ApplicationUser.IsDebuggingEnabled)
                {
                    errorMessage += Environment.NewLine + Environment.NewLine + "Debugging Details";
                    errorMessage += Environment.NewLine + $"Postgres Error: {postgresErrorMessage}";
                    errorMessage += Environment.NewLine +
                                    $"Severity: {severity}, SqlState: {sqlState}, Detail: {detail}, Schema: {schemaName}, Table: {tableName}, Constraint: {constraintName}";
                    errorMessage += Environment.NewLine + error.ToString();
                }

                status = OperationStatus.Failure;

                // SAFETY: ensure errorMessages is not null
                errorMessages = new[] { errorMessage };

                result = PackageAsBadResponse(identity, status, errorMessages);
            }

            // ================================
            // Generic Exception Handling
            // ================================
            catch (Exception exception)
            {
                // SPECIAL HANDLING FOR COMPLETED TRANSACTION ERROR
                // This happens when code tries to reuse a committed/rolledback transaction.
                if (exception is InvalidOperationException &&
                    exception.Message.Contains("This NpgsqlTransaction has completed"))
                {
                    status = OperationStatus.Failure;

                    string safeMessage =
                        "Meter already installed or request already processed. Please verify before retrying.";

                    result = PackageAsBadResponse(identity, status, new[] { safeMessage });

                    return result;
                }

                Error error = new Error()
                {
                    MessageID = requestContext.TransactionUniqueID,
                    ReportingProcessLogical = Title,
                    ProcessingStage = "Adding New Resource",
                    InterpretedErrorMessage = "Error adding a new resource",
                    Exception = exception
                };

                Logger.Error(error);

                string errorMessage =
                    "Unexpected error while executing the request. If the issue persists, please contact the administrator with the following ID: "
                    + requestContext.TransactionUniqueID;

                if (ApplicationUser.IsDebuggingEnabled)
                {
                    string exceptionDetail = exception.InnerException?.Message ?? exception.Message;

                    errorMessage += Environment.NewLine +
                                    $"Error: {exceptionDetail}";

                    status = OperationStatus.Failure;

                    // ======================================
                    // IMPORTANT:
                    // Sometimes PostgresException is wrapped
                    // inside another Exception.
                    // So we check both Exception and InnerException.
                    // ======================================

                    Npgsql.PostgresException pgException = null;

                    if (exception is Npgsql.PostgresException)
                        pgException = (Npgsql.PostgresException)exception;
                    else if (exception.InnerException is Npgsql.PostgresException)
                        pgException = (Npgsql.PostgresException)exception.InnerException;

                    if (pgException != null)
                    {
                        string postgresErrorMessage = pgException.MessageText;
                        string severity = pgException.Severity;
                        string sqlState = pgException.SqlState;
                        string schemaName = pgException.SchemaName;
                        string tableName = pgException.TableName;
                        string constraintName = pgException.ConstraintName;

                        errorMessage +=
                            "\n\nPostgres Error Details\n" +
                            $"Postgres Error: {postgresErrorMessage}\n" +
                            $"Severity: {severity}\n" +
                            $"SqlState: {sqlState}\n" +
                            $"Schema: {schemaName}\n" +
                            $"Table: {tableName}\n" +
                            $"Constraint: {constraintName}";

                        // Handle duplicate key error
                        if (sqlState == "23505" && !string.IsNullOrEmpty(constraintName))
                        {
                            errorMessage =
                                "Duplicate entry detected in the database. " +
                                $"Affected Table: {tableName}. " +
                                $"Constraint: {constraintName}. " +
                                "Please verify the input data.";
                        }
                    }
                }

                // SAFETY: always ensure message array is created
                result = PackageAsBadResponse(identity, status,
                    errorMessage.Split(new[] { "; " }, StringSplitOptions.None));
            }

            return result;
        }

        //protected virtual IActionResult AddResource(Object entity, string operation = null)
        //{
        //    IActionResult result = null;
        //    string identity = null;
        //    OperationStatus status = OperationStatus.Success;
        //    string[] errorMessages = null;

        //    RequestContext requestContext = GetRequestContextInstance();
        //    Dictionary<string, object> parameters = new Dictionary<string, object>
        //    {
        //       { "Entity", entity }
        //    };

        //    try
        //    {
        //        identity = ResourceService.Add(requestContext, operation, parameters);
        //        result = PackageAsAddResponse(identity, status, null);
        //    }
        //    //Validation Errors (Business Logic)
        //    catch (ServiceValidationException exception)
        //    {
        //        status = OperationStatus.ValidationFailure;
        //        errorMessages = exception.ValidationErrors;
        //        result = PackageAsBadResponse(identity, status, errorMessages);
        //    }
        //    // Direct PostgreSQL Exception
        //    catch (Npgsql.PostgresException pgException)
        //    {
        //        Error error = new Error()
        //        {
        //            MessageID = requestContext.TransactionUniqueID,
        //            ReportingProcessLogical = Title,
        //            ProcessingStage = "Adding New Resource",
        //            InterpretedErrorMessage = "Error adding a new resource",
        //            Exception = pgException
        //        };
        //        Logger.Error(error);
        //        string postgresErrorMessage = pgException.MessageText;
        //        string severity = pgException.Severity;
        //        string sqlState = pgException.SqlState;
        //        string detail = pgException.Detail;
        //        string schemaName = pgException.SchemaName;
        //        string tableName = pgException.TableName;
        //        string constraintName = pgException.ConstraintName;
        //        string errorMessage = $"Unexpected error while executing the request, please retry after sometime. " +
        //                              $"If you have already retried, please contact administrator with id: {requestContext.TransactionUniqueID}";
        //        if (ApplicationUser.IsDebuggingEnabled)
        //        {
        //            errorMessage += Environment.NewLine + Environment.NewLine + "Debugging Details";
        //            errorMessage += Environment.NewLine + $"Postgres Error: {postgresErrorMessage}";
        //            errorMessage += Environment.NewLine + $"Severity: {severity}, SqlState: {sqlState}, Detail: {detail}, Schema: {schemaName}, Table: {tableName}, Constraint: {constraintName}";
        //            errorMessage += Environment.NewLine + error.ToString();
        //        }
        //        status = OperationStatus.Failure;
        //        //result = PackageAsServerErrorResponse(errorMessage);
        //        result = PackageAsBadResponse(identity, status, errorMessages);
        //    }
        //    // Generic Exception Handling
        //    catch (Exception exception)
        //    {
        //        // SPECIAL HANDLING FOR COMPLETED TRANSACTION ERROR
        //        // This happens when code tries to reuse a committed/rolledback transaction.
        //        if (exception is InvalidOperationException &&
        //            exception.Message.Contains("This NpgsqlTransaction has completed"))
        //        {
        //            status = OperationStatus.Failure;

        //            string safeMessage = "Meter already installed or request already processed. Please verify before retrying.";

        //            result = PackageAsBadResponse(identity, status, new[] { safeMessage });

        //            return result;
        //        }

        //        Error error = new Error()
        //        {
        //            MessageID = requestContext.TransactionUniqueID,
        //            ReportingProcessLogical = Title,
        //            ProcessingStage = "Adding New Resource",
        //            InterpretedErrorMessage = "Error adding a new resource",
        //            Exception = exception
        //        };

        //        Logger.Error(error);

        //        string errorMessage = "Unexpected error while executing the request. If the issue persists, please contact the administrator with the following ID: " + requestContext.TransactionUniqueID;

        //        if (ApplicationUser.IsDebuggingEnabled)
        //        {
        //            errorMessage += "\\nDebugging Details:\n" + error.ToString();
        //            status = OperationStatus.Failure;
        //            // Check if InnerException is a PostgresException
        //            // Check if InnerException is a PostgresException
        //            if (exception.InnerException is Npgsql.PostgresException pgException)
        //            {
        //                // Extract necessary information from the PostgresException
        //                string postgresErrorMessage = pgException.MessageText;
        //                string severity = pgException.Severity;
        //                string sqlState = pgException.SqlState;
        //                string detail = pgException.Detail;
        //                string schemaName = pgException.SchemaName;
        //                string tableName = pgException.TableName;
        //                string constraintName = pgException.ConstraintName;

        //                // Build a custom error message
        //                errorMessage += "Genus.IoT.Essentials.Logging.Error\n" +
        //                               $"Postgres Error: {postgresErrorMessage}\n" +
        //                               $"Severity: {severity}\n" +
        //                               $"SqlState: {sqlState}\n" +
        //                               $"Detail: Detail redacted as it may contain sensitive data.\n" +
        //                               $"Schema: {schemaName}\n" +
        //                               $"Table: {tableName}\n" +
        //                               $"Constraint: {constraintName}";

        //                // Check if the error is due to a duplicate key constraint
        //                if (sqlState == "23505" && !string.IsNullOrEmpty(constraintName))
        //                {
        //                    errorMessage = "Unexpected error while executing the request. " +
        //                                   "Debugging Details: " +
        //                                   "A duplicate entry was found in the database. Please check the input data for duplicates. " +
        //                                   $"Affected Table: {tableName} " +
        //                                   $"Affected Constraint: {constraintName}";
        //                }
        //            }
        //        }
        //        //result = PackageAsServerErrorResponse(errorMessage);
        //        result = PackageAsBadResponse(identity, status, errorMessage.Split(new[] { "; " }, StringSplitOptions.None));
        //    }
        //    return result;
        //}


        protected virtual IActionResult MI_Add(Object entity, string operation = null)
        {

            IActionResult result = null;
            string identity = null;
            OperationStatus status = OperationStatus.Success;
            string[] errorMessages = null;

            RequestContext requestContext = GetRequestContextInstance();
            Dictionary<string, object> parameters = new Dictionary<string, object>
             {
                { "Entity", entity }
             };

            try
            {
                identity = ResourceService.MI_Add(requestContext, operation, parameters);
                result = PackageAsAddResponse(identity, status, null);
            }
            catch (ServiceValidationException exception)
            {
                status = OperationStatus.ValidationFailure;
                errorMessages = exception.ValidationErrors;
                result = PackageAsBadResponse(identity, status, errorMessages);
            }
            catch (Npgsql.PostgresException pgException)
            {
                Error error = new Error()
                {
                    MessageID = requestContext.TransactionUniqueID,
                    ReportingProcessLogical = Title,
                    ProcessingStage = "Adding New Resource",
                    InterpretedErrorMessage = "Error adding a new resource",
                    Exception = pgException
                };

                Logger.Error(error);

                string postgresErrorMessage = pgException.MessageText;
                string severity = pgException.Severity;
                string sqlState = pgException.SqlState;
                string detail = pgException.Detail;
                string schemaName = pgException.SchemaName;
                string tableName = pgException.TableName;
                string constraintName = pgException.ConstraintName;

                string errorMessage = $"Unexpected error while executing the request, please retry after sometime. " +
                                      $"If you have already retried, please contact administrator with id: {requestContext.TransactionUniqueID}";

                if (ApplicationUser.IsDebuggingEnabled)
                {
                    errorMessage += Environment.NewLine + Environment.NewLine + "Debugging Details";
                    errorMessage += Environment.NewLine + $"Postgres Error: {postgresErrorMessage}";
                    errorMessage += Environment.NewLine + $"Severity: {severity}, SqlState: {sqlState}, Detail: {detail}, Schema: {schemaName}, Table: {tableName}, Constraint: {constraintName}";
                    errorMessage += Environment.NewLine + error.ToString();
                }
                status = OperationStatus.Failure;
                //result = PackageAsServerErrorResponse(errorMessage);
                result = PackageAsBadResponse(identity, status, errorMessages);
            }
            catch (Exception exception)
            {
                Error error = new Error()
                {
                    MessageID = requestContext.TransactionUniqueID,
                    ReportingProcessLogical = Title,
                    ProcessingStage = "Adding New Resource",
                    InterpretedErrorMessage = "Error adding a new resource",
                    Exception = exception
                };

                Logger.Error(error);

                string errorMessage = "Unexpected error while executing the request. If the issue persists, please contact the administrator with the following ID: " + requestContext.TransactionUniqueID;

                if (ApplicationUser.IsDebuggingEnabled)
                {
                    errorMessage += "\\nDebugging Details:\n" + error.ToString();
                    status = OperationStatus.Failure;
                    // Check if InnerException is a PostgresException
                    // Check if InnerException is a PostgresException
                    if (exception.InnerException is Npgsql.PostgresException pgException)
                    {
                        // Extract necessary information from the PostgresException
                        string postgresErrorMessage = pgException.MessageText;
                        string severity = pgException.Severity;
                        string sqlState = pgException.SqlState;
                        string detail = pgException.Detail;
                        string schemaName = pgException.SchemaName;
                        string tableName = pgException.TableName;
                        string constraintName = pgException.ConstraintName;

                        // Build a custom error message
                        errorMessage += "Genus.IoT.Essentials.Logging.Error\n" +
                                       $"Postgres Error: {postgresErrorMessage}\n" +
                                       $"Severity: {severity}\n" +
                                       $"SqlState: {sqlState}\n" +
                                       $"Detail: Detail redacted as it may contain sensitive data.\n" +
                                       $"Schema: {schemaName}\n" +
                                       $"Table: {tableName}\n" +
                                       $"Constraint: {constraintName}";

                        // Check if the error is due to a duplicate key constraint
                        if (sqlState == "23505" && !string.IsNullOrEmpty(constraintName))
                        {
                            errorMessage = "Unexpected error while executing the request. " +
                                           "Debugging Details: " +
                                           "A duplicate entry was found in the database. Please check the input data for duplicates. " +
                                           $"Affected Table: {tableName} " +
                                           $"Affected Constraint: {constraintName}";
                        }
                    }
                }
                //result = PackageAsServerErrorResponse(errorMessage);
                result = PackageAsBadResponse(identity, status, errorMessage.Split(new[] { "; " }, StringSplitOptions.None));
            }

            return result;
        }
        protected virtual IActionResult MSEDCL_AddResource(Object entity, string operation = null)
        {
            IActionResult result = null;
            string identity = null;
            OperationStatus status = OperationStatus.Success;
            string[] errorMessages = null;

            RequestContext requestContext = GetRequestContextInstance();
            Dictionary<string, object> parameters = new Dictionary<string, object>();
            parameters.Add("Entity", entity);

            try
            {
                identity = ResourceService.MSEDCL_Add(requestContext, operation, parameters);
                result = PackageAsAddResponse(identity, status, null);
            }
            catch (ServiceValidationException exception)
            {
                status = OperationStatus.ValidationFailure;
                errorMessages = exception.ValidationErrors;
                result = PackageAsBadResponse(identity, status, errorMessages);
            }
            catch (Exception exception)
            {
                Error error = new Error()
                {
                    MessageID = requestContext.TransactionUniqueID,
                    ReportingProcessLogical = Title,
                    ProcessingStage = "Adding New Resource",
                    InterpretedErrorMessage = "Error adding a new resource",
                    Exception = exception
                };

                Logger.Error(error);

                string errorMessage = "Unexpected error while executing the request. If the issue persists, please contact the administrator with the following ID: " + requestContext.TransactionUniqueID;

                if (ApplicationUser.IsDebuggingEnabled)
                {
                    errorMessage += "\\nDebugging Details:\n" + error.ToString();
                    status = OperationStatus.Failure;
                    // Check if InnerException is a PostgresException
                    // Check if InnerException is a PostgresException
                    if (exception.InnerException is Npgsql.PostgresException pgException)
                    {
                        // Extract necessary information from the PostgresException
                        string postgresErrorMessage = pgException.MessageText;
                        string severity = pgException.Severity;
                        string sqlState = pgException.SqlState;
                        string detail = pgException.Detail;
                        string schemaName = pgException.SchemaName;
                        string tableName = pgException.TableName;
                        string constraintName = pgException.ConstraintName;

                        // Build a custom error message
                        errorMessage += "Genus.IoT.Essentials.Logging.Error\n" +
                                       $"Postgres Error: {postgresErrorMessage}\n" +
                                       $"Severity: {severity}\n" +
                                       $"SqlState: {sqlState}\n" +
                                       $"Detail: Detail redacted as it may contain sensitive data.\n" +
                                       $"Schema: {schemaName}\n" +
                                       $"Table: {tableName}\n" +
                                       $"Constraint: {constraintName}";

                        // Check if the error is due to a duplicate key constraint
                        if (sqlState == "23505" && !string.IsNullOrEmpty(constraintName))
                        {
                            errorMessage = "Unexpected error while executing the request. " +
                                           "Debugging Details: " +
                                           "A duplicate entry was found in the database. Please check the input data for duplicates. " +
                                           $"Affected Table: {tableName} " +
                                           $"Affected Constraint: {constraintName}";
                        }
                    }
                }
                //result = PackageAsServerErrorResponse(errorMessage);
                result = PackageAsBadResponse(identity, status, errorMessage.Split(new[] { "; " }, StringSplitOptions.None));
            }

            return result;
        }

        protected virtual List<CreatedResult_MI> DTCmaster_Add(object entity, string operation = null)
        {
            string requestId = null;
            OperationStatus status = OperationStatus.Success;
            string description = null;
            List<ResponseArray1> responseArrayList = new List<ResponseArray1>();
            RequestContext requestContext = GetRequestContextInstance();
            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                { "Entity", entity }
            };

            try
            {
                responseArrayList = ResourceService.AddNew_DTCmaster(requestContext, operation, parameters);
                if (responseArrayList == null || responseArrayList.Count == 0)
                {
                    throw new Exception("No response received from the Add method.");
                }
            }
            catch (ServiceValidationException exception)
            {
                status = OperationStatus.ValidationFailure;
                description = string.Join(", ", exception.ValidationErrors);
                responseArrayList.Add(new ResponseArray1
                {
                    REQUEST_ID = requestId,
                    STATUS = "FAILED",
                    DESCRIPTION = description
                });
            }
            catch (Exception exception)
            {
                Error error = new Error()
                {
                    MessageID = requestContext.TransactionUniqueID,
                    ReportingProcessLogical = Title,
                    ProcessingStage = "Adding New Resource",
                    InterpretedErrorMessage = "Error adding a new resource",
                    Exception = exception
                };

                Logger.Error(error);

                string errorMessage = $"Unexpected error while executing the request, please retry after sometime. " +
                    $"If you have already retried, please contact administrator with id: {requestContext.TransactionUniqueID}";

                if (ApplicationUser.IsDebuggingEnabled)
                {
                    errorMessage += Environment.NewLine + Environment.NewLine + "Debugging Details";
                    errorMessage += Environment.NewLine + error.ToString();
                }

                responseArrayList.Add(new ResponseArray1
                {
                    REQUEST_ID = requestId,
                    STATUS = "FAILED",
                    DESCRIPTION = errorMessage
                });
            }

            return PackageAsAddResponseMI(responseArrayList);
        }
        private RequestContext GetRequestContextInstance()
        {
            return new RequestContext()
            {
                TransactionUniqueID = Guid.NewGuid().ToString(),
                TransactionTimestamp = DateTime.Now
            };
        }
        protected virtual List<CreatedResult_MI> Feedermaster_AddResource(Object entity, string operation = null)
        {
            string requestId = null;
            OperationStatus status = OperationStatus.Success;
            string description = null;
            List<ResponseArray1> responseArrayList = new List<ResponseArray1>();
            RequestContext requestContext = GetRequestContextInstance();
            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                { "Entity", entity }
            };
            try
            {
                responseArrayList = ResourceService.AddNew_Feedermaster(requestContext, operation, parameters);
                if (responseArrayList == null || responseArrayList.Count == 0)
                {
                    throw new Exception("No response received from the Add method.");
                }
            }
            catch (ServiceValidationException exception)
            {
                status = OperationStatus.ValidationFailure;
                description = string.Join(", ", exception.ValidationErrors);
                responseArrayList.Add(new ResponseArray1
                {
                    REQUEST_ID = requestId,
                    STATUS = "FAILED",
                    DESCRIPTION = description
                });
            }
            catch (Npgsql.PostgresException pgException)
            {
                Error error = new Error()
                {
                    MessageID = requestContext.TransactionUniqueID,
                    ReportingProcessLogical = Title,
                    ProcessingStage = "Adding New Resource",
                    InterpretedErrorMessage = "Error adding a new resource",
                    Exception = pgException
                };
                Logger.Error(error);

                string errorMessage = $"Unexpected error while executing the request, please retry after sometime. " +
                    $"If you have already retried, please contact administrator with id: {requestContext.TransactionUniqueID}";

                if (ApplicationUser.IsDebuggingEnabled)
                {
                    errorMessage += Environment.NewLine + Environment.NewLine + "Debugging Details";
                    errorMessage += Environment.NewLine + $"Postgres Error: {pgException.MessageText}";
                    errorMessage += Environment.NewLine + $"Severity: {pgException.Severity}, SqlState: {pgException.SqlState}, Detail: {pgException.Detail}, Schema: {pgException.SchemaName}, Table: {pgException.TableName}, Constraint: {pgException.ConstraintName}";
                    errorMessage += Environment.NewLine + error.ToString();
                }

                responseArrayList.Add(new ResponseArray1
                {
                    REQUEST_ID = requestId,
                    STATUS = "FAILED",
                    DESCRIPTION = errorMessage
                });
            }
            catch (Exception exception)
            {
                Error error = new Error()
                {
                    MessageID = requestContext.TransactionUniqueID,
                    ReportingProcessLogical = Title,
                    ProcessingStage = "Adding New Resource",
                    InterpretedErrorMessage = "Error adding a new resource",
                    Exception = exception
                };
                Logger.Error(error);
                string errorMessage = $"Unexpected error while executing the request, please retry after sometime. " +
                    $"If you have already retried, please contact administrator with id: {requestContext.TransactionUniqueID}";
                if (ApplicationUser.IsDebuggingEnabled)
                {
                    errorMessage += Environment.NewLine + Environment.NewLine + "Debugging Details";
                    errorMessage += Environment.NewLine + error.ToString();
                }
                responseArrayList.Add(new ResponseArray1
                {
                    REQUEST_ID = requestId,
                    STATUS = "FAILED",
                    DESCRIPTION = errorMessage
                });
            }
            return PackageAsAddResponseMI(responseArrayList);
        }
        protected virtual List<CreatedResult_MI> Substationmaster_AddResource(Object entity, string operation = null)
        {
            string requestId = null;
            OperationStatus status = OperationStatus.Success;
            string description = null;
            List<ResponseArray1> responseArrayList = new List<ResponseArray1>();
            RequestContext requestContext = GetRequestContextInstance();
            Dictionary<string, object> parameters = new Dictionary<string, object>
            {
                { "Entity", entity }
            };
            try
            {
                responseArrayList = ResourceService.AddNew_Substationmaster(requestContext, operation, parameters);
                if (responseArrayList == null || responseArrayList.Count == 0)
                {
                    throw new Exception("No response received from the Add method.");
                }
            }
            catch (ServiceValidationException exception)
            {
                status = OperationStatus.ValidationFailure;
                description = string.Join(", ", exception.ValidationErrors);
                responseArrayList.Add(new ResponseArray1
                {
                    REQUEST_ID = requestId,
                    STATUS = "FAILED",
                    DESCRIPTION = description
                });
            }
            catch (Npgsql.PostgresException pgException)
            {
                Error error = new Error()
                {
                    MessageID = requestContext.TransactionUniqueID,
                    ReportingProcessLogical = Title,
                    ProcessingStage = "Adding New Resource",
                    InterpretedErrorMessage = "Error adding a new resource",
                    Exception = pgException
                };
                Logger.Error(error);
                string errorMessage = $"Unexpected error while executing the request, please retry after sometime. " +
                    $"If you have already retried, please contact administrator with id: {requestContext.TransactionUniqueID}";
                if (ApplicationUser.IsDebuggingEnabled)
                {
                    errorMessage += Environment.NewLine + Environment.NewLine + "Debugging Details";
                    errorMessage += Environment.NewLine + $"Postgres Error: {pgException.MessageText}";
                    errorMessage += Environment.NewLine + $"Severity: {pgException.Severity}, SqlState: {pgException.SqlState}, Detail: {pgException.Detail}, Schema: {pgException.SchemaName}, Table: {pgException.TableName}, Constraint: {pgException.ConstraintName}";
                    errorMessage += Environment.NewLine + error.ToString();
                }
                responseArrayList.Add(new ResponseArray1
                {
                    REQUEST_ID = requestId,
                    STATUS = "FAILED",
                    DESCRIPTION = errorMessage
                });
            }
            catch (Exception exception)
            {
                Error error = new Error()
                {
                    MessageID = requestContext.TransactionUniqueID,
                    ReportingProcessLogical = Title,
                    ProcessingStage = "Adding New Resource",
                    InterpretedErrorMessage = "Error adding a new resource",
                    Exception = exception
                };
                Logger.Error(error);
                string errorMessage = $"Unexpected error while executing the request, please retry after sometime. " +
                    $"If you have already retried, please contact administrator with id: {requestContext.TransactionUniqueID}";
                if (ApplicationUser.IsDebuggingEnabled)
                {
                    errorMessage += Environment.NewLine + Environment.NewLine + "Debugging Details";
                    errorMessage += Environment.NewLine + error.ToString();
                }
                responseArrayList.Add(new ResponseArray1
                {
                    REQUEST_ID = requestId,
                    STATUS = "FAILED",
                    DESCRIPTION = errorMessage
                });
            }
            return PackageAsAddResponseMI(responseArrayList);
        }

    }
}