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
using WS_NotificationService.Configuration;
using BusinessIntelligence.Configuration;
using WS_NotificationService;
using WS_NotificationService.Data;
using System.Text.Json;
using WS_NotificationService.Interfaces;

namespace BusinessIntelligence
{
    public class VendorService : BaseApplicationService, IVendorService
    {
        private readonly IVendorRepository repository;

        public VendorService(IVendorRepository vendorRepository, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            repository = vendorRepository;
        }

        #region Get
        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable Get(string companyName, string workType)
        {
            return repository.Get(companyName, workType, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable Search(RangeRequest request)
        {
            return repository.Search(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        #endregion

        #region Add
        protected override bool ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            Vendor vendorDetails = parameters["Entity"] as Vendor;

            if (string.IsNullOrWhiteSpace(vendorDetails.CompanyName))
            {
                errors.Add("'Company Name' is required");
            }

            if (string.IsNullOrWhiteSpace(vendorDetails.WorkType))
            {
                errors.Add("'Vendor Type' is required");
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }

        protected override string AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            Vendor vendorDetails = parameters["Entity"] as Vendor;

            repository.Add(vendorDetails, Context.TenantID, Context.UserID);

            return vendorDetails.CompanyName;
        }

        #endregion Add

        #region Update
        protected override bool ValidateUpdateResourceRequest(Dictionary<string, Object> parameters, string operationName)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            UpdateVendor vendorDetails = parameters["Entity"] as UpdateVendor;

            if (string.IsNullOrWhiteSpace(vendorDetails.CompanyName))
            {
                errors.Add("'Company Name' is required");
            }

            if (string.IsNullOrWhiteSpace(vendorDetails.WorkType))
            {
                errors.Add("'Vendor Type' is required");
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }

        protected override bool UpdateResource(Dictionary<String, Object> parameters, string operationName)
        {
            UpdateVendor vendorDetails = parameters["Entity"] as UpdateVendor;

            return repository.Update(vendorDetails, Context.TenantID, Context.UserID);
        }

        #endregion

        #region Delete
        protected override (bool, string) DeleteAssociation(Dictionary<string, object> parameters, string operationName)
        {
            Vendor vendorDetails = parameters["Entity"] as Vendor;

            return repository.DeleteAssociation(vendorDetails.CompanyName, vendorDetails.WorkType);
        }

        protected override (bool, string) DeleteResource(Dictionary<string, object> parameters, string operationName)
        {
            Vendor vendorDetails = parameters["Entity"] as Vendor;

            return repository.DeleteVendor(vendorDetails.CompanyName, vendorDetails.WorkType);
        }

        #endregion Delete
    }
}
