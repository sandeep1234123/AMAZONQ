using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Integration;
using Microsoft.AspNetCore.JsonPatch.Operations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace BusinessIntelligence
{
    public class HierarchyIntegartionService : BaseApplicationService, IHierarchyIntegartionService
    {
        private readonly IHierarchyChangeRepository repository;
        private readonly SysConfiguration sysConfiguration;

        public HierarchyIntegartionService(IHierarchyChangeRepository repository,
                                      IOptions<SysConfiguration> sysConfiguration,
                                      ApplicationUser user,
                                      IConfiguration configuration)
            : base(user, configuration)
        {
            this.repository = repository;
            this.sysConfiguration = sysConfiguration.Value;
        }






        //Summary of Validations:
        //Request/ID/Operation not null	 
        //At least one change present	 
        //new_code must be present for "New"/"Update"	 
        //old_code must be present for "Update"	 
        //OfficeHierarchy new_code must have ≥5 parts	 
        //NetworkHierarchy new_code must have ≥2 parts	 
        //If NetworkHierarchy present → OfficeHierarchy must be present too	 

        public List<ChangeLogResponse> SaveHierarchyChanges(HierarchyChangeRequest request)
        {
            //  Basic request validations
            if (request == null)
                throw new ArgumentNullException(nameof(request), "The request cannot be null.");

            if (string.IsNullOrWhiteSpace(request.Id))
                throw new ArgumentException("The request ID is required.", nameof(request.Id));

            if (string.IsNullOrWhiteSpace(request.Operation))
                throw new ArgumentException("The 'Operation' field is required.", nameof(request.Operation));

            string operation = request.Operation.Trim();

            if (!OperationConstants.AllowedOperations.Contains(operation, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException(
                    $"Invalid operation '{operation}'. Allowed operations are: {string.Join(", ", OperationConstants.AllowedOperations)}.");

            if (request.Changes == null || !request.Changes.Any())
                throw new ArgumentException("The request must contain at least one change in the 'Changes' list.", nameof(request.Changes));

            // Dependency check: NetworkHierarchy must come with OfficeHierarchy
            bool hasOfficeHierarchy = request.Changes.Any(c => c.ChangeType.Equals(ChangeTypeConstants.OfficeHierarchy, StringComparison.OrdinalIgnoreCase));
            bool hasNetworkHierarchyInRequest = request.Changes.Any(c => c.ChangeType.Equals(ChangeTypeConstants.NetworkHierarchy, StringComparison.OrdinalIgnoreCase));

            if (hasNetworkHierarchyInRequest && !hasOfficeHierarchy)
                throw new ArgumentException("If 'NetworkHierarchy' is included in the request, 'OfficeHierarchy' must also be present.");

            List<ChangeLogResponse> changeLogs = new();

            // Case 2: If ALL changes are MeterInstallation → handle them here individually
            if (request.Changes.All(c => c.ChangeType.Equals(ChangeTypeConstants.MeterInstallation, StringComparison.OrdinalIgnoreCase)))
            {
                foreach (var change in request.Changes)
                {
                    var values = change.ChangeTypeValue;

                    if (!values.TryGetValue("new_code", out var newCode) || string.IsNullOrWhiteSpace(newCode))
                        throw new ArgumentException("The 'new_code' is required for MeterInstallation.");

                    if (!values.TryGetValue("new_name", out var meterNumber) || string.IsNullOrWhiteSpace(meterNumber))
                        throw new ArgumentException("The 'new_name' (MeterNumber) is required for MeterInstallation.");

                    string statusRemarks;
                    bool isActive;

                    bool meterExists = repository.DoesMeterExist(meterNumber);
                    int levelCount = newCode.Split("$$").Length;
                    bool validHierarchy = (levelCount == 6 || levelCount == 7);

                    if (meterExists && validHierarchy)
                    {
                        try
                        {
                            repository.UpdateMeterHierarchy(meterNumber, newCode);
                            statusRemarks = "Success";
                            isActive = false;
                        }
                        catch (Exception ex)
                        {
                            statusRemarks = "Update Failed: " +
                                            (ex.Message.Length > 100 ? ex.Message[..100] + "..." : ex.Message);
                            isActive = true;
                        }
                    }
                    else
                    {
                        statusRemarks = !meterExists ? "Meter Not Found" : "Invalid Hierarchy";
                        isActive = true;
                    }

                    changeLogs.Add(new ChangeLogResponse
                    {
                        ChangeType = change.ChangeType,
                        Operation = operation,
                        IsActive = isActive,
                        StatusRemarks = statusRemarks,
                        Timestamp = DateTime.UtcNow
                    });
                }

                return changeLogs; //Return immediately (don’t fall into repository call)
            }

            // Case 1: Otherwise, handle OfficeHierarchy / NetworkHierarchy → delegate to repository once
            foreach (var change in request.Changes)
            {
                // ChangeType validation
                if (string.IsNullOrWhiteSpace(change.ChangeType))
                    throw new ArgumentException("Each change entry must include a valid 'ChangeType'.");

                if (!ChangeTypeConstants.AllowedChangeTypes.Contains(change.ChangeType, StringComparer.OrdinalIgnoreCase))
                    throw new ArgumentException(
                        $"Invalid ChangeType '{change.ChangeType}'. Allowed change types are: {string.Join(", ", ChangeTypeConstants.AllowedChangeTypes)}.");

                if (change.ChangeTypeValue == null || !change.ChangeTypeValue.Any())
                    throw new ArgumentException($"The 'ChangeTypeValue' dictionary for '{change.ChangeType}' cannot be null or empty.");

                var values = change.ChangeTypeValue;

                // Validate codes for New/Update
                if (operation.Equals(OperationConstants.New, StringComparison.OrdinalIgnoreCase) ||
                    operation.Equals(OperationConstants.Update, StringComparison.OrdinalIgnoreCase))
                {
                    if (!values.TryGetValue("new_code", out var newCode) || string.IsNullOrWhiteSpace(newCode))
                        throw new ArgumentException($"The 'new_code' is required for '{change.ChangeType}' during '{operation}' operation.");

                    var parts = newCode.Split("$$");

                    if (change.ChangeType.Equals(ChangeTypeConstants.OfficeHierarchy, StringComparison.OrdinalIgnoreCase) && parts.Length < 5)
                        throw new ArgumentException("The 'new_code' for 'OfficeHierarchy' must contain at least 5 parts separated by '$$'.");

                    if (change.ChangeType.Equals(ChangeTypeConstants.NetworkHierarchy, StringComparison.OrdinalIgnoreCase) && parts.Length < 2)
                        throw new ArgumentException("The 'new_code' for 'NetworkHierarchy' must contain at least 2 parts separated by '$$'.");
                }

                // Validate old_code if Update
                if (operation.Equals(OperationConstants.Update, StringComparison.OrdinalIgnoreCase))
                {
                    if (change.ChangeType.Equals(ChangeTypeConstants.OfficeHierarchy, StringComparison.OrdinalIgnoreCase) && !hasNetworkHierarchyInRequest)
                    {
                        if (!values.TryGetValue("old_code", out var oldCode) || string.IsNullOrWhiteSpace(oldCode))
                            throw new ArgumentException("The 'old_code' is required for 'OfficeHierarchy' during 'Update'.");
                    }
                    else if (change.ChangeType.Equals(ChangeTypeConstants.NetworkHierarchy, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!values.TryGetValue("old_code", out var oldCode) || string.IsNullOrWhiteSpace(oldCode))
                            throw new ArgumentException("The 'old_code' is required for 'NetworkHierarchy' during 'Update'.");
                    }
                }
            }

            // Only call repository ONCE (avoid overwriting changeLogs in every iteration)
            changeLogs = repository.SaveHierarchyChanges(request);

            return changeLogs;
        }

        //Make it Async and service to array object
        public async Task<List<ChangeLogResponse>> SaveHierarchyChangesAsync(HierarchyChangeRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request), "The request cannot be null.");

            if (string.IsNullOrWhiteSpace(request.Id))
                throw new ArgumentException("The request ID is required.", nameof(request.Id));

            if (string.IsNullOrWhiteSpace(request.Operation))
                throw new ArgumentException("The 'Operation' field is required.", nameof(request.Operation));

            string operation = request.Operation.Trim();

            if (!OperationConstants.AllowedOperations.Contains(operation, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException(
                    $"Invalid operation '{operation}'. Allowed operations are: {string.Join(", ", OperationConstants.AllowedOperations)}.");

            if (request.Changes == null || !request.Changes.Any())
                throw new ArgumentException("The request must contain at least one change in the 'Changes' list.", nameof(request.Changes));

            bool hasOfficeHierarchy = request.Changes.Any(c =>
                c.ChangeType.Equals(ChangeTypeConstants.OfficeHierarchy, StringComparison.OrdinalIgnoreCase));

            bool hasNetworkHierarchy = request.Changes.Any(c =>
                c.ChangeType.Equals(ChangeTypeConstants.NetworkHierarchy, StringComparison.OrdinalIgnoreCase));

            if (hasNetworkHierarchy && !hasOfficeHierarchy)
                throw new ArgumentException("If 'NetworkHierarchy' is included, 'OfficeHierarchy' must also be present.");

            var changeLogs = new List<ChangeLogResponse>();

            // Case 1: All are MeterInstallation
            if (request.Changes.All(c =>
                c.ChangeType.Equals(ChangeTypeConstants.MeterInstallation, StringComparison.OrdinalIgnoreCase)))
            {
                foreach (var change in request.Changes)
                {
                    var values = change.ChangeTypeValue;

                    if (!values.TryGetValue("new_code", out var newCode) || string.IsNullOrWhiteSpace(newCode))
                        throw new ArgumentException("The 'new_code' is required for MeterInstallation.");

                    if (!values.TryGetValue("new_name", out var meterNumber) || string.IsNullOrWhiteSpace(meterNumber))
                        throw new ArgumentException("The 'new_name' (MeterNumber) is required for MeterInstallation.");

                    string statusRemarks;
                    bool isActive;

                    // Use async repository calls
                    bool meterExists = await repository.DoesMeterExistAsync(meterNumber);
                    int levelCount = newCode.Split("$$").Length;
                    bool validHierarchy = (levelCount == 6 || levelCount == 7);

                    if (meterExists && validHierarchy)
                    {
                        try
                        {
                            await repository.UpdateMeterHierarchyAsync(meterNumber, newCode);
                            statusRemarks = "Success";
                            isActive = false;
                        }
                        catch (Exception ex)
                        {
                            statusRemarks = "Update Failed: " +
                                (ex.Message.Length > 100 ? ex.Message[..100] + "..." : ex.Message);
                            isActive = true;
                        }
                    }
                    else
                    {
                        statusRemarks = !meterExists ? "Meter Not Found" : "Invalid Hierarchy";
                        isActive = true;
                    }

                    changeLogs.Add(new ChangeLogResponse
                    {
                        ChangeType = change.ChangeType,
                        Operation = operation,
                        IsActive = isActive,
                        StatusRemarks = statusRemarks,
                        Timestamp = DateTime.UtcNow
                    });
                }

                return changeLogs;
            }

            // Case 2: OfficeHierarchy / NetworkHierarchy Validation
            foreach (var change in request.Changes)
            {
                if (string.IsNullOrWhiteSpace(change.ChangeType))
                    throw new ArgumentException("Each change entry must include a valid 'ChangeType'.");

                if (!ChangeTypeConstants.AllowedChangeTypes.Contains(change.ChangeType, StringComparer.OrdinalIgnoreCase))
                    throw new ArgumentException(
                        $"Invalid ChangeType '{change.ChangeType}'. Allowed: {string.Join(", ", ChangeTypeConstants.AllowedChangeTypes)}.");

                if (change.ChangeTypeValue == null || !change.ChangeTypeValue.Any())
                    throw new ArgumentException($"The 'ChangeTypeValue' dictionary for '{change.ChangeType}' cannot be null or empty.");

                var values = change.ChangeTypeValue;

                // Validate codes for New / Update
                if (operation.Equals(OperationConstants.New, StringComparison.OrdinalIgnoreCase) ||
                    operation.Equals(OperationConstants.Update, StringComparison.OrdinalIgnoreCase))
                {
                    if (!values.TryGetValue("new_code", out var newCode) || string.IsNullOrWhiteSpace(newCode))
                        throw new ArgumentException($"The 'new_code' is required for '{change.ChangeType}' during '{operation}'.");

                    var parts = newCode.Split("$$");

                    if (change.ChangeType.Equals(ChangeTypeConstants.OfficeHierarchy, StringComparison.OrdinalIgnoreCase) && parts.Length < 5)
                        throw new ArgumentException("The 'new_code' for 'OfficeHierarchy' must contain at least 5 parts separated by '$$'.");

                    if (change.ChangeType.Equals(ChangeTypeConstants.NetworkHierarchy, StringComparison.OrdinalIgnoreCase) && parts.Length < 2)
                        throw new ArgumentException("The 'new_code' for 'NetworkHierarchy' must contain at least 2 parts separated by '$$'.");
                }

                // Validate old_code if Update
                if (operation.Equals(OperationConstants.Update, StringComparison.OrdinalIgnoreCase))
                {
                    if (change.ChangeType.Equals(ChangeTypeConstants.OfficeHierarchy, StringComparison.OrdinalIgnoreCase) && !hasNetworkHierarchy)
                    {
                        if (!values.TryGetValue("old_code", out var oldCode) || string.IsNullOrWhiteSpace(oldCode))
                            throw new ArgumentException("The 'old_code' is required for 'OfficeHierarchy' during 'Update'.");
                    }
                    else if (change.ChangeType.Equals(ChangeTypeConstants.NetworkHierarchy, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!values.TryGetValue("old_code", out var oldCode) || string.IsNullOrWhiteSpace(oldCode))
                            throw new ArgumentException("The 'old_code' is required for 'NetworkHierarchy' during 'Update'.");
                    }
                }
            }

            //Async repository call (single DB operation)
            changeLogs = await repository.SaveHierarchyChangesAsync(request);

            return changeLogs;
        }

        public List<ChangeLogResponse> HierarchyChangesSync(HierarchyChangeRequestSync request)
        {
            return repository.HierarchyChangesSync(request);
        }

        public async Task<List<ChangeLogResponse>> SaveHierarchyChangesAsyncV2(HierarchyChangeRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request), "The request cannot be null.");

            if (string.IsNullOrWhiteSpace(request.Id))
                throw new ArgumentException("The request ID is required.", nameof(request.Id));

            if (string.IsNullOrWhiteSpace(request.Operation))
                throw new ArgumentException("The 'Operation' field is required.", nameof(request.Operation));

            string operation = request.Operation.Trim();

            if (!OperationConstants.AllowedOperations.Contains(operation, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException(
                    $"Invalid operation '{operation}'. Allowed operations are: {string.Join(", ", OperationConstants.AllowedOperations)}.");

            if (request.Changes == null || !request.Changes.Any())
                throw new ArgumentException("The request must contain at least one change in the 'Changes' list.", nameof(request.Changes));

            bool hasOfficeHierarchy = request.Changes.Any(c =>
                c.ChangeType.Equals(ChangeTypeConstants.OfficeHierarchy, StringComparison.OrdinalIgnoreCase));

            bool hasNetworkHierarchy = request.Changes.Any(c =>
                c.ChangeType.Equals(ChangeTypeConstants.NetworkHierarchy, StringComparison.OrdinalIgnoreCase));

            bool hasNetAndOffcHierarchy = hasOfficeHierarchy && hasNetworkHierarchy;

            if (hasNetworkHierarchy && !hasOfficeHierarchy)
                throw new ArgumentException("If 'NetworkHierarchy' is included, 'OfficeHierarchy' must also be present.");

            var changeLogs = new List<ChangeLogResponse>();

            // Case 1: All are MeterInstallation
            if (request.Changes.All(c =>
                c.ChangeType.Equals(ChangeTypeConstants.MeterInstallation, StringComparison.OrdinalIgnoreCase)))
            {
                foreach (var change in request.Changes)
                {
                    var values = change.ChangeTypeValue;

                    if (!values.TryGetValue("new_code", out var newCode) || string.IsNullOrWhiteSpace(newCode))
                        throw new ArgumentException("The 'new_code' is required for MeterInstallation.");

                    if (!values.TryGetValue("meter_no", out var meterNumber) || string.IsNullOrWhiteSpace(meterNumber))
                        throw new ArgumentException("The  MeterNumber is required for MeterInstallation.");

                    if (!values.TryGetValue("new_name", out var newName) || string.IsNullOrWhiteSpace(newName))
                        throw new ArgumentException("The 'new_name' is required for MeterInstallation.");

                    string statusRemarks;
                    bool isActive;

                    // Use async repository calls
                    bool meterExists = await repository.DoesMeterExistAsync(meterNumber);
                    int levelCount = newCode.Split("$$").Length;
                    int nameLevelCount = newName.Split("$$").Length;
                    bool validHierarchy = (levelCount == 6 || levelCount == 7);
                    bool validHierarchyName = (nameLevelCount == 6 || nameLevelCount == 7);

                    bool checkedvalue = await repository.ValidateMeterLevelAsync(meterNumber, newCode.Split("$$"));

                    if (!checkedvalue)
                    {

                        changeLogs.Add(new ChangeLogResponse
                        {
                            ChangeType = change.ChangeType,
                            Operation = operation,
                            IsActive = false,
                            StatusRemarks = $"Invalid meter type or level length of meter : {meterNumber}",
                            Timestamp = DateTime.UtcNow
                        });

                        //await InsertChangeLogForMeterUpdateAsync(dataLibrary, meterNumber, newCode, responsePayloadJson);

                        continue;   // ⛔ SKIP INSERT/UPDATE — go to next record
                    }

                    if (meterExists && validHierarchy && validHierarchyName)
                    {
                        try
                        {
                            await repository.UpdateMeterHierarchyAsyncV2(meterNumber, newCode, newName);
                            statusRemarks = "Success";
                            isActive = false;
                        }
                        catch (Exception ex)
                        {
                            statusRemarks = "Update Failed: " +
                                (ex.Message.Length > 100 ? ex.Message[..100] + "..." : ex.Message);
                            isActive = true;
                        }
                    }
                    else
                    {
                        statusRemarks = !meterExists ? "Meter Not Found" : "Invalid Hierarchy";
                        isActive = true;
                    }

                    changeLogs.Add(new ChangeLogResponse
                    {
                        ChangeType = change.ChangeType,
                        Operation = operation,
                        IsActive = isActive,
                        StatusRemarks = statusRemarks,
                        Timestamp = DateTime.UtcNow
                    });
                }

                return changeLogs;
            }

            // Case 2: OfficeHierarchy / NetworkHierarchy Validation
            foreach (var change in request.Changes)
            {
                if (string.IsNullOrWhiteSpace(change.ChangeType))
                    throw new ArgumentException("Each change entry must include a valid 'ChangeType'.");

                if (!ChangeTypeConstants.AllowedChangeTypes.Contains(change.ChangeType, StringComparer.OrdinalIgnoreCase))
                    throw new ArgumentException(
                        $"Invalid ChangeType '{change.ChangeType}'. Allowed: {string.Join(", ", ChangeTypeConstants.AllowedChangeTypes)}.");

                if (change.ChangeTypeValue == null || !change.ChangeTypeValue.Any())
                    throw new ArgumentException($"The 'ChangeTypeValue' dictionary for '{change.ChangeType}' cannot be null or empty.");

                var values = change.ChangeTypeValue;

                // Validate codes for New / Update
                if (operation.Equals(OperationConstants.New, StringComparison.OrdinalIgnoreCase) ||
                    operation.Equals(OperationConstants.Update, StringComparison.OrdinalIgnoreCase))
                {
                    if (!values.TryGetValue("new_code", out var newCode) || string.IsNullOrWhiteSpace(newCode))
                        throw new ArgumentException($"The 'new_code' is required for '{change.ChangeType}' during '{operation}'.");

                    var parts = newCode.Split("$$");

                    //if (change.ChangeType.Equals(ChangeTypeConstants.OfficeHierarchy, StringComparison.OrdinalIgnoreCase) && parts.Length < 5)
                    //    throw new ArgumentException("The 'new_code' for 'OfficeHierarchy' must contain at least 5 parts separated by '$$'.");

                    if (change.ChangeType.Equals(ChangeTypeConstants.NetworkHierarchy, StringComparison.OrdinalIgnoreCase) && parts.Length < 2)
                        throw new ArgumentException("The 'new_code' for 'NetworkHierarchy' must contain at least 2 parts separated by '$$'.");
                }

                // Validate old_code if Update
                if (operation.Equals(OperationConstants.Update, StringComparison.OrdinalIgnoreCase))
                {
                    if (change.ChangeType.Equals(ChangeTypeConstants.OfficeHierarchy, StringComparison.OrdinalIgnoreCase) && !hasNetworkHierarchy)
                    {
                        if (!values.TryGetValue("old_code", out var oldCode) || string.IsNullOrWhiteSpace(oldCode))
                            throw new ArgumentException("The 'old_code' is required for 'OfficeHierarchy' during 'Update'.");
                    }
                    else if (change.ChangeType.Equals(ChangeTypeConstants.NetworkHierarchy, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!values.TryGetValue("old_code", out var oldCode) || string.IsNullOrWhiteSpace(oldCode))
                            throw new ArgumentException("The 'old_code' is required for 'NetworkHierarchy' during 'Update'.");
                    }
                }
            }

            //Async repository call (single DB operation)
            changeLogs = await repository.SaveHierarchyChangesAsyncV2(request, hasNetAndOffcHierarchy);

            return changeLogs;
        }

        /// <summary>
        /// Save Hierarchy ChangesAsync V3
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        public async Task<IEnumerable<ChangeLogResponseModel>> SaveHierarchyChangesAsyncV3(HierarchyChangeRequestModel request)
        {
            bool hasOfficeHierarchy = request.Changes.Any(c =>
                c.ChangeType.Equals(ChangeTypeConstants.OfficeHierarchy, StringComparison.OrdinalIgnoreCase));

            bool hasNetworkHierarchy = request.Changes.Any(c =>
                c.ChangeType.Equals(ChangeTypeConstants.NetworkHierarchy, StringComparison.OrdinalIgnoreCase));

            bool hasNetAndOffcHierarchy = hasOfficeHierarchy && hasNetworkHierarchy;

            if (hasNetworkHierarchy && !hasOfficeHierarchy)
                throw new ArgumentException("If 'NetworkHierarchy' is included, 'OfficeHierarchy' must also be present.");
            if (request.Changes.All(c =>
               c.ChangeType.Equals(ChangeTypeConstants.MeterInstallation, StringComparison.OrdinalIgnoreCase)))
            {
                return await repository.SaveHierarchyAssociateMeterChangesAsyncV3(request);
            }
            else
            {
                //Async repository call (single DB operation)
                return await repository.SaveHierarchyChangesAsyncV3(request, hasNetAndOffcHierarchy);
            }
        }
    }
}
