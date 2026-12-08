using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace Genus.IoT.Essentials.Services
{
    public abstract class ResourceService : ContextBoundService, IResourceService
    {
        protected ResourceService(ApplicationUser user, IConfiguration configuration)
            : base(user)
        {
        }
        #region GetListMethod
        public virtual DataTable GetList(RangeRequest rangeRequest)
        {
            DataTable desiredRecords = null;
            DataTable viewTable = null;
            try
            {
                desiredRecords = GetDesiredRecords(rangeRequest, false);

                if (desiredRecords is null || desiredRecords.Rows.Count < 1)
                {
                    viewTable = new DataTable();
                    AddNoRecordFoundRow(viewTable);
                }
                else
                {
                    viewTable = GetDataTableTemplate();
                    if (viewTable is not null)
                    {
                        foreach (DataRow record in desiredRecords.Rows)
                        {
                            AddViewDataRecord(viewTable, record);
                        }
                    }
                    else
                    {
                        viewTable = desiredRecords;
                    }

                    if (!rangeRequest.TotalRecords.HasValue || rangeRequest.TotalRecords == 0)
                    {
                        desiredRecords = GetDesiredRecords(rangeRequest, true);
                        rangeRequest.TotalRecords = Convert.ToInt32(desiredRecords.Rows[0][0]);//TODO: get from query
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex; //TODO Handle Exception
            }

            return viewTable;
        }
        public virtual DataTable GetMCOList(RangeRequest rangeRequest)
        {
            DataTable desiredRecords = null;
            DataTable viewTable = null;
            try
            {
                desiredRecords = GetMCODesiredRecords(rangeRequest, false);

                if (desiredRecords is null || desiredRecords.Rows.Count < 1)
                {
                    viewTable = new DataTable();
                    AddNoRecordFoundRow(viewTable);
                }
                else
                {
                    viewTable = GetDataTableTemplate();
                    if (viewTable is not null)
                    {
                        foreach (DataRow record in desiredRecords.Rows)
                        {
                            AddViewDataRecord(viewTable, record);
                        }
                    }
                    else
                    {
                        viewTable = desiredRecords;
                    }

                    if (!rangeRequest.TotalRecords.HasValue || rangeRequest.TotalRecords == 0)
                    {
                        desiredRecords = GetMCODesiredRecords(rangeRequest, true);
                        rangeRequest.TotalRecords = Convert.ToInt32(desiredRecords.Rows[0][0]);//TODO: get from query
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex; //TODO Handle Exception
            }

            return viewTable;
        }
        public virtual DataTable GetNSCList(RangeRequest rangeRequest ,string type ,string p_offhierarchy, string p_offhierarchy_name)
        {
            DataTable desiredRecords = null;
            DataTable viewTable = null;
            try
            {
                desiredRecords = GetNSCDesiredRecords(rangeRequest, type,p_offhierarchy, p_offhierarchy_name);

                if (desiredRecords is null || desiredRecords.Rows.Count < 1)
                {
                    viewTable = new DataTable();
                    AddNoRecordFoundRow(viewTable);
                }
                else
                {
                    viewTable = GetDataTableTemplate();
                    if (viewTable is not null)
                    {
                        foreach (DataRow record in desiredRecords.Rows)
                        {
                            AddViewDataRecord(viewTable, record);
                        }
                    }
                    else
                    {
                        viewTable = desiredRecords;
                    }

                    if (!rangeRequest.TotalRecords.HasValue || rangeRequest.TotalRecords == 0)
                    {
                        desiredRecords = GetDesiredRecords(rangeRequest, true);
                        rangeRequest.TotalRecords = Convert.ToInt32(desiredRecords.Rows[0][0]);//TODO: get from query
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex; //TODO Handle Exception
            }

            return viewTable;
        }
        public virtual DataTable GetErrorList(RangeRequest rangeRequest)
        {
            DataTable desiredRecords = null;
            DataTable viewTable = null;
            try
            {
                desiredRecords = GetDesiredErrorRecords(rangeRequest, false);

                if (desiredRecords is null || desiredRecords.Rows.Count < 1)
                {
                    viewTable = new DataTable();
                    AddNoRecordFoundRow(viewTable);
                }
                else
                {
                    viewTable = GetDataTableTemplate();
                    if (viewTable is not null)
                    {
                        foreach (DataRow record in desiredRecords.Rows)
                        {
                            AddViewDataRecord(viewTable, record);
                        }
                    }
                    else
                    {
                        viewTable = desiredRecords;
                    }

                    if (!rangeRequest.TotalRecords.HasValue || rangeRequest.TotalRecords == 0)
                    {
                        desiredRecords = GetDesiredRecords(rangeRequest, true);
                        rangeRequest.TotalRecords = Convert.ToInt32(desiredRecords.Rows[0][0]);//TODO: get from query
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex; //TODO Handle Exception
            }

            return viewTable;
        }
        public virtual DataTable GetErrorListSM(RangeRequest rangeRequest)
        {
            DataTable desiredRecords = null;
            DataTable viewTable = null;
            try
            {
                desiredRecords = GetDesiredErrorRecordsSM(rangeRequest, false);

                if (desiredRecords is null || desiredRecords.Rows.Count < 1)
                {
                    viewTable = new DataTable();
                    AddNoRecordFoundRow(viewTable);
                }
                else
                {
                    viewTable = GetDataTableTemplate();
                    if (viewTable is not null)
                    {
                        foreach (DataRow record in desiredRecords.Rows)
                        {
                            AddViewDataRecord(viewTable, record);
                        }
                    }
                    else
                    {
                        viewTable = desiredRecords;
                    }

                    if (!rangeRequest.TotalRecords.HasValue || rangeRequest.TotalRecords == 0)
                    {
                        desiredRecords = GetDesiredRecords(rangeRequest, true);
                        rangeRequest.TotalRecords = Convert.ToInt32(desiredRecords.Rows[0][0]);//TODO: get from query
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex; //TODO Handle Exception
            }

            return viewTable;
        }

        public virtual DataTable GetListSm(RangeRequest rangeRequest)
        {
            DataTable desiredRecords = null;
            DataTable viewTable = null;
            try
            {
                desiredRecords = GetDesiredRecordsSm(rangeRequest, false);

                if (desiredRecords is null || desiredRecords.Rows.Count < 1)
                {
                    viewTable = new DataTable();
                    AddNoRecordFoundRow(viewTable);
                }
                else
                {
                    viewTable = GetDataTableTemplate();
                    if (viewTable is not null)
                    {
                        foreach (DataRow record in desiredRecords.Rows)
                        {
                            AddViewDataRecord(viewTable, record);
                        }
                    }
                    else
                    {
                        viewTable = desiredRecords;
                    }

                    if (!rangeRequest.TotalRecords.HasValue || rangeRequest.TotalRecords == 0)
                    {
                        desiredRecords = GetDesiredRecords(rangeRequest, true);
                        rangeRequest.TotalRecords = Convert.ToInt32(desiredRecords.Rows[0][0]);//TODO: get from query
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex; //TODO Handle Exception
            }

            return viewTable;
        }
        protected virtual DataTable GetDataTableTemplate()
        {
            return null;
        }
        protected virtual void AddViewDataRecord(DataTable viewTable, DataRow record)
        {
        }
        protected virtual void AddNoRecordFoundRow(DataTable viewTable)
        {
            DataColumn messageColumn = viewTable.Columns.Add("Message");
            messageColumn.DefaultValue = "No Record Found.";
            messageColumn.SetOrdinal(0);
            DataRow dataRow = viewTable.NewRow();
            viewTable.Rows.Add(dataRow);
        }
        protected virtual DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            throw new NotImplementedException();
        }
        protected virtual DataTable GetMCODesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            throw new NotImplementedException();
        }
        protected virtual DataTable GetNSCDesiredRecords(RangeRequest request, string type, string p_offhierarchy, string p_offhierarchy_name)
        {
            throw new NotImplementedException();
        }
        protected virtual DataTable GetDesiredErrorRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            throw new NotImplementedException();
        }
        protected virtual DataTable GetDesiredErrorRecordsSM(RangeRequest rangeRequest, bool isCountRequired)
        {
            throw new NotImplementedException();
        }
        protected virtual DataTable GetDesiredRecordsSm(RangeRequest rangeRequest, bool isCountRequired)
        {
            throw new NotImplementedException();
        }
        #endregion

        #region Add
        public string Add(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            string newResourceIdentity = null;

            if (ValidateAddNewResourceRequest(operationName, parameters))
            {
                newResourceIdentity = AddNewRequest(requestContext, operationName, parameters);
            }
            return newResourceIdentity;
        }
        //public (bool, string) Update(Dictionary<string, object> parameters, bool isSuccess, string message, string operationName = null)
        //{
        //    if (ValidateAttributeChangeRequest( operationName, parameters))
        //    {
        //        (isSuccess, message) = AddAttributeResource(parameters, isSuccess, message, operationName);
        //    }

        //    return (isSuccess, message);
        //}
        protected virtual bool ValidateAttributeChangeRequest(string operationName, Dictionary<string, Object> parameters)
        {
            return true;
        }
        protected virtual (bool, string) AddAttributeResource(Dictionary<String, Object> parameters, bool isSuccess, string message, string operation)
        {
            return (true, message);
        }
        public string MI_Add(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            string newResourceIdentity = null;
            if (MIValidateAddNewResourceRequest(operationName, parameters))
            {
                newResourceIdentity = MI_AddNewRequest(requestContext, operationName, parameters);
            }
            return newResourceIdentity;
        }
        protected virtual string MI_AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> Parameters)
        {
            return null;
        }
        public string MSEDCL_Add(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            string newResourceIdentity = null;

            if (MSEDCL_ValidateAddNewResourceRequest(operationName, parameters))
            {
                newResourceIdentity = MSEDCL_AddNewRequest(requestContext, operationName, parameters);
            }

            return newResourceIdentity;
        }
        public string AddInitialMaster_MSEDCL(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            string newResourceIdentity = null;
            newResourceIdentity = AddNewRequest_Msedcl(requestContext, operationName, parameters);
            return newResourceIdentity;
        }
        protected virtual string AddNewRequest_Msedcl(RequestContext requestContext, string operation, Dictionary<String, Object> Parameters)
        {
            return null;
        }
        protected virtual bool ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            return true;
        }
       
        protected virtual bool MIValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            return true;
        }
        protected virtual bool MSEDCL_ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            return true;
        }
        protected virtual (bool,List<ResponseArray1>) MSEDCL_DTC_ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            return (true,null);
        }
        protected virtual (bool, List<ResponseArray1>) MSEDCL_Feeder_ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            return (true,null);
        }
        protected virtual string AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> Parameters)
        {
            return null;
        }
        protected virtual string MSEDCL_AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> Parameters)
        {
            return null;
        }

        public List<ResponseArray1> AddNew_DTCmaster(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            (bool isValid, List<ResponseArray1> validationResponses) = MSEDCL_DTC_ValidateAddNewResourceRequest(operationName, parameters);
            if (isValid)
            {
                // If the validation is successful, proceed with adding the new DTC master
                var responseArray = AddNewRequest_DTCmaster(requestContext, operationName, parameters);
                // Combine the successful validation responses with the add operation responses
                validationResponses.AddRange(responseArray);
                // Track seen REQUEST_IDs for SUCCESS statuses
                HashSet<string> seenSuccessIds = new HashSet<string>();
                // Remove duplicate SUCCESS entries based on REQUEST_ID
                validationResponses.RemoveAll(r =>
                {
                    if (r.STATUS == "SUCCESS")
                    {
                        if (!seenSuccessIds.Contains(r.REQUEST_ID))
                        {
                            seenSuccessIds.Add(r.REQUEST_ID);
                            return false; // Keep the first occurrence of SUCCESS with each REQUEST_ID
                        }
                        return true; // Remove duplicates of SUCCESS entries
                    }
                    return false; // Keep all other status
                });
            }
            // Return the combined list of responses
            return validationResponses;
        }
        public List<ResponseArray1> AddNew_Feedermaster(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            (bool isValid, List<ResponseArray1> validationResponses) = MSEDCL_Feeder_ValidateAddNewResourceRequest(operationName, parameters);
            if (isValid)
            {
                // If the validation is successful, proceed with adding the new DTC master
                var responseArray = AddNewRequest_Feedermaster(requestContext, operationName, parameters);
                // Combine the successful validation responses with the add operation responses
                validationResponses.AddRange(responseArray);
                // Track seen REQUEST_IDs for SUCCESS statuses
                HashSet<string> seenSuccessIds = new HashSet<string>();
                // Remove duplicate SUCCESS entries based on REQUEST_ID
                validationResponses.RemoveAll(r =>
                {
                    if (r.STATUS == "SUCCESS")
                    {
                        if (!seenSuccessIds.Contains(r.REQUEST_ID))
                        {
                            seenSuccessIds.Add(r.REQUEST_ID);
                            return false; // Keep the first occurrence of SUCCESS with each REQUEST_ID
                        }
                        return true; // Remove duplicates of SUCCESS entries
                    }
                    return false; // Keep all other statuses
                });
            }
            // Return the combined list of responses
            return validationResponses;
        }
        public List<ResponseArray1> AddNew_Substationmaster(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters)
        {
            (bool isValid, List<ResponseArray1> validationResponses) = MSEDCL_Substation_ValidateAddNewResourceRequest(operationName, parameters);
            if (isValid)
            {
                // If the validation is successful, proceed with adding the new DTC master
                var responseArray = AddNewRequest_Substationmaster(requestContext, operationName, parameters);
                // Combine the successful validation responses with the add operation responses
                validationResponses.AddRange(responseArray);
                // Track seen REQUEST_IDs for SUCCESS statuses
                HashSet<string> seenSuccessIds = new HashSet<string>();
                // Remove duplicate SUCCESS entries based on REQUEST_ID
                validationResponses.RemoveAll(r =>
                {
                    if (r.STATUS == "SUCCESS")
                    {
                        if (!seenSuccessIds.Contains(r.REQUEST_ID))
                        {
                            seenSuccessIds.Add(r.REQUEST_ID);
                            return false; // Keep the first occurrence of SUCCESS with each REQUEST_ID
                        }
                        return true; // Remove duplicates of SUCCESS entries
                    }
                    return false; // Keep all other statuses
                });
            }
            // Return the combined list of responses
            return validationResponses;
        }
        protected virtual List<ResponseArray1> AddNewRequest_DTCmaster(RequestContext requestContext, string operation, Dictionary<String, Object> Parameters)
        {
            return null;
        }
        protected virtual List<ResponseArray1> AddNewRequest_Feedermaster(RequestContext requestContext, string operation, Dictionary<String, Object> Parameters)
        {
            return null;
        }
        protected virtual List<ResponseArray1> AddNewRequest_Substationmaster(RequestContext requestContext, string operation, Dictionary<String, Object> Parameters)
        {
            return null;
        }
        protected virtual (bool, List<ResponseArray1>) MSEDCL_Substation_ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            return (true,null);
        }
        #endregion
    }
}
