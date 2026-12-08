using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using Microsoft.AspNetCore.JsonPatch.Operations;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Data.DTOs.Enum;
using System;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence
{
    public class BaseApplicationService : ResourceService, IBaseApplicationService
    {
        protected BaseApplicationService(ApplicationUser user, IConfiguration configuration) : base(user, configuration)
        {
        }
        public object UpdateObject(Dictionary<string, object> parameters, string operationName = null)
        {
            bool result = false;
            if (ValidateUpdateResourceRequest(parameters, operationName))
            {
                return UpdateResourceObject(parameters, operationName);
            }
            return result;
        }
        public bool Update(Dictionary<string, object> parameters, string operationName = null)
        {
            bool result = false;
            if (ValidateUpdateResourceRequest(parameters, operationName))
            {
                return UpdateResource(parameters, operationName);
            }
            return result;
        }

        public bool UpdateSM(Dictionary<string, object> parameters, string operationName = null)
        {
            bool result = false;
            if (ValidateUpdateResourceRequestSM(parameters, operationName))
            {
                result = UpdateResourceSM(parameters, operationName);
            }
            return result;
        }

        //public (bool,string) Update(Dictionary<string, object> parameters, bool isSuccess, string message, string operationName = null)
        //{
        //    if (ValidateUpdateResourceRequest(parameters, operationName))
        //    {
        //        (isSuccess, message) = UpdateResource(parameters, isSuccess, message, operationName);
        //    }

        //    return (isSuccess, message);
        //}

        protected virtual bool ValidateUpdateResourceRequest(Dictionary<string, Object> parameters, string operationName)
        {
            return true;
        }
        protected virtual bool ValidateUpdateResourceRequestSM(Dictionary<string, Object> parameters, string operationName)
        {
            return true;
        }
        protected virtual object UpdateResourceObject(Dictionary<String, Object> parameters, string operation)
        {
            return true;
        }
        protected virtual bool UpdateResource(Dictionary<String, Object> parameters, string operation)
        {
            return true;
        }
        protected virtual bool UpdateResourceSM(Dictionary<String, Object> parameters, string operation)
        {
            return true;
        }

        //protected virtual (bool,string) UpdateResource(Dictionary<String, Object> parameters, bool isSuccess, string message, string operation)
        //{
        //    return (true,message);
        //}

        public bool Delete(Dictionary<string, object> parameters, string operationName = null)
        {
            (bool result, string errorMessage) response = DeleteAssociation(parameters, operationName);

            if (operationName != LifecycleSource.PD.ToString())
            {
                if (!response.result)
                {
                    throw ServiceValidationException.GetInstance(null, new string[] { response.errorMessage });
                }

                (bool result, string errorMessage) res = DeleteResource(parameters, operationName);

                if (!res.result)
                {
                    throw ServiceValidationException.GetInstance(null, new string[] { res.errorMessage });
                }
                return res.result;
            }
            else
            {
                if (!response.result)
                {
                    throw ServiceValidationException.GetInstance(null, new string[] { response.errorMessage });
                }
            }
            return response.result;
        }

        protected virtual (bool, string) DeleteAssociation(Dictionary<string, object> parameters, string operationName)
        {
            return new(true, string.Empty);
        }

        protected virtual (bool, string) DeleteResource(Dictionary<string, object> Parameters, string operationName)
        {
            return new(true, string.Empty); ;
        }
    }
}
