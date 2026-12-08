using System;
using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Genus.IoT.Essentials.Services;
using System.Collections.Generic;
using Providers.Repository.Interfaces;
using Providers.Repository.Data.DTOs.Request;
using BusinessIntelligence.Interface;

namespace BusinessIntelligence
{
    public class ModemService : BaseApplicationService, IModemService
    {
        private readonly IModemRepository repository;
        private readonly IFileService fileService;

        public ModemService(IModemRepository modemRepository, IFileService fileService, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            this.repository = modemRepository;
            this.fileService = fileService;
        }

        #region Get
        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataSet Get(string modemNumber)
        {
            return repository.Get(modemNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable Search(RangeRequest request)
        {
            return repository.Search(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable GetModemStatusHistory(string modemNumber)
        {
            return repository.GetModemStatusHistory(modemNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public string GetModemStatus(string modemNumber)
        {
            return repository.GetModemStatus(modemNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        #endregion

        #region Add
        protected override bool ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            Modem modemDetails = parameters["Entity"] as Modem;

            if (string.IsNullOrWhiteSpace(modemDetails.ModemNumber))
            {
                errors.Add("'ModemNumber' is required");
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }

        protected override string AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            Modem modemDetails = parameters["Entity"] as Modem;

            modemDetails.ModemStatus = TenantConfiguration?.SysConfig?.Misc?.DefaultMeterState ?? "Inventory";
            modemDetails.Remarks = TenantConfiguration?.SysConfig?.Misc?.GetAttribute<string>("DefaultModemRemark", "Inventory");

            repository.Add(modemDetails, Context.TenantID, Context.UserID);

            return modemDetails.ModemNumber;
        }

        #endregion Add

        #region Update
        protected override bool ValidateUpdateResourceRequest(Dictionary<string, Object> parameters, string operationName)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            Modem modemDetails = parameters["Entity"] as Modem;

            if (string.IsNullOrWhiteSpace(modemDetails.ModemNumber))
            {
                errors.Add("'ModemNumber' is required");
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }

        protected override bool UpdateResource(Dictionary<String, Object> parameters, string operationName)
        {
            Modem modemDetails = parameters["Entity"] as Modem;

            return repository.Update(modemDetails, Context.TenantID, Context.UserID);
        }

        #endregion

        #region Delete

        protected override (bool, string) DeleteAssociation(Dictionary<string, object> parameters, string operationName)
        {
            Modem modemDetails = parameters["Entity"] as Modem;

            return repository.DeleteAssociation(modemDetails.ModemNumber);

        }

        protected override (bool, string) DeleteResource(Dictionary<string, object> parameters, string operationName)
        {
            Modem modemDetails = parameters["Entity"] as Modem;

            return repository.DeleteModem(modemDetails.ModemNumber);
        }

        #endregion Delete
    }
}
