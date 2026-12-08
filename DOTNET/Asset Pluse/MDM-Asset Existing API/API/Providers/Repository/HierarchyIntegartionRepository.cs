using Dapper;
using Genus.IoT.DataPersistence;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class HierarchyIntegartionRepository : BaseApplicationRepository, IHierarchyChangeRepository
    {
        private readonly AssetDataStoreContext _assetDataStoreContext;
        public HierarchyIntegartionRepository(AssetStoreContext assetStoreContext, AssetDataStoreContext assetDataStoreContext) : base(assetStoreContext)
        {
            _assetDataStoreContext = assetDataStoreContext;
        }
        private int GetNextPayloadId()
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    string query = "SELECT COALESCE(MAX(payloadid), 0) FROM ChangeLogs;";
                    object result = dataLibrary.ExecuteScalar(query, null);
                    int currentMax = Convert.ToInt32(result);

                    return currentMax == 0 ? 1 : currentMax + 1;
                }
            }
            catch (Exception ex)
            {
                // Log the error (optional but recommended)
                Console.WriteLine($"Error fetching next PayloadId: {ex.Message}");

                // Fallback: generate a random 7-digit number
                Random random = new Random();
                return random.Next(1000000, 9999999);  // 7-digit random number
            }
        }

        // New method for UUID based PayloadNextId
        private Guid GetNextPayloadNextId()
        {
            return Guid.NewGuid();  // Generates a unique UUID
        }

        public List<ChangeLogResponse> SaveHierarchyChanges(HierarchyChangeRequest request)
        {
            // Serialize the entire request payload as JSON to store for audit/history purposes
            var fullPayload = JsonSerializer.Serialize(request);

            int rowsInserted = 0;

            // Step 1: Obtain the next PayloadId from your system to group all related changes in one batch
            int payloadId = GetNextPayloadId();
            //  New UUID based PayloadNextId
            Guid payloadNextId = GetNextPayloadNextId();

            //  Assign newHash and oldHash once, outside the loop
            string newHash = null; // You can define this method to generate the hash
            string oldHash = null; // Same for oldHash
            // Step 2: Iterate over each change within the request to save and process individually
            foreach (var change in request.Changes)
            {
                var values = change.ChangeTypeValue;
                // Extract old and new codes and names from the dictionary safely
                string oldCode = values.ContainsKey("old_code") ? values["old_code"] : null;
                string oldName = values.ContainsKey("old_name") ? values["old_name"] : null;
                // Using GetValueOrDefault for new values for simplicity
                string newCode = values.GetValueOrDefault("new_code");
                string newName = values.GetValueOrDefault("new_name");
                // SQL query to insert the change log for audit trail
                var sqlQuery = @"INSERT INTO ChangeLogs (
                                      PayloadId, EntityID, ChangeType, Operation,
                                      OldCode, OldName, NewCode, NewName,
                                      StatusRemarks, IsActive, FullPayload, UpdatedAt,payloadNextId
                                  ) VALUES (
                                      @PayloadId, @EntityID, @ChangeType, @Operation,
                                      @OldCode, @OldName, @NewCode, @NewName,
                                      'Received', TRUE, @FullPayload, NOW(),@payloadNextId
                                  )";
                // Use your data library helper to interact with DB
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    var parameters = new ParameterCollection();
                    parameters.Add("@PayloadId", payloadId);
                    parameters.Add("@EntityID", request.Id);
                    parameters.Add("@ChangeType", change.ChangeType);
                    parameters.Add("@Operation", request.Operation);
                    parameters.Add("@OldCode", oldCode);
                    parameters.Add("@OldName", oldName);
                    parameters.Add("@NewCode", newCode);
                    parameters.Add("@NewName", newName);
                    parameters.Add("@FullPayload", fullPayload);
                    parameters.Add("@payloadNextId", payloadNextId);
                    // Execute the insert query and accumulate the affected rows count
                    rowsInserted += Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                    //TODO: Step 3: Perform the actual internal hierarchy update according to the change type and operation
                    if (rowsInserted != 0)
                        PerformInternalHierarchyUpdate(change, request, newCode, newName, oldCode, oldName, dataLibrary, payloadId, ref newHash, ref oldHash, payloadNextId);

                }
            }
            //Step 4: Fetch inserted logs by PayloadId (outside the loop)
            string selectQuery = @"SELECT ChangeType, Operation, IsActive, StatusRemarks, UpdatedAt
                                   FROM ChangeLogs
                                   WHERE payloadNextId = @payloadNextId ";

            var selectParams = new ParameterCollection();
            selectParams.Add("@payloadNextId", payloadNextId);
            DataLibraryHelper dataLibrary1 = base.GetDataLibraryInstance();
            var dt1 = dataLibrary1.SQLGetDataTable(selectQuery, selectParams);
            //Step 5: Map to response list
            List<ChangeLogResponse> response = new List<ChangeLogResponse>();
            foreach (DataRow row in dt1.Rows)
            {
                response.Add(new ChangeLogResponse
                {
                    ChangeType = row["ChangeType"]?.ToString(),
                    Operation = row["Operation"]?.ToString(),
                    IsActive = Convert.ToBoolean(row["IsActive"]),
                    StatusRemarks = row["StatusRemarks"]?.ToString(),
                    Timestamp = row["UpdatedAt"] != DBNull.Value ? Convert.ToDateTime(row["UpdatedAt"]) : DateTime.UtcNow
                });
            }

            return response;
        }

        private void UpdateChangeLogStatus(DataLibraryHelper dataLibrary, int payloadId, string changeType, string operation, string statusRemarks, Guid payloadNextId)
        {
            //Determine IsActive value based on status
            bool isActive = statusRemarks == "Received" || statusRemarks == "Failed to process";

            string updateQuery = @"UPDATE ChangeLogs 
                                   SET StatusRemarks = @StatusRemarks,
                                       IsActive = @IsActive,
                                       UpdatedAt = NOW()
                                   WHERE payloadNextId = @payloadNextId 
                                     AND ChangeType = @ChangeType 
                                     AND Operation = @Operation";

            var updateParams = new ParameterCollection();
            updateParams.Add("@StatusRemarks", statusRemarks);
            updateParams.Add("@IsActive", isActive);
            updateParams.Add("@payloadNextId", payloadNextId);
            updateParams.Add("@ChangeType", changeType);
            updateParams.Add("@Operation", operation);
            updateParams.Add("@payloadNextId", payloadNextId);
            dataLibrary.SQLExecuteNonQuery(updateQuery, updateParams, true);
        }

        public void PerformInternalHierarchyUpdate(GenericHierarchyChange change, HierarchyChangeRequest request, string newCode, string newName, string oldCode, string oldName, DataLibraryHelper dataLibrary, int payloadId, ref string newhash, ref string oldhash, Guid payloadNextId)
        {
            string finalstatusofInsertion = string.Empty;
            string ComposeHashString(string[] parts)
            {
                return (parts == null || parts.Length <= 1)
                    ? null
                    : string.Join("$", parts.Skip(1).Take(5)).ToLowerInvariant();
            }
            string newhashstring = string.Empty;
            if (change.ChangeType == "OfficeHierarchy")
            {
                var newParts = newCode?.Split("$$");
                var oldParts = oldCode?.Split("$$");
                var newNames = newName?.Split("$$");

                string[] GetLevels(string[] parts) => parts?.Skip(1).Take(5).ToArray() ?? new string[0];

                string[] GetLevelNames(string[] parts) => parts?.Skip(1).Take(5).ToArray() ?? new string[0];

                if (request.Operation == "New")
                {
                    string hashString = ComposeHashString(newParts);
                    newhashstring = hashString.ToLowerInvariant();
                    if (string.IsNullOrEmpty(hashString))
                        throw new ArgumentException("Invalid newCode format for hierarchy.");
                    var checkParams = new ParameterCollection();
                    checkParams.Add("@hashString", hashString);
                    newhash = hashString;
                    // Check existence by hash
                    string checkSql = "SELECT COUNT(*) FROM hierarchy WHERE hash = MD5(@hashString)";
                    int count = Convert.ToInt32(dataLibrary.ExecuteScalar(checkSql, checkParams, null));
                    if (count == 0)
                    {
                        var levelParts = GetLevels(newParts);
                        var levelNames = GetLevelNames(newNames);

                        string insertSql = @"
                                   INSERT INTO public.hierarchy(
                                       definitionid, l1, l2, l3, l4, l5, l6, hash,
                                       l1_name, l2_name, l3_name, l4_name, l5_name, l6_name)
                                   VALUES (
                                       1, @l1, @l2, @l3, @l4, @l5, @l6, MD5(@hashString),
                                       @l1_name, @l2_name, @l3_name, @l4_name, @l5_name, @l6_name)";


                        var insertParams = new ParameterCollection();

                        // Add hierarchy parts (l1 is the original first part)
                        insertParams.Add("@l1", levelParts.ElementAtOrDefault(0) ?? "");
                        insertParams.Add("@l2", levelParts.ElementAtOrDefault(1) ?? "");
                        insertParams.Add("@l3", levelParts.ElementAtOrDefault(2) ?? "");
                        insertParams.Add("@l4", levelParts.ElementAtOrDefault(3) ?? "");
                        insertParams.Add("@l5", levelParts.ElementAtOrDefault(4) ?? "");
                        insertParams.Add("@l6", levelParts.ElementAtOrDefault(5) ?? "");

                        // Add name parts (l1_name from nameParts[0], rest skipped like above)
                        insertParams.Add("@l1_name", levelNames.ElementAtOrDefault(0) ?? "");
                        insertParams.Add("@l2_name", levelNames.ElementAtOrDefault(1) ?? "");
                        insertParams.Add("@l3_name", levelNames.ElementAtOrDefault(2) ?? "");
                        insertParams.Add("@l4_name", levelNames.ElementAtOrDefault(3) ?? "");
                        insertParams.Add("@l5_name", levelNames.ElementAtOrDefault(4) ?? "");
                        insertParams.Add("@l6_name", levelNames.ElementAtOrDefault(5) ?? "");

                        insertParams.Add("@hashString", hashString);

                        dataLibrary.SQLExecuteNonQuery(insertSql, insertParams, true);

                        //TODO:based on success dataLibrary.SQLExecuteNonQuery(insertSql, insertParams, true);
                        //update this to void UpdateChangeLogStatus(DataLibraryHelper dataLibrary, int payloadId, string changeType, string operation, string statusRemarks) pass the value to Operation = "New" and ChangeType = "OfficeHierarchy" and pass the payloadId
                        // 2. Based on success, update the StatusRemarks and IsActive
                        UpdateChangeLogStatus(dataLibrary, payloadId,
                            change.ChangeType,  // ChangeType
                            request.Operation,  // Operation
                            "Success", payloadNextId          // or "Internal Updates", "Failed to process", etc. based on logic
                        );
                    }
                    else
                    {
                        UpdateChangeLogStatus(dataLibrary, payloadId,
                            change.ChangeType,  // ChangeType
                            request.Operation,  // Operation
                            "No Change", payloadNextId         // or "Internal Updates", "Failed to process", etc. based on logic
                        );
                    }
                }
                else if (request.Operation == "Update")
                {
                    var newLevelParts = GetLevels(newParts);
                    var oldLevelParts = GetLevels(oldParts);
                    var levelNames = GetLevelNames(newNames);

                    string newHashString = ComposeHashString(newParts);
                    string oldHashString = ComposeHashString(oldParts);

                    newhashstring = newHashString;
                    newhash = newHashString;
                    oldhash = oldHashString;
                    //Check if new hash already exists
                    var checkNewHashParams = new ParameterCollection();
                    string checkSql = "SELECT COUNT(*) FROM hierarchy WHERE hash = MD5(@hashString)";
                    checkNewHashParams.Add("@hashString", newHashString);
                    int newHashExists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkSql, checkNewHashParams, null));
                    //Check the new hash string not available in database.. todo: Insert
                    if (newHashExists == 0)
                    {
                        string insertSql_new = @"
                        INSERT INTO public.hierarchy(
                            definitionid, l1, l2, l3, l4, l5, l6, hash,
                            l1_name, l2_name, l3_name, l4_name, l5_name, l6_name)
                        VALUES (
                            1, @l1, @l2, @l3, @l4, @l5, @l6, MD5(@hashString),
                            @l1_name, @l2_name, @l3_name, @l4_name, @l5_name, @l6_name)";

                        var insertParams = new ParameterCollection();

                        // Add hierarchy parts (l1 is the original first part)
                        insertParams.Add("@l1", newLevelParts.ElementAtOrDefault(0) ?? "");
                        insertParams.Add("@l2", newLevelParts.ElementAtOrDefault(1) ?? "");
                        insertParams.Add("@l3", newLevelParts.ElementAtOrDefault(2) ?? "");
                        insertParams.Add("@l4", newLevelParts.ElementAtOrDefault(3) ?? "");
                        insertParams.Add("@l5", newLevelParts.ElementAtOrDefault(4) ?? "");
                        insertParams.Add("@l6", newLevelParts.ElementAtOrDefault(5) ?? "");

                        // Add name parts (l1_name from nameParts[0], rest skipped like above)
                        insertParams.Add("@l1_name", levelNames.ElementAtOrDefault(0) ?? "");
                        insertParams.Add("@l2_name", levelNames.ElementAtOrDefault(1) ?? "");
                        insertParams.Add("@l3_name", levelNames.ElementAtOrDefault(2) ?? "");
                        insertParams.Add("@l4_name", levelNames.ElementAtOrDefault(3) ?? "");
                        insertParams.Add("@l5_name", levelNames.ElementAtOrDefault(4) ?? "");
                        insertParams.Add("@l6_name", levelNames.ElementAtOrDefault(5) ?? "");

                        insertParams.Add("@hashString", newhashstring);

                        dataLibrary.SQLExecuteNonQuery(insertSql_new, insertParams, true);
                    }
                    //Check the new hash string, if available then Only update name fields if structure already exists
                    else if (newHashExists > 0)
                    {
                        var updateNamesOnlyParams = new ParameterCollection();
                        updateNamesOnlyParams.Add("@hashString", newHashString);
                        updateNamesOnlyParams.Add("@l1_name", levelNames.ElementAtOrDefault(0) ?? "");
                        updateNamesOnlyParams.Add("@l2_name", levelNames.ElementAtOrDefault(1) ?? "");
                        updateNamesOnlyParams.Add("@l3_name", levelNames.ElementAtOrDefault(2) ?? "");
                        updateNamesOnlyParams.Add("@l4_name", levelNames.ElementAtOrDefault(3) ?? "");
                        updateNamesOnlyParams.Add("@l5_name", levelNames.ElementAtOrDefault(4) ?? "");
                        updateNamesOnlyParams.Add("@l6_name", levelNames.ElementAtOrDefault(5) ?? "");
                        string updateNamesSql = @"
                               UPDATE hierarchy SET 
                                   l1_name = @l1_name, l2_name = @l2_name, l3_name = @l3_name,
                                   l4_name = @l4_name, l5_name = @l5_name, l6_name = @l6_name
                               WHERE hash = MD5(@hashString)";
                        dataLibrary.SQLExecuteNonQuery(updateNamesSql, updateNamesOnlyParams, true);
                        // 2. Based on success, update the StatusRemarks and IsActive
                        UpdateChangeLogStatus(dataLibrary, payloadId,
                            change.ChangeType,  // ChangeType
                            request.Operation,  // Operation
                            "No Change", payloadNextId        // or "Internal Updates", "Failed to process", etc. based on logic
                        );
                    }
                    //Only execute this block if both newHashString and oldHashString have valid, non-empty, non-whitespace values
                    else if (!string.IsNullOrWhiteSpace(newHashString) && !string.IsNullOrWhiteSpace(oldHashString))
                    {
                        //Only perform full update if structure (L1–L6) changed
                        var updateParams = new ParameterCollection();
                        updateParams.Add("@newL1", newLevelParts.ElementAtOrDefault(0) ?? "");
                        updateParams.Add("@newL2", newLevelParts.ElementAtOrDefault(1) ?? "");
                        updateParams.Add("@newL3", newLevelParts.ElementAtOrDefault(2) ?? "");
                        updateParams.Add("@newL4", newLevelParts.ElementAtOrDefault(3) ?? "");
                        updateParams.Add("@newL5", newLevelParts.ElementAtOrDefault(4) ?? "");


                        updateParams.Add("@oldL1", oldLevelParts.ElementAtOrDefault(0) ?? "");
                        updateParams.Add("@oldL2", oldLevelParts.ElementAtOrDefault(1) ?? "");
                        updateParams.Add("@oldL3", oldLevelParts.ElementAtOrDefault(2) ?? "");
                        updateParams.Add("@oldL4", oldLevelParts.ElementAtOrDefault(3) ?? "");
                        updateParams.Add("@oldL5", oldLevelParts.ElementAtOrDefault(4) ?? "");

                        updateParams.Add("@newHashString", newHashString);
                        updateParams.Add("@oldHashString", oldHashString);

                        // Optional: Add name fields
                        updateParams.Add("@l1_name", levelNames.ElementAtOrDefault(0) ?? "");
                        updateParams.Add("@l2_name", levelNames.ElementAtOrDefault(1) ?? "");
                        updateParams.Add("@l3_name", levelNames.ElementAtOrDefault(2) ?? "");
                        updateParams.Add("@l4_name", levelNames.ElementAtOrDefault(3) ?? "");
                        updateParams.Add("@l5_name", levelNames.ElementAtOrDefault(4) ?? "");

                        string updateSql = @"
                           UPDATE hierarchy SET 
                               l1 = @newL1, l2 = @newL2, l3 = @newL3, l4 = @newL4, l5 = @newL5,
                               hash = MD5(@newHashString),
                               l1_name = @l1_name, l2_name = @l2_name, l3_name = @l3_name,
                               l4_name = @l4_name, l5_name = @l5_name
                           WHERE hash = MD5(@oldHashString)";

                        dataLibrary.SQLExecuteNonQuery(updateSql, updateParams, true);


                        // 2. Based on success, update the StatusRemarks and IsActive
                        UpdateChangeLogStatus(dataLibrary, payloadId,
                            change.ChangeType,  // ChangeType
                            request.Operation,  // Operation
                            "Success", payloadNextId // or "Internal Updates", "Failed to process", etc. based on logic
                        );
                    }
                    else
                    {
                        UpdateChangeLogStatus(dataLibrary, payloadId,
                            change.ChangeType,  // ChangeType
                            request.Operation,  // Operation
                            "No Change", payloadNextId         // or "Internal Updates", "Failed to process", etc. based on logic
                        );
                    }

                }
            }
            if (change.ChangeType == "NetworkHierarchy")
            {
                string[] newParts = newCode?.Split("$$");
                string[] oldParts = oldCode?.Split("$$");
                string[] newNames = newName?.Split("$$");

                if (newParts == null || newParts.Length < 2)
                    return;

                string substationCode = SafeGet(newParts, 0);
                string feederCode = SafeGet(newParts, 1);
                string dtCode = SafeGet(newParts, 2);  // Will return null if not present

                string substationName = SafeGet(newNames, 0) ?? "";
                string feederName = SafeGet(newNames, 1) ?? "";
                string dtName = SafeGet(newNames, 2) ?? "";

                // Compose hashes from new and old codes



                if (request.Operation == "New")
                {
                    // Check if new hash exists in network_hierarchy
                    var param = new ParameterCollection();
                    param.Add("@hash", newhash);
                    string checkHashSql = "SELECT id FROM hierarchy WHERE hash = MD5(@hash)";
                    var existingId = dataLibrary.ExecuteScalar(checkHashSql, param, null);
                    bool hashExists = existingId != DBNull.Value;
                    if (hashExists)
                    {
                        // Insert full structure (substation, feeder, dt and mapping)
                        //check the hashExists = True and also check it existingId is not available in substation

                        finalstatusofInsertion = InsertNetworkHierarchy(dataLibrary, newParts, oldParts, newNames, newhash, Convert.ToInt32(existingId), request.Operation);
                    }
                    UpdateChangeLogStatus(dataLibrary, payloadId, change.ChangeType, request.Operation, finalstatusofInsertion, payloadNextId);
                }
                else if (request.Operation == "Update")
                {
                    // Check if new hash exists in network_hierarchy
                    var param = new ParameterCollection();
                    param.Add("@hash", !string.IsNullOrWhiteSpace(oldhash) ? oldhash : newhash); //param.Add("@hash", oldhash);
                    string checkHashSql = "SELECT id FROM hierarchy WHERE hash = MD5(@hash)";
                    var existingId = dataLibrary.ExecuteScalar(checkHashSql, param, null);
                    bool hashExists = existingId != null;
                    if (hashExists)
                    {
                        finalstatusofInsertion = InsertNetworkHierarchy(dataLibrary, newParts, oldParts, newNames, oldhash, Convert.ToInt32(existingId), request.Operation);
                    }
                    UpdateChangeLogStatus(dataLibrary, payloadId, change.ChangeType, request.Operation, finalstatusofInsertion, payloadNextId);
                }
            }
            //TODO: MI Hierarchy
            if (change.ChangeType == "MeterInstallation")
            {

            }

        }
        private string SafeGet(string[] array, int index)
        {
            return (array != null && index >= 0 && index < array.Length) ? array[index] : null;
        }
        //Helper method: Insert or Upsert Network Hierarchy
        public bool DoesMeterExist(string meterNumber)
        {
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();

            var param = new ParameterCollection();
            param.Add("@meterNumber", meterNumber);

            const string query = "SELECT id FROM meterinstallation WHERE mtrno = @meterNumber";

            object result = dataLibrary.ExecuteScalar(query, param, null);

            int id = result != null ? Convert.ToInt32(result) : 0;

            return id > 0;
        }
        string InsertNetworkHierarchy(DataLibraryHelper dataLibrary, string[] newcodes, string[] oldcodes, string[] names, string hash, int existingId, string operation)
        {
            string status = string.Empty;
            int substationInserted = 0, substationUpdated = 0;
            int feederInserted = 0, feederUpdated = 0;
            int dtInserted = 0, dtUpdated = 0;
            int mappingInserted = 0, mappingUpdated = 0;


            int substationId;
            // Insert or update substation
            var substationParam = new ParameterCollection();

            substationParam.Add("@code", SafeGet(newcodes, 0));
            substationParam.Add("@oldcode", SafeGet(oldcodes, 0));
            substationParam.Add("@name", names.ElementAtOrDefault(0) ?? null);
            substationParam.Add("@ofclhrchy", existingId);
            if (operation == "New")
            {
                string checkSubstation = "SELECT id FROM substation WHERE substationcode = @code AND ofclhrchy = @ofclhrchy ";
                var substationExists = dataLibrary.ExecuteScalar(checkSubstation, substationParam, null);
                substationId = Convert.ToInt32(substationExists);
                if (substationExists != null)
                {

                    string updateSubstation = "UPDATE substation SET substationname = @name WHERE substationcode = @code AND ofclhrchy = @ofclhrchy";
                    dataLibrary.SQLExecuteNonQuery(updateSubstation, substationParam, true);
                    substationUpdated++;

                }
                else
                {
                    string insertSubstation = "INSERT INTO substation(substationcode, substationname, ofclhrchy) VALUES (@code, @name, @ofclhrchy) ";
                    substationId = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(insertSubstation, substationParam, true));
                    substationInserted++;
                    //Fetch substation id after insertion
                    //substationId = Convert.ToInt32(dataLibrary.ExecuteScalar(checkSubstation, substationParam, null));
                }

                // Insert or update feeder
                var feederParam = new ParameterCollection();
                feederParam.Add("@code", SafeGet(newcodes, 1));
                feederParam.Add("@oldcode", SafeGet(oldcodes, 1));
                feederParam.Add("@name", names.ElementAtOrDefault(1) ?? "");
                feederParam.Add("@ofclhrchy", existingId);
                feederParam.Add("@pss", substationId);
                string checkFeeder = "SELECT feedercode FROM feedermaster WHERE feedercode = @code AND pss = @pss AND ofclhrchy = @ofclhrchy";
                var feederExists = dataLibrary.ExecuteScalar(checkFeeder, feederParam, null);

                if (feederExists != null)
                {
                    string updateFeeder = "UPDATE feedermaster SET feedername = @name WHERE feedercode = @code AND pss = @pss AND ofclhrchy = @ofclhrchy";
                    dataLibrary.SQLExecuteNonQuery(updateFeeder, feederParam, true);
                    feederUpdated++;
                }
                else if (!string.IsNullOrEmpty(SafeGet(newcodes, 1)) && existingId > 0)
                {
                    string insertFeeder = "INSERT INTO feedermaster(feedercode, feedername, ofclhrchy, pss,feedercapacity) VALUES (@code, @name, @ofclhrchy, @pss,0)";
                    dataLibrary.SQLExecuteNonQuery(insertFeeder, feederParam, true);
                    feederInserted++;
                }
                // Insert or update DT
                var dtParam = new ParameterCollection();
                dtParam.Add("@code", SafeGet(newcodes, 2));
                dtParam.Add("@oldcode", SafeGet(oldcodes, 2));
                dtParam.Add("@name", names.ElementAtOrDefault(2) ?? null);
                dtParam.Add("@ofclhrchy", existingId);
                string checkDt = "SELECT dtcode FROM dtmaster WHERE dtcode = @code AND ofclhrchy = @ofclhrchy";
                var dtExists = dataLibrary.ExecuteScalar(checkDt, dtParam, null);

                if (dtExists != null)
                {
                    string updateDt = "UPDATE dtmaster SET dtname = @name WHERE dtcode = @code AND ofclhrchy = @ofclhrchy";
                    dataLibrary.SQLExecuteNonQuery(updateDt, dtParam, true);
                    dtUpdated++;
                }
                else if (!string.IsNullOrEmpty(SafeGet(newcodes, 2)) && existingId > 0)
                {
                    string insertDt = "INSERT INTO dtmaster(dtcode, dtname, ofclhrchy, dtcapacity,typeofdt) VALUES (@code, @name, @ofclhrchy,0,'Public')";
                    dataLibrary.SQLExecuteNonQuery(insertDt, dtParam, true);
                    dtInserted++;
                }

                // Insert feeder-dt mapping if not exists
                // Check both values before proceeding
                if (!string.IsNullOrWhiteSpace(SafeGet(newcodes, 1)) && !string.IsNullOrWhiteSpace(SafeGet(newcodes, 2)))
                {
                    var mappingParam = new ParameterCollection();
                    mappingParam.Add("@feedercode", SafeGet(newcodes, 1));
                    mappingParam.Add("@dtcode", SafeGet(newcodes, 2));
                    string checkMapping = "SELECT COUNT(*) FROM feederdtmapping WHERE feedercode = @feedercode AND dtcode = @dtcode";
                    var mappingExists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkMapping, mappingParam, null));
                    if (mappingExists == 0)
                    {
                        string insertMapping = "INSERT INTO feederdtmapping(feedercode, dtcode) VALUES (@feedercode, @dtcode)";
                        dataLibrary.SQLExecuteNonQuery(insertMapping, mappingParam, true);
                        mappingInserted++;
                    }
                }
            }
            else if (operation == "Update")
            {
                // Check if substation with old code exists
                string checkSubstation = "SELECT id FROM substation WHERE substationcode = @oldcode AND ofclhrchy = @ofclhrchy";
                var substationExists = dataLibrary.ExecuteScalar(checkSubstation, substationParam, null);
                substationId = Convert.ToInt32(substationExists);
                if (substationExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 0)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 0)) && existingId > 0)
                {
                    string updateSubstation = @" 
                                UPDATE substation 
                                SET substationcode = @code, substationname = @name 
                                WHERE substationcode = @oldcode AND ofclhrchy = @ofclhrchy";

                    dataLibrary.SQLExecuteNonQuery(updateSubstation, substationParam, true);
                    substationUpdated++;
                    try
                    {
                        UpdateNetworkDeviceCodeComponent("substation", newcodes, oldcodes, existingId, dataLibrary);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    // Check if new substation code already exists
                    string checkNewSubstation = "SELECT id FROM substation WHERE substationcode = @code AND ofclhrchy = @ofclhrchy";
                    var newSubstationExists = dataLibrary.ExecuteScalar(checkNewSubstation, substationParam, null);
                    substationId = Convert.ToInt32(newSubstationExists);
                    if (newSubstationExists == null && !string.IsNullOrEmpty(SafeGet(newcodes, 0)) && existingId > 0)
                    {
                        string insertSubstation = @"
                               INSERT INTO substation(substationcode, substationname, ofclhrchy) 
                               VALUES (@code, @name, @ofclhrchy)";

                        substationId = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(insertSubstation, substationParam, true));
                        substationInserted++;
                        try
                        {
                            UpdateNetworkDeviceCodeComponent("substation", newcodes, oldcodes, existingId, dataLibrary);
                        }
                        catch (Exception)
                        {
                        }
                    }

                }
                // Update feeder
                var feederParam = new ParameterCollection();
                feederParam.Add("@code", SafeGet(newcodes, 1));
                feederParam.Add("@oldcode", SafeGet(oldcodes, 1));
                feederParam.Add("@name", names.ElementAtOrDefault(1) ?? null);
                feederParam.Add("@ofclhrchy", existingId);
                feederParam.Add("@pss", substationId);
                // Check if feeder with old code exists

                string checkFeeder = "SELECT feedercode FROM feedermaster WHERE feedercode = @oldcode AND pss = @pss limit 1";
                var feederExists = dataLibrary.ExecuteScalar(checkFeeder, feederParam, null);
                if (feederExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 1)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 1)) && existingId > 0)
                {
                    string updateFeeder = "UPDATE feedermaster SET feedercode = @code,feedername = @name WHERE feedercode = @oldcode AND pss = @pss";
                    dataLibrary.SQLExecuteNonQuery(updateFeeder, feederParam, true);
                    feederUpdated++;
                    try
                    {
                        UpdateNetworkDeviceCodeComponent("feeder", newcodes, oldcodes, existingId, dataLibrary);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    // Check if new feeder code already exists
                    string checkNewFeeder = "SELECT feedercode FROM feedermaster WHERE feedercode = @code AND pss = @pss limit 1";
                    var newFeederExists = dataLibrary.ExecuteScalar(checkNewFeeder, feederParam, null);
                    if (newFeederExists == null && !string.IsNullOrEmpty(SafeGet(newcodes, 1)) && existingId > 0 && substationId > 0)
                    {
                        string insertFeeder = "INSERT INTO feedermaster(feedercode, feedername, ofclhrchy, pss,feedercapacity,installedon) VALUES (@code, @name, @ofclhrchy, @pss,0,now())";
                        dataLibrary.SQLExecuteNonQuery(insertFeeder, feederParam, true);
                        feederInserted++;
                    }
                    else if (newFeederExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 1)) && existingId > 0)
                    {
                        string updateFeeder = "UPDATE feedermaster SET feedername = @name, ofclhrchy = @ofclhrchy WHERE feedercode = @code AND pss = @pss";
                        dataLibrary.SQLExecuteNonQuery(updateFeeder, feederParam, true);
                        feederUpdated++;
                        try
                        {
                            UpdateNetworkDeviceCodeComponent("feeder", newcodes, oldcodes, existingId, dataLibrary);
                        }
                        catch (Exception)
                        {
                        }
                    }
                }
                //Update DT
                var dtParam = new ParameterCollection();
                dtParam.Add("@code", SafeGet(newcodes, 2));
                dtParam.Add("@oldcode", SafeGet(oldcodes, 2));
                dtParam.Add("@name", names.ElementAtOrDefault(2) ?? null);
                dtParam.Add("@ofclhrchy", existingId);
                // Check if dt with old code exists
                string checkDt = "SELECT dtcode FROM dtmaster WHERE dtcode = @oldcode limit 1";
                var dtExists = dataLibrary.ExecuteScalar(checkDt, dtParam, null);
                if (dtExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 2)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 2)) && existingId > 0)
                {
                    string updateDt = "UPDATE dtmaster SET dtcode = @code,dtname = @name WHERE dtcode = @oldcode ";
                    dataLibrary.SQLExecuteNonQuery(updateDt, dtParam, true);
                    dtUpdated++;
                    try
                    {
                        UpdateNetworkDeviceCodeComponent("dt", newcodes, oldcodes, existingId, dataLibrary);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    // Check if new feeder code already exists
                    string checknewDt = "SELECT dtcode FROM dtmaster WHERE dtcode = @code limit 1";
                    var dtnewExists = dataLibrary.ExecuteScalar(checknewDt, dtParam, null);
                    if (dtnewExists == null && !string.IsNullOrEmpty(SafeGet(newcodes, 2)) && existingId > 0)
                    {
                        string insertDt = "INSERT INTO dtmaster(dtcode, dtname, ofclhrchy, dtcapacity,typeofdt,installedon) VALUES (@code, @name, @ofclhrchy,0,'Public',now())";
                        dataLibrary.SQLExecuteNonQuery(insertDt, dtParam, true);
                        dtInserted++;
                    }
                    else if (dtnewExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 2)) && existingId > 0)
                    {
                        string updateDt = "UPDATE dtmaster SET dtname = @name, ofclhrchy = @ofclhrchy WHERE dtcode = @code ";
                        dataLibrary.SQLExecuteNonQuery(updateDt, dtParam, true);
                        dtUpdated++;
                        try
                        {
                            UpdateNetworkDeviceCodeComponent("dt", newcodes, oldcodes, existingId, dataLibrary);
                        }
                        catch (Exception)
                        {
                        }

                    }
                }
                // Insert or Update feeder-dt mapping if not exists
                if (!string.IsNullOrWhiteSpace(SafeGet(newcodes, 1)) && !string.IsNullOrWhiteSpace(SafeGet(newcodes, 2)))
                {
                    var mappingParam = new ParameterCollection();
                    mappingParam.Add("@feedercode", SafeGet(newcodes, 1));
                    mappingParam.Add("@oldfeedercode", SafeGet(oldcodes, 1));
                    mappingParam.Add("@dtcode", SafeGet(newcodes, 2));
                    mappingParam.Add("@olddtcode", SafeGet(oldcodes, 2));
                    //check for both old feedercode and dtcode
                    string checkMapping = "SELECT COUNT(*) FROM feederdtmapping WHERE feedercode = @oldfeedercode AND dtcode = @olddtcode";
                    var mappingExists = dataLibrary.ExecuteScalar(checkMapping, mappingParam, null);
                    if (Convert.ToInt16(mappingExists) != 0 && !string.IsNullOrEmpty(SafeGet(oldcodes, 1)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 2)))
                    {
                        string insertMapping = "UPDATE feederdtmapping SET dtcode = @dtcode,feedercode = @feedercode WHERE feedercode = @oldfeedercode AND dtcode = @olddtcode ";
                        dataLibrary.SQLExecuteNonQuery(insertMapping, mappingParam, true);
                        mappingUpdated++;
                    }
                    else
                    {
                        // check for both new feedercode and dtcode
                        string checkNewMapping = "SELECT COUNT(*) FROM feederdtmapping WHERE feedercode = @feedercode AND dtcode = @dtcode";
                        var mappingNewExists = dataLibrary.ExecuteScalar(checkNewMapping, mappingParam, null);
                        if (Convert.ToInt16(mappingNewExists) == 0)
                        {
                            string insertMapping = "INSERT INTO feederdtmapping(feedercode, dtcode) VALUES (@feedercode, @dtcode)";
                            dataLibrary.SQLExecuteNonQuery(insertMapping, mappingParam, true);
                            mappingInserted++;
                        }
                    }
                }
            }
            status = $"Substation: Inserted={substationInserted}, Updated={substationUpdated}; " +
            $"Feeder: Inserted={feederInserted}, Updated={feederUpdated}; " +
            $"DT: Inserted={dtInserted}, Updated={dtUpdated}; " +
            $"Feeder-DT Mapping: Inserted={mappingInserted}, Updated={mappingUpdated}";
            //Determine final status message based on operation type and counters
            bool anyInserted = substationInserted + feederInserted + dtInserted + mappingInserted > 0;
            bool anyUpdated = substationUpdated + feederUpdated + dtUpdated + mappingUpdated > 0;
            string finalStatus;

            if (operation == "New")
            {
                // For New: Nochange if no insertion or updation; Success if any insertion or updation
                if (!anyInserted)
                    finalStatus = "No Change";
                else
                    finalStatus = "Success";
            }
            else if (operation == "Update")
            {
                // For Update: Nochange if no updation; Success if any updation or insertion
                if (!anyUpdated)
                    finalStatus = "No Change";
                else
                    finalStatus = "Success";
            }
            else
            {
                // fallback
                finalStatus = "Unknown operation type";
            }

            // Optionally include detailed counts in final return
            return finalStatus;
        }

        public int UpdateNetworkDeviceCodeComponent(
                                    string componentToUpdate,
                                    string[] newParts,      // Complete new hierarchy [substation, feeder] or [substation, feeder, dt]
                                    string[] codeParts,     // Existing hierarchy [substation, feeder] or [substation, feeder, dt]
                                    int officeHierarchyId,
                                    DataLibraryHelper dataLibrary)
        {
            if (codeParts == null || codeParts.Length < 2 || newParts == null || newParts.Length < 2)
                throw new ArgumentException("Both old and new network hierarchy must have at least [substation, feeder] parts.");

            string oldNwdvccode = string.Join("/", codeParts);
            string newNwdvccode = string.Join("/", newParts);

            // Step 1: Check for full existing nwdvccode
            string fetchFullQuery = @"SELECT nwdvccode FROM meterinstallation 
                              WHERE nwdvccode = @nwdvccode AND ofclhrchy = @ofclhrchy";

            ParameterCollection fullParams = new ParameterCollection();
            fullParams.Add("@nwdvccode", oldNwdvccode);
            fullParams.Add("@ofclhrchy", officeHierarchyId);

            string existingFullCode = Convert.ToString(dataLibrary.ExecuteScalar(fetchFullQuery, fullParams, null));

            if (!string.IsNullOrWhiteSpace(existingFullCode))
            {
                //Full nwdvccode found, perform direct update
                string updateQuery = @"UPDATE meterinstallation 
                               SET nwdvccode = @updatednwdvc 
                               WHERE nwdvccode = @nwdvccode AND ofclhrchy = @ofclhrchy";

                ParameterCollection updateParams = new ParameterCollection();
                updateParams.Add("@updatednwdvc", newNwdvccode);
                updateParams.Add("@nwdvccode", oldNwdvccode);
                updateParams.Add("@ofclhrchy", officeHierarchyId);
                return Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(updateQuery, updateParams, true));
            }
            else
            {
                // Full code not found, perform component-wise search
                if (string.IsNullOrWhiteSpace(componentToUpdate))
                    throw new Exception($"Full nwdvccode '{oldNwdvccode}' not found. Component name required for partial update.");

                componentToUpdate = componentToUpdate.ToLower();
                string condition = "";
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@ofclhrchy", officeHierarchyId);

                switch (componentToUpdate)
                {
                    case "substation":
                        condition = "split_part(nwdvccode, '/', 1) = @oldValue";
                        parameters.Add("@oldValue", codeParts[0]);
                        // Search
                        string querySubstation = $@"SELECT nwdvccode FROM meterinstallation 
                                            WHERE {condition} AND ofclhrchy = @ofclhrchy";

                        string existsSubstation = Convert.ToString(dataLibrary.ExecuteScalar(querySubstation, parameters, null));
                        if (string.IsNullOrWhiteSpace(existsSubstation))
                            throw new Exception($"Substation code '{codeParts[0]}' not found.");

                        // Update
                        string updateSubstation = @"
                               UPDATE meterinstallation 
                               SET nwdvccode = concat(@newValue, '/', split_part(nwdvccode, '/', 2), 
                                   CASE WHEN array_length(string_to_array(nwdvccode, '/'), 1) = 3 THEN concat('/', split_part(nwdvccode, '/', 3)) ELSE '' END)
                               WHERE split_part(nwdvccode, '/', 1) = @oldValue AND ofclhrchy = @ofclhrchy";

                        parameters.Add("@newValue", newParts[0]);
                        return Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(updateSubstation, parameters, true));

                    case "feeder":
                        if (codeParts.Length < 2 || newParts.Length < 2)
                            throw new Exception("Feeder code missing.");

                        condition = "split_part(nwdvccode, '/', 2) = @oldValue";
                        parameters.Add("@oldValue", codeParts[1]);

                        string queryFeeder = $@"SELECT nwdvccode FROM meterinstallation 
                                        WHERE {condition} AND ofclhrchy = @ofclhrchy";

                        string existsFeeder = Convert.ToString(dataLibrary.ExecuteScalar(queryFeeder, parameters, null));
                        if (string.IsNullOrWhiteSpace(existsFeeder))
                            throw new Exception($"Feeder code '{codeParts[1]}' not found.");

                        string updateFeeder = @"
                    UPDATE meterinstallation 
                    SET nwdvccode = concat(split_part(nwdvccode, '/', 1), '/', @newValue, 
                        CASE WHEN array_length(string_to_array(nwdvccode, '/'), 1) = 3 THEN concat('/', split_part(nwdvccode, '/', 3)) ELSE '' END)
                    WHERE split_part(nwdvccode, '/', 2) = @oldValue AND ofclhrchy = @ofclhrchy";

                        parameters.Add("@newValue", newParts[1]);
                        return Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(updateFeeder, parameters, true));

                    case "dt":
                        if (codeParts.Length != 3 || newParts.Length != 3)
                            throw new Exception("DT code missing.");

                        condition = "split_part(nwdvccode, '/', 3) = @oldValue";
                        parameters.Add("@oldValue", codeParts[2]);

                        string queryDt = $@"SELECT nwdvccode FROM meterinstallation 
                                    WHERE {condition} AND ofclhrchy = @ofclhrchy";

                        string existsDt = Convert.ToString(dataLibrary.ExecuteScalar(queryDt, parameters, null));
                        if (string.IsNullOrWhiteSpace(existsDt))
                            throw new Exception($"DT code '{codeParts[2]}' not found.");

                        string updateDt = @"
                    UPDATE meterinstallation 
                    SET nwdvccode = concat(split_part(nwdvccode, '/', 1), '/', split_part(nwdvccode, '/', 2), '/', @newValue)
                    WHERE split_part(nwdvccode, '/', 3) = @oldValue AND ofclhrchy = @ofclhrchy";

                        parameters.Add("@newValue", newParts[2]);
                        return Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(updateDt, parameters, true));

                    default:
                        throw new ArgumentException($"Unknown component '{componentToUpdate}'. Allowed: substation, feeder, dt.");
                }
            }
        }
        public void UpdateMeterHierarchy(string meterNumber, string newCode)
        {
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();

            // Prepare a variable to capture response payload
            string responsePayloadJson = string.Empty;

            try
            {
                // 1. Validate meter number & hierarchy code
                if (string.IsNullOrWhiteSpace(meterNumber) || string.IsNullOrWhiteSpace(newCode))
                    throw new ArgumentException("Meter number and hierarchy code must be provided");

                var levels = newCode.Split("$$");
                if (levels.Length != 6 && levels.Length != 7)
                    throw new InvalidOperationException("Invalid hierarchy code structure");

                // 2. Check if meter exists
                var meterParam = new ParameterCollection();
                meterParam.Add("@mtrno", meterNumber);

                string checkMeter = "SELECT COUNT(*) FROM meterinstallation WHERE mtrno = @mtrno";
                var meterExists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkMeter, meterParam, null));
                if (meterExists == 0)
                    throw new KeyNotFoundException("Meter not found in system");

                // 3. Prepare hash using only first 4 levels
                string hierarchyHashString = string.Join("$", levels.Take(4)); // Only L1-L4
                var hashParam = new ParameterCollection();
                hashParam.Add("@hash", MD5Hash(hierarchyHashString.ToLower()));

                string selectHierarchy = "SELECT id FROM hierarchy WHERE hash = @hash";
                var hierarchyIdObj = dataLibrary.ExecuteScalar(selectHierarchy, hashParam, null);
                if (hierarchyIdObj == null || hierarchyIdObj == DBNull.Value)
                    throw new InvalidOperationException("Hierarchy not found");

                int hierarchyId = Convert.ToInt32(hierarchyIdObj);

                // 4. Prepare NW Device Code
                string nwDvCode = levels.Length == 7
                    ? $"{levels[4]}/{levels[5]}/{levels[6]}"
                    : $"{levels[4]}/{levels[5]}";

                // 5. Update meter installation
                var updateParam = new ParameterCollection();
                updateParam.Add("@ofclhrchy", hierarchyId);
                updateParam.Add("@nwdvccode", nwDvCode);
                updateParam.Add("@mtrno", meterNumber);

                string updateMeter = "UPDATE meterinstallation SET ofclhrchy = @ofclhrchy, nwdvccode = @nwdvccode WHERE mtrno = @mtrno";
                int rowsAffected = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(updateMeter, updateParam, true));

                // ** change: Prepare response payload based on result
                responsePayloadJson = JsonSerializer.Serialize(new
                {
                    Status = rowsAffected > 0 ? "Success" : "NoRowsUpdated",
                    Message = rowsAffected > 0 ? "Meter hierarchy updated successfully" : "No record updated",
                    MeterNumber = meterNumber,
                    HierarchyId = hierarchyId,
                    NwDeviceCode = nwDvCode
                });
            }
            catch (Exception ex)
            {
                // ** change: On failure, still capture response payload with error
                responsePayloadJson = JsonSerializer.Serialize(new
                {
                    Status = "Failed",
                    Message = ex.Message,
                    MeterNumber = meterNumber,
                    StackTrace = ex.StackTrace
                });

                throw; // rethrow so upper layer can handle
            }
            finally
            {
                // ** change: Always log both request + response payloads (even in failure)
                InsertChangeLogForMeterUpdate(dataLibrary, meterNumber, newCode, responsePayloadJson);
            }
        }

        // ** change: helper function to always log request + response payloads to ChangeLogs
        private void InsertChangeLogForMeterUpdate(DataLibraryHelper dataLibrary, string meterNumber, string newCode, string responsePayload)
        {
            int payloadId = GetNextPayloadId();
            Guid payloadNextId = GetNextPayloadNextId();

            // ** change: Construct full request payload (as received)
            var requestPayload = new
            {
                Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                Id = meterNumber,
                Operation = "Update",
                Changes = new[]
                {
                    new
                    {
                        ChangeType = "MeterInstallation",
                        ChangeTypeValue = new
                        {
                            new_code = newCode
                        }
                    }
                }
            };

            string requestPayloadJson = JsonSerializer.Serialize(requestPayload);

            // ** change: Deserialize response to extract Status for StatusRemarks column
            string statusRemarks = "Received"; // default
            try
            {
                var responseObj = JsonSerializer.Deserialize<JsonElement>(responsePayload);

                // ** change: Try to extract "Status" from the Response object
                if (responseObj.TryGetProperty("Status", out JsonElement statusElement))
                {
                    statusRemarks = statusElement.GetString() ?? "Received";
                }
                else if (responseObj.TryGetProperty("Response", out JsonElement innerResponse) &&
                         innerResponse.TryGetProperty("Status", out JsonElement innerStatus))
                {
                    // ** change: Handle nested { Response: { Status: ... } } format
                    statusRemarks = innerStatus.GetString() ?? "Received";
                }
            }
            catch
            {
                // ** change: In case of invalid JSON or missing property, keep default "Received"
                statusRemarks = "Received";
            }

            // ** change: Combine both request & response payloads
            var fullLogPayload = new
            {
                Request = JsonSerializer.Deserialize<object>(requestPayloadJson),
                Response = JsonSerializer.Deserialize<object>(responsePayload)
            };

            // ** change: Updated SQL to use dynamic StatusRemarks from Response.Status
            string insertQuery = @"
                  INSERT INTO ChangeLogs (
                      PayloadId, EntityID, ChangeType, Operation,
                      OldCode, OldName, NewCode, NewName,
                      StatusRemarks, IsActive, FullPayload, UpdatedAt, PayloadNextId
                  )
                  VALUES (
                      @PayloadId, @EntityID, @ChangeType, @Operation,
                      NULL, NULL, NULL, NULL,
                      @StatusRemarks, TRUE, @FullPayload, NOW(), @PayloadNextId
                  )";

            var parameters = new ParameterCollection();
            parameters.Add("@PayloadId", payloadId);
            parameters.Add("@EntityID", meterNumber);
            parameters.Add("@ChangeType", "MeterInstallation");
            parameters.Add("@Operation", "Update");
            parameters.Add("@StatusRemarks", statusRemarks); // ** change: dynamic status
            parameters.Add("@FullPayload", JsonSerializer.Serialize(fullLogPayload));
            parameters.Add("@PayloadNextId", payloadNextId);

            // ** change: Execute insert with status-based remarks
            dataLibrary.SQLExecuteNonQuery(insertQuery, parameters, true);
        }


        #region Async 
        //Maintaing the alternative approach for out and ref 
        public record HierarchyUpdateResult(bool Success, string NewHash, string OldHash);
        private async Task<Guid> GetNextPayloadNextIdAsync()
        {
            // Still uses Guid.NewGuid(), but wrapped in Task for async consistency
            return await Task.FromResult(Guid.NewGuid());
        }
        private async Task<int> GetNextPayloadIdAsync()
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    string query = "SELECT COALESCE(MAX(payloadid), 0) FROM ChangeLogs;";

                    //  Use asynchronous scalar execution
                    object result = await dataLibrary.ExecuteScalarAsync(query, null);

                    int currentMax = Convert.ToInt32(result);
                    return currentMax == 0 ? 1 : currentMax + 1;
                }
            }
            catch (Exception ex)
            {
                // Log the error (optional but recommended)
                Console.WriteLine($"Error fetching next PayloadId: {ex.Message}");

                // Fallback: generate a random 7-digit number
                Random random = new Random();
                return random.Next(1000000, 9999999); // 7-digit random number
            }
        }
        public async Task<bool> DoesMeterExistAsync(string meterNumber)
        {
            if (string.IsNullOrWhiteSpace(meterNumber))
                throw new ArgumentException("Meter number cannot be null or empty", nameof(meterNumber));

            using var dataLibrary = base.GetDataLibraryInstance();

            var param = new ParameterCollection();
            param.Add("@meterNumber", meterNumber);

            const string query = "SELECT id FROM meterinstallation WHERE mtrno = @meterNumber";

            object result = await dataLibrary.ExecuteScalarAsync(query, param, null);
            int id = result != null ? Convert.ToInt32(result) : 0;

            return id > 0;
        }

        public async Task<List<ChangeLogResponse>> SaveHierarchyChangesAsync(HierarchyChangeRequest request)
        {
            // Serialize request payload
            var fullPayload = JsonSerializer.Serialize(request);

            int rowsInserted = 0;
            int payloadId = await GetNextPayloadIdAsync();
            Guid payloadNextId = await GetNextPayloadNextIdAsync();

            string newHash = null;
            string oldHash = null;

            var responses = new List<ChangeLogResponse>();

            // ** Open DB connection once outside loop for performance **
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                foreach (var change in request.Changes)
                {
                    var values = change.ChangeTypeValue;

                    string oldCode = values.ContainsKey("old_code") ? values["old_code"] : null;
                    string oldName = values.ContainsKey("old_name") ? values["old_name"] : null;
                    string newCode = values.GetValueOrDefault("new_code");
                    string newName = values.GetValueOrDefault("new_name");

                    const string sqlQuery = @"
                          INSERT INTO ChangeLogs (
                              PayloadId, EntityID, ChangeType, Operation,
                              OldCode, OldName, NewCode, NewName,
                              StatusRemarks, IsActive, FullPayload, UpdatedAt, payloadNextId
                          ) VALUES (
                              @PayloadId, @EntityID, @ChangeType, @Operation,
                              @OldCode, @OldName, @NewCode, @NewName,
                              'Received', TRUE, @FullPayload, NOW(), @payloadNextId
                          ) ";

                    var parameters = new ParameterCollection();
                    parameters.Add("@PayloadId", payloadId);
                    parameters.Add("@EntityID", request.Id);
                    parameters.Add("@ChangeType", change.ChangeType);
                    parameters.Add("@Operation", request.Operation);
                    parameters.Add("@OldCode", oldCode);
                    parameters.Add("@OldName", oldName);
                    parameters.Add("@NewCode", newCode);
                    parameters.Add("@NewName", newName);
                    parameters.Add("@FullPayload", fullPayload);
                    parameters.Add("@payloadNextId", payloadNextId);

                    // Execute insert and check affected rows
                    int affected = Convert.ToInt32(await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true));
                    rowsInserted += affected;

                    if (affected > 0)
                    {
                        // Perform hierarchy update after successful insert
                        var updateResult = await PerformInternalHierarchyUpdateAsync(
                            change, request, newCode, newName, oldCode, oldName,
                            dataLibrary, payloadId, newHash, oldHash, payloadNextId);

                        newHash = updateResult.NewHash;
                        oldHash = updateResult.OldHash;

                        // ** Updated ChangeLogResponse (removed Payload/Entity fields) **
                        responses.Add(new ChangeLogResponse
                        {
                            ChangeType = change.ChangeType,
                            Operation = request.Operation,
                            StatusRemarks = "Success",  // ** changed from "Received" to "Success" for clarity **
                            IsActive = true,
                            Timestamp = DateTime.UtcNow  // ** uses UTC timestamp as per class definition **
                        });
                    }
                    else
                    {
                        // Add response for failed insert
                        responses.Add(new ChangeLogResponse
                        {
                            ChangeType = change.ChangeType,
                            Operation = request.Operation,
                            StatusRemarks = "Failed",   // ** changed from "Failed to insert" to "Failed" to align enum style **
                            IsActive = false,
                            Timestamp = DateTime.UtcNow
                        });
                    }
                }
            }

            return responses;
        }

        public async Task UpdateMeterHierarchyAsync(string meterNumber, string newCode)
        {
            using DataLibraryHelper dataLibrary = base.GetDataLibraryInstance(); // ? regular using

            string responsePayloadJson = string.Empty;

            try
            {
                // 1. Validate inputs
                if (string.IsNullOrWhiteSpace(meterNumber) || string.IsNullOrWhiteSpace(newCode))
                    throw new ArgumentException("Meter number and hierarchy code must be provided");

                var levels = newCode.Split("$$");
                if (levels.Length != 6 && levels.Length != 7)
                    throw new InvalidOperationException("Invalid hierarchy code structure");

                // 2. Check if meter exists
                var meterParam = new ParameterCollection();
                meterParam.Add("@mtrno", meterNumber);

                string checkMeter = "SELECT COUNT(*) FROM meterinstallation WHERE mtrno = @mtrno";
                var meterExistsObj = await dataLibrary.ExecuteScalarAsync(checkMeter, meterParam, null);
                int meterExists = Convert.ToInt32(meterExistsObj);

                if (meterExists == 0)
                    throw new KeyNotFoundException("Meter not found in system");

                // 3. Compute hash (only first 4 levels)
                string hierarchyHashString = string.Join("$", levels.Take(4));
                var hashParam = new ParameterCollection();
                hashParam.Add("@hash", MD5Hash(hierarchyHashString.ToLower()));

                string selectHierarchy = "SELECT id FROM hierarchy WHERE hash = @hash";
                var hierarchyIdObj = await dataLibrary.ExecuteScalarAsync(selectHierarchy, hashParam, null);
                if (hierarchyIdObj == null || hierarchyIdObj == DBNull.Value)
                    throw new InvalidOperationException("Hierarchy not found");

                int hierarchyId = Convert.ToInt32(hierarchyIdObj);

                // 4. Build network device code
                string nwDvCode = levels.Length == 7
                    ? $"{levels[4]}/{levels[5]}/{levels[6]}"
                    : $"{levels[4]}/{levels[5]}";

                // 5. Update meter installation
                var updateParam = new ParameterCollection();
                updateParam.Add("@ofclhrchy", hierarchyId);
                updateParam.Add("@nwdvccode", nwDvCode);
                updateParam.Add("@mtrno", meterNumber);

                string updateMeter = "UPDATE meterinstallation SET ofclhrchy = @ofclhrchy, nwdvccode = @nwdvccode WHERE mtrno = @mtrno";
                int rowsAffected = Convert.ToInt32(await dataLibrary.SQLExecuteNonQueryAsync(updateMeter, updateParam, true));

                // 6. Prepare response payload
                responsePayloadJson = JsonSerializer.Serialize(new
                {
                    Status = rowsAffected > 0 ? "Success" : "NoRowsUpdated",
                    Message = rowsAffected > 0 ? "Meter hierarchy updated successfully" : "No record updated",
                    MeterNumber = meterNumber,
                    HierarchyId = hierarchyId,
                    NwDeviceCode = nwDvCode
                });
            }
            catch (Exception ex)
            {
                // 7. Always capture failure response
                responsePayloadJson = JsonSerializer.Serialize(new
                {
                    Status = "Failed",
                    Message = ex.Message,
                    MeterNumber = meterNumber,
                    StackTrace = ex.StackTrace
                });

                throw;
            }
            finally
            {
                // 8. Always log both request and response payloads (even in failure)
                await InsertChangeLogForMeterUpdateAsync(dataLibrary, meterNumber, newCode, responsePayloadJson);
            }
        }

        private async Task InsertChangeLogForMeterUpdateAsync(DataLibraryHelper dataLibrary, string meterNumber, string newCode, string responsePayload)
        {
            int payloadId = GetNextPayloadId();
            Guid payloadNextId = GetNextPayloadNextId();

            // ** Build request payload
            var requestPayload = new
            {
                Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                Id = meterNumber,
                Operation = "Update",
                Changes = new[]
                {
            new
            {
                ChangeType = "MeterInstallation",
                ChangeTypeValue = new { new_code = newCode }
            }
        }
            };

            string requestPayloadJson = JsonSerializer.Serialize(requestPayload);

            // ** Determine StatusRemarks
            string statusRemarks = "Received";
            try
            {
                var responseObj = JsonSerializer.Deserialize<JsonElement>(responsePayload);

                if (responseObj.TryGetProperty("Status", out JsonElement statusElement))
                {
                    statusRemarks = statusElement.GetString() ?? "Received";
                }
                else if (responseObj.TryGetProperty("Response", out JsonElement innerResponse) &&
                         innerResponse.TryGetProperty("Status", out JsonElement innerStatus))
                {
                    statusRemarks = innerStatus.GetString() ?? "Received";
                }
            }
            catch
            {
                statusRemarks = "Received";
            }

            // ** Combine request + response
            var fullLogPayload = new
            {
                Request = JsonSerializer.Deserialize<object>(requestPayloadJson),
                Response = JsonSerializer.Deserialize<object>(responsePayload)
            };

            // ** Insert changelog record
            string insertQuery = @"
                   INSERT INTO ChangeLogs (
                       PayloadId, EntityID, ChangeType, Operation,
                       OldCode, OldName, NewCode, NewName,
                       StatusRemarks, IsActive, FullPayload, UpdatedAt, PayloadNextId
                   )
                   VALUES (
                       @PayloadId, @EntityID, @ChangeType, @Operation,
                       NULL, NULL, NULL, NULL,
                       @StatusRemarks, TRUE, @FullPayload, NOW(), @PayloadNextId
                   )";

            var parameters = new ParameterCollection();
            parameters.Add("@PayloadId", payloadId);
            parameters.Add("@EntityID", meterNumber);
            parameters.Add("@ChangeType", "MeterInstallation");
            parameters.Add("@Operation", "Update");
            parameters.Add("@StatusRemarks", statusRemarks);
            parameters.Add("@FullPayload", JsonSerializer.Serialize(fullLogPayload));
            parameters.Add("@PayloadNextId", payloadNextId);

            await dataLibrary.SQLExecuteNonQueryAsync(insertQuery, parameters, true);
        }

        public async Task<string> InsertNetworkHierarchyAsync(DataLibraryHelper dataLibrary, string[] newcodes, string[] oldcodes, string[] names, string hash, int existingId, string operation)
        {
            string status = string.Empty;
            int substationInserted = 0, substationUpdated = 0;
            int feederInserted = 0, feederUpdated = 0;
            int dtInserted = 0, dtUpdated = 0;
            int mappingInserted = 0, mappingUpdated = 0;


            int substationId;
            // Insert or update substation
            var substationParam = new ParameterCollection();

            substationParam.Add("@code", SafeGet(newcodes, 0));
            substationParam.Add("@oldcode", SafeGet(oldcodes, 0));
            substationParam.Add("@name", names.ElementAtOrDefault(0) ?? null);
            substationParam.Add("@ofclhrchy", existingId);
            if (operation == "New")
            {
                // --- Substation ---
                string checkSubstation = "SELECT id FROM substation WHERE substationcode = @code AND ofclhrchy = @ofclhrchy";
                var substationExists = await dataLibrary.ExecuteScalarAsync(checkSubstation, substationParam, null);
                if (substationExists != null)
                {
                    string updateSubstation = "UPDATE substation SET substationname = @name WHERE substationcode = @code AND ofclhrchy = @ofclhrchy";
                    await dataLibrary.SQLExecuteNonQueryAsync(updateSubstation, substationParam, true);
                    substationUpdated++;
                    substationId = Convert.ToInt32(substationExists);
                }
                else
                {
                    string insertSubstation = "INSERT INTO substation(substationcode, substationname, ofclhrchy) VALUES (@code, @name, @ofclhrchy)";
                    await dataLibrary.SQLExecuteNonQueryAsync(insertSubstation, substationParam, true);
                    substationInserted++;
                    var getInsertedId = "SELECT id FROM substation WHERE substationcode = @code AND ofclhrchy = @ofclhrchy";
                    substationId = Convert.ToInt32(await dataLibrary.ExecuteScalarAsync(getInsertedId, substationParam, null));
                }

                // --- Feeder ---
                var feederParam = new ParameterCollection();
                feederParam.Add("@code", SafeGet(newcodes, 1));
                feederParam.Add("@oldcode", SafeGet(oldcodes, 1));
                feederParam.Add("@name", names.ElementAtOrDefault(1) ?? "");
                feederParam.Add("@ofclhrchy", existingId);
                feederParam.Add("@pss", substationId);

                string checkFeeder = "SELECT feedercode FROM feedermaster WHERE feedercode = @code AND pss = @pss AND ofclhrchy = @ofclhrchy";
                var feederExists = await dataLibrary.ExecuteScalarAsync(checkFeeder, feederParam, null);

                if (feederExists != null)
                {
                    string updateFeeder = "UPDATE feedermaster SET feedername = @name WHERE feedercode = @code AND pss = @pss AND ofclhrchy = @ofclhrchy";
                    await dataLibrary.SQLExecuteNonQueryAsync(updateFeeder, feederParam, true);
                    feederUpdated++;
                }
                else if (!string.IsNullOrEmpty(SafeGet(newcodes, 1)))
                {
                    string insertFeeder = "INSERT INTO feedermaster(feedercode, feedername, ofclhrchy, pss, feedercapacity) VALUES (@code, @name, @ofclhrchy, @pss, 0)";
                    await dataLibrary.SQLExecuteNonQueryAsync(insertFeeder, feederParam, true);
                    feederInserted++;
                }

                // --- DT ---
                var dtParam = new ParameterCollection();
                dtParam.Add("@code", SafeGet(newcodes, 2));
                dtParam.Add("@oldcode", SafeGet(oldcodes, 2));
                dtParam.Add("@name", names.ElementAtOrDefault(2) ?? null);
                dtParam.Add("@ofclhrchy", existingId);

                string checkDt = "SELECT dtcode FROM dtmaster WHERE dtcode = @code AND ofclhrchy = @ofclhrchy";
                var dtExists = await dataLibrary.ExecuteScalarAsync(checkDt, dtParam, null);

                if (dtExists != null)
                {
                    string updateDt = "UPDATE dtmaster SET dtname = @name WHERE dtcode = @code AND ofclhrchy = @ofclhrchy";
                    await dataLibrary.SQLExecuteNonQueryAsync(updateDt, dtParam, true);
                    dtUpdated++;
                }
                else if (!string.IsNullOrEmpty(SafeGet(newcodes, 2)))
                {
                    string insertDt = "INSERT INTO dtmaster(dtcode, dtname, ofclhrchy, dtcapacity, typeofdt) VALUES (@code, @name, @ofclhrchy, 0, 'Public')";
                    await dataLibrary.SQLExecuteNonQueryAsync(insertDt, dtParam, true);
                    dtInserted++;
                }

                // --- Feeder-DT Mapping ---
                if (!string.IsNullOrWhiteSpace(SafeGet(newcodes, 1)) && !string.IsNullOrWhiteSpace(SafeGet(newcodes, 2)))
                {
                    var mappingParam = new ParameterCollection();
                    mappingParam.Add("@feedercode", SafeGet(newcodes, 1));
                    mappingParam.Add("@dtcode", SafeGet(newcodes, 2));

                    string checkMapping = "SELECT COUNT(*) FROM feederdtmapping WHERE feedercode = @feedercode AND dtcode = @dtcode";
                    var mappingExists = Convert.ToInt32(await dataLibrary.ExecuteScalarAsync(checkMapping, mappingParam, null));
                    if (mappingExists == 0)
                    {
                        string insertMapping = "INSERT INTO feederdtmapping(feedercode, dtcode) VALUES (@feedercode, @dtcode)";
                        await dataLibrary.SQLExecuteNonQueryAsync(insertMapping, mappingParam, true);
                        mappingInserted++;
                    }
                }
            }
            else if (operation == "Update")
            {
                // Check if substation with old code exists
                string checkSubstation = "SELECT id FROM substation WHERE substationcode = @oldcode AND ofclhrchy = @ofclhrchy";
                var substationExists = dataLibrary.ExecuteScalar(checkSubstation, substationParam, null);
                substationId = Convert.ToInt32(substationExists);
                if (substationExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 0)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 0)) && existingId > 0)
                {
                    string updateSubstation = @" 
                                UPDATE substation 
                                SET substationcode = @code, substationname = @name 
                                WHERE substationcode = @oldcode AND ofclhrchy = @ofclhrchy";

                    await dataLibrary.SQLExecuteNonQueryAsync(updateSubstation, substationParam, true);
                    substationUpdated++;
                    try
                    {
                        UpdateNetworkDeviceCodeComponent("substation", newcodes, oldcodes, existingId, dataLibrary);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    //Check if new substation code already exists
                    string checkNewSubstation = "SELECT id FROM substation WHERE substationcode = @code AND ofclhrchy = @ofclhrchy";
                    var newSubstationExists = await dataLibrary.ExecuteScalarAsync(checkNewSubstation, substationParam, null);
                    substationId = Convert.ToInt32(newSubstationExists);
                    if (newSubstationExists == null && !string.IsNullOrEmpty(SafeGet(newcodes, 0)) && existingId > 0)
                    {
                        string insertSubstation = @"
                               INSERT INTO substation(substationcode, substationname, ofclhrchy) 
                               VALUES (@code, @name, @ofclhrchy)";

                        substationId = Convert.ToInt32(await dataLibrary.SQLExecuteNonQueryAsync(insertSubstation, substationParam, true));
                        substationInserted++;
                        try
                        {
                            UpdateNetworkDeviceCodeComponent("substation", newcodes, oldcodes, existingId, dataLibrary);
                        }
                        catch (Exception)
                        {
                        }
                    }

                }
                // Update feeder
                var feederParam = new ParameterCollection();
                feederParam.Add("@code", SafeGet(newcodes, 1));
                feederParam.Add("@oldcode", SafeGet(oldcodes, 1));
                feederParam.Add("@name", names.ElementAtOrDefault(1) ?? null);
                feederParam.Add("@ofclhrchy", existingId);
                feederParam.Add("@pss", substationId);
                // Check if feeder with old code exists

                string checkFeeder = "SELECT feedercode FROM feedermaster WHERE feedercode = @oldcode AND pss = @pss limit 1";
                var feederExists = await dataLibrary.ExecuteScalarAsync(checkFeeder, feederParam, null);
                if (feederExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 1)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 1)) && existingId > 0)
                {
                    string updateFeeder = "UPDATE feedermaster SET feedercode = @code,feedername = @name WHERE feedercode = @oldcode AND pss = @pss";
                    await dataLibrary.SQLExecuteNonQueryAsync(updateFeeder, feederParam, true);
                    feederUpdated++;
                    try
                    {
                        UpdateNetworkDeviceCodeComponent("feeder", newcodes, oldcodes, existingId, dataLibrary);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    // Check if new feeder code already exists
                    string checkNewFeeder = "SELECT feedercode FROM feedermaster WHERE feedercode = @code AND pss = @pss limit 1";
                    var newFeederExists = await dataLibrary.ExecuteScalarAsync(checkNewFeeder, feederParam, null);
                    if (newFeederExists == null && !string.IsNullOrEmpty(SafeGet(newcodes, 1)) && existingId > 0 && substationId > 0)
                    {
                        string insertFeeder = "INSERT INTO feedermaster(feedercode, feedername, ofclhrchy, pss,feedercapacity,installedon) VALUES (@code, @name, @ofclhrchy, @pss,0,now())";
                        await dataLibrary.SQLExecuteNonQueryAsync(insertFeeder, feederParam, true);
                        feederInserted++;
                    }
                    else if (newFeederExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 1)) && existingId > 0)
                    {
                        string updateFeeder = "UPDATE feedermaster SET feedername = @name, ofclhrchy = @ofclhrchy WHERE feedercode = @code AND pss = @pss";
                        await dataLibrary.SQLExecuteNonQueryAsync(updateFeeder, feederParam, true);
                        feederUpdated++;
                        try
                        {
                            UpdateNetworkDeviceCodeComponent("feeder", newcodes, oldcodes, existingId, dataLibrary);
                        }
                        catch (Exception)
                        {
                        }
                    }
                }
                //Update DT
                var dtParam = new ParameterCollection();
                dtParam.Add("@code", SafeGet(newcodes, 2));
                dtParam.Add("@oldcode", SafeGet(oldcodes, 2));
                dtParam.Add("@name", names.ElementAtOrDefault(2) ?? null);
                dtParam.Add("@ofclhrchy", existingId);
                // Check if dt with old code exists
                string checkDt = "SELECT dtcode FROM dtmaster WHERE dtcode = @oldcode limit 1";
                var dtExists = await dataLibrary.ExecuteScalarAsync(checkDt, dtParam, null);
                if (dtExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 2)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 2)) && existingId > 0)
                {
                    string updateDt = "UPDATE dtmaster SET dtcode = @code,dtname = @name WHERE dtcode = @oldcode ";
                    await dataLibrary.SQLExecuteNonQueryAsync(updateDt, dtParam, true);
                    dtUpdated++;
                    try
                    {
                        UpdateNetworkDeviceCodeComponent("dt", newcodes, oldcodes, existingId, dataLibrary);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    // Check if new feeder code already exists
                    string checknewDt = "SELECT dtcode FROM dtmaster WHERE dtcode = @code limit 1";
                    var dtnewExists = await dataLibrary.ExecuteScalarAsync(checknewDt, dtParam, null);
                    if (dtnewExists == null && !string.IsNullOrEmpty(SafeGet(newcodes, 2)) && existingId > 0)
                    {
                        string insertDt = "INSERT INTO dtmaster(dtcode, dtname, ofclhrchy, dtcapacity,typeofdt,installedon) VALUES (@code, @name, @ofclhrchy,0,'Public',now())";
                        await dataLibrary.SQLExecuteNonQueryAsync(insertDt, dtParam, true);
                        dtInserted++;
                    }
                    else if (dtnewExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 2)) && existingId > 0)
                    {
                        string updateDt = "UPDATE dtmaster SET dtname = @name, ofclhrchy = @ofclhrchy WHERE dtcode = @code ";
                        await dataLibrary.SQLExecuteNonQueryAsync(updateDt, dtParam, true);
                        dtUpdated++;
                        try
                        {
                            UpdateNetworkDeviceCodeComponent("dt", newcodes, oldcodes, existingId, dataLibrary);
                        }
                        catch (Exception)
                        {
                        }

                    }
                }
                // Insert or Update feeder-dt mapping if not exists
                if (!string.IsNullOrWhiteSpace(SafeGet(newcodes, 1)) && !string.IsNullOrWhiteSpace(SafeGet(newcodes, 2)))
                {
                    var mappingParam = new ParameterCollection();
                    mappingParam.Add("@feedercode", SafeGet(newcodes, 1));
                    mappingParam.Add("@oldfeedercode", SafeGet(oldcodes, 1));
                    mappingParam.Add("@dtcode", SafeGet(newcodes, 2));
                    mappingParam.Add("@olddtcode", SafeGet(oldcodes, 2));
                    //check for both old feedercode and dtcode
                    string checkMapping = "SELECT COUNT(*) FROM feederdtmapping WHERE feedercode = @oldfeedercode AND dtcode = @olddtcode";
                    var mappingExists = await dataLibrary.ExecuteScalarAsync(checkMapping, mappingParam, null);
                    if (Convert.ToInt16(mappingExists) != 0 && !string.IsNullOrEmpty(SafeGet(oldcodes, 1)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 2)))
                    {
                        string insertMapping = "UPDATE feederdtmapping SET dtcode = @dtcode,feedercode = @feedercode WHERE feedercode = @oldfeedercode AND dtcode = @olddtcode ";
                        await dataLibrary.SQLExecuteNonQueryAsync(insertMapping, mappingParam, true);
                        mappingUpdated++;
                    }
                    else
                    {
                        // check for both new feedercode and dtcode
                        string checkNewMapping = "SELECT COUNT(*) FROM feederdtmapping WHERE feedercode = @feedercode AND dtcode = @dtcode";
                        var mappingNewExists = await dataLibrary.ExecuteScalarAsync(checkNewMapping, mappingParam, null);
                        if (Convert.ToInt16(mappingNewExists) == 0)
                        {
                            string insertMapping = "INSERT INTO feederdtmapping(feedercode, dtcode) VALUES (@feedercode, @dtcode)";
                            await dataLibrary.SQLExecuteNonQueryAsync(insertMapping, mappingParam, true);
                            mappingInserted++;
                        }
                    }
                }
            }
            status = $"Substation: Inserted={substationInserted}, Updated={substationUpdated}; " +
            $"Feeder: Inserted={feederInserted}, Updated={feederUpdated}; " +
            $"DT: Inserted={dtInserted}, Updated={dtUpdated}; " +
            $"Feeder-DT Mapping: Inserted={mappingInserted}, Updated={mappingUpdated}";
            //Determine final status message based on operation type and counters
            bool anyInserted = substationInserted + feederInserted + dtInserted + mappingInserted > 0;
            bool anyUpdated = substationUpdated + feederUpdated + dtUpdated + mappingUpdated > 0;
            string finalStatus;

            if (operation == "New")
            {
                // For New: Nochange if no insertion or updation; Success if any insertion or updation
                if (!anyInserted)
                    finalStatus = "No Change";
                else
                    finalStatus = "Success";
            }
            else if (operation == "Update")
            {
                // For Update: Nochange if no updation; Success if any updation or insertion
                if (!anyUpdated)
                    finalStatus = "No Change";
                else
                    finalStatus = "Success";
            }
            else
            {
                // fallback
                finalStatus = "Unknown operation type";
            }

            // Optionally include detailed counts in final return
            return finalStatus;
        }

        private async Task UpdateChangeLogStatusAsync(
                 DataLibraryHelper dataLibrary,
                 int payloadId,
                 string changeType,
                 string operation,
                 string statusRemarks,
                 Guid payloadNextId)
        {
            // * IsActive = true only for 'Received' or 'Failed to process'
            bool isActive = statusRemarks == "Received" || statusRemarks == "Failed to process";

            const string updateQuery = @"
                         UPDATE ChangeLogs 
                         SET 
                             StatusRemarks = @StatusRemarks,
                             IsActive = @IsActive,
                             UpdatedAt = NOW()
                         WHERE 
                             payloadNextId = @payloadNextId 
                             AND ChangeType = @ChangeType 
                             AND Operation = @Operation ";

            var updateParams = new ParameterCollection();
            updateParams.Add("@StatusRemarks", statusRemarks);
            updateParams.Add("@IsActive", isActive);
            updateParams.Add("@payloadNextId", payloadNextId);
            updateParams.Add("@ChangeType", changeType);
            updateParams.Add("@Operation", operation);

            // * Execute async update safely
            await dataLibrary.SQLExecuteNonQueryAsync(updateQuery, updateParams, true);
        }


        private async Task<HierarchyUpdateResult> PerformInternalHierarchyUpdateAsync(
                GenericHierarchyChange change,
                HierarchyChangeRequest request,
                string newCode,
                string newName,
                string oldCode,
                string oldName,
                DataLibraryHelper dataLibrary,
                int payloadId,
                string newHash,
                string oldHash,
                Guid payloadNextId)
        {
            string finalStatusOfInsertion = string.Empty;

            // Helper: Safe string join for hierarchy hash generation
            string ComposeHashString(string[] parts)
            {
                return (parts == null || parts.Length <= 1)
                    ? null
                    : string.Join("$", parts.Skip(1).Take(5)).ToLowerInvariant();
            }

            string SafeGet(string[] arr, int index) =>
                (arr != null && arr.Length > index) ? arr[index] : string.Empty;

            // Track computed hashes
            string computedNewHash = newHash;
            string computedOldHash = oldHash;
            bool operationSucceeded = false;

            // --------------------------- OFFICE HIERARCHY ----------------------------
            if (change.ChangeType.Equals("OfficeHierarchy", StringComparison.OrdinalIgnoreCase))
            {
                var newParts = newCode?.Split("$$");
                var oldParts = oldCode?.Split("$$");
                var newNames = newName?.Split("$$");

                string hashString = ComposeHashString(newParts);
                computedNewHash = hashString?.ToLowerInvariant();

                if (request.Operation.Equals("New", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrEmpty(hashString))
                        throw new ArgumentException("Invalid newCode format for hierarchy.");

                    var checkParams = new ParameterCollection();
                    checkParams.Add("@hashString", hashString);

                    string checkSql = "SELECT COUNT(*) FROM hierarchy WHERE hash = MD5(@hashString)";
                    int count = Convert.ToInt32(await dataLibrary.ExecuteScalarAsync(checkSql, checkParams, null));

                    if (count == 0)
                    {
                        var levelParts = newParts?.Skip(1).Take(5).ToArray() ?? Array.Empty<string>();
                        var levelNames = newNames?.Skip(1).Take(5).ToArray() ?? Array.Empty<string>();

                        string insertSql = @"
                               INSERT INTO public.hierarchy(
                                   definitionid, l1, l2, l3, l4, l5, l6, hash,
                                   l1_name, l2_name, l3_name, l4_name, l5_name, l6_name)
                               VALUES (
                                   1, @l1, @l2, @l3, @l4, @l5, @l6, MD5(@hashString),
                                   @l1_name, @l2_name, @l3_name, @l4_name, @l5_name, @l6_name)";

                        var insertParams = new ParameterCollection();
                        insertParams.Add("@l1", levelParts.ElementAtOrDefault(0) ?? "");
                        insertParams.Add("@l2", levelParts.ElementAtOrDefault(1) ?? "");
                        insertParams.Add("@l3", levelParts.ElementAtOrDefault(2) ?? "");
                        insertParams.Add("@l4", levelParts.ElementAtOrDefault(3) ?? "");
                        insertParams.Add("@l5", levelParts.ElementAtOrDefault(4) ?? "");
                        insertParams.Add("@l6", levelParts.ElementAtOrDefault(5) ?? "");
                        insertParams.Add("@l1_name", levelNames.ElementAtOrDefault(0) ?? "");
                        insertParams.Add("@l2_name", levelNames.ElementAtOrDefault(1) ?? "");
                        insertParams.Add("@l3_name", levelNames.ElementAtOrDefault(2) ?? "");
                        insertParams.Add("@l4_name", levelNames.ElementAtOrDefault(3) ?? "");
                        insertParams.Add("@l5_name", levelNames.ElementAtOrDefault(4) ?? "");
                        insertParams.Add("@l6_name", levelNames.ElementAtOrDefault(5) ?? "");
                        insertParams.Add("@hashString", hashString);

                        await dataLibrary.SQLExecuteNonQueryAsync(insertSql, insertParams, true);
                        await UpdateChangeLogStatusAsync(dataLibrary, payloadId, change.ChangeType, request.Operation, "Success", payloadNextId);
                        operationSucceeded = true;
                    }
                    else
                    {
                        await UpdateChangeLogStatusAsync(dataLibrary, payloadId, change.ChangeType, request.Operation, "No Change", payloadNextId);
                    }
                }
                else if (request.Operation.Equals("Update", StringComparison.OrdinalIgnoreCase))
                {
                    string newHashStringVal = ComposeHashString(newParts);
                    string oldHashStringVal = ComposeHashString(oldParts);
                    computedNewHash = newHashStringVal;
                    computedOldHash = oldHashStringVal;

                    var checkParams = new ParameterCollection();
                    checkParams.Add("@hashString", newHashStringVal);

                    string checkSql = "SELECT COUNT(*) FROM hierarchy WHERE hash = MD5(@hashString)";
                    int newHashExists = Convert.ToInt32(await dataLibrary.ExecuteScalarAsync(checkSql, checkParams, null));

                    if (newHashExists == 0)
                    {
                        var newLevelParts = newParts?.Skip(1).Take(5).ToArray() ?? Array.Empty<string>();
                        var levelNames = newNames?.Skip(1).Take(5).ToArray() ?? Array.Empty<string>();

                        string insertSqlNew = @"
                               INSERT INTO public.hierarchy(
                                   definitionid, l1, l2, l3, l4, l5, l6, hash,
                                   l1_name, l2_name, l3_name, l4_name, l5_name, l6_name)
                               VALUES (
                                   1, @l1, @l2, @l3, @l4, @l5, @l6, MD5(@hashString),
                                   @l1_name, @l2_name, @l3_name, @l4_name, @l5_name, @l6_name)";

                        var insertParams = new ParameterCollection();
                        insertParams.Add("@l1", newLevelParts.ElementAtOrDefault(0) ?? "");
                        insertParams.Add("@l2", newLevelParts.ElementAtOrDefault(1) ?? "");
                        insertParams.Add("@l3", newLevelParts.ElementAtOrDefault(2) ?? "");
                        insertParams.Add("@l4", newLevelParts.ElementAtOrDefault(3) ?? "");
                        insertParams.Add("@l5", newLevelParts.ElementAtOrDefault(4) ?? "");
                        insertParams.Add("@l6", newLevelParts.ElementAtOrDefault(5) ?? "");
                        insertParams.Add("@l1_name", levelNames.ElementAtOrDefault(0) ?? "");
                        insertParams.Add("@l2_name", levelNames.ElementAtOrDefault(1) ?? "");
                        insertParams.Add("@l3_name", levelNames.ElementAtOrDefault(2) ?? "");
                        insertParams.Add("@l4_name", levelNames.ElementAtOrDefault(3) ?? "");
                        insertParams.Add("@l5_name", levelNames.ElementAtOrDefault(4) ?? "");
                        insertParams.Add("@l6_name", levelNames.ElementAtOrDefault(5) ?? "");
                        insertParams.Add("@hashString", newHashStringVal);

                        await dataLibrary.SQLExecuteNonQueryAsync(insertSqlNew, insertParams, true);
                        await UpdateChangeLogStatusAsync(dataLibrary, payloadId, change.ChangeType, request.Operation, "Success", payloadNextId);
                        operationSucceeded = true;
                    }
                    else
                    {
                        await UpdateChangeLogStatusAsync(dataLibrary, payloadId, change.ChangeType, request.Operation, "No Change", payloadNextId);
                    }
                }
            }

            // --------------------------- NETWORK HIERARCHY ----------------------------
            if (change.ChangeType.Equals("NetworkHierarchy", StringComparison.OrdinalIgnoreCase))
            {
                string[] newParts = newCode?.Split("$$");
                string[] oldParts = oldCode?.Split("$$");
                string[] newNames = newName?.Split("$$");

                if (newParts == null || newParts.Length < 2)
                    return new HierarchyUpdateResult(operationSucceeded, computedNewHash, computedOldHash);

                if (request.Operation.Equals("New", StringComparison.OrdinalIgnoreCase))
                {
                    var param = new ParameterCollection();
                    param.Add("@hash", computedNewHash);
                    string checkHashSql = "SELECT id FROM hierarchy WHERE hash = MD5(@hash)";
                    var existingId = await dataLibrary.ExecuteScalarAsync(checkHashSql, param, null);

                    if (existingId != DBNull.Value && int.TryParse(existingId.ToString(), out int existingIntId))
                    {
                        finalStatusOfInsertion = await InsertNetworkHierarchyAsync(
                            dataLibrary, newParts, oldParts, newNames, computedNewHash, existingIntId, request.Operation);

                        operationSucceeded = !string.IsNullOrWhiteSpace(finalStatusOfInsertion);
                    }

                    await UpdateChangeLogStatusAsync(dataLibrary, payloadId, change.ChangeType, request.Operation, finalStatusOfInsertion, payloadNextId);
                }
                else if (request.Operation.Equals("Update", StringComparison.OrdinalIgnoreCase))
                {
                    var param = new ParameterCollection();
                    param.Add("@hash", !string.IsNullOrWhiteSpace(computedOldHash) ? computedOldHash : computedNewHash);
                    string checkHashSql = "SELECT id FROM hierarchy WHERE hash = MD5(@hash)";
                    var existingId = await dataLibrary.ExecuteScalarAsync(checkHashSql, param, null);

                    if (existingId != null && int.TryParse(existingId.ToString(), out int existingIntId))
                    {
                        finalStatusOfInsertion = await InsertNetworkHierarchyAsync(
                            dataLibrary, newParts, oldParts, newNames, computedOldHash, existingIntId, request.Operation);
                        operationSucceeded = !string.IsNullOrWhiteSpace(finalStatusOfInsertion);
                    }

                    await UpdateChangeLogStatusAsync(dataLibrary, payloadId, change.ChangeType, request.Operation, finalStatusOfInsertion, payloadNextId);
                }
            }

            // --------------------------- METER INSTALLATION ----------------------------
            if (change.ChangeType.Equals("MeterInstallation", StringComparison.OrdinalIgnoreCase))
            {
                // Future logic can go here
            }

            //Return final result correctly using your record constructor
            return new HierarchyUpdateResult(operationSucceeded, computedNewHash, computedOldHash);
        }

        #endregion Async


        #region RJFeeder
        public List<ChangeLogResponse> HierarchyChangesSync(HierarchyChangeRequestSync request)
        {
            var fullPayload = JsonSerializer.Serialize(request);

            int rowsInserted = 0;
            bool Hashash = false;

            int payloadId = GetNextPayloadId();
            Guid payloadNextId = GetNextPayloadNextId();
            string newHash = null;
            string oldHash = null;
            var sqlQuery = @"INSERT INTO ChangeLogs (
                                      PayloadId, EntityID, ChangeType, Operation,
                                      StatusRemarks, IsActive, FullPayload, UpdatedAt,payloadNextId
                                  ) VALUES (
                                      @PayloadId, @EntityID, @ChangeType, @Operation,
                                      'Received', TRUE, @FullPayload, NOW(),payloadNextId
                                  )";
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                var parameters = new ParameterCollection();
                parameters.Add("@PayloadId", payloadId);
                parameters.Add("@EntityID", payloadId);
                parameters.Add("@ChangeType", request.Dtcfdr);
                parameters.Add("@Operation", request.RequestType);
                parameters.Add("@FullPayload", fullPayload);
                parameters.Add("@payloadNextId", payloadNextId);
                rowsInserted += Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                if (rowsInserted != 0)
                    Hashash = PerformInternalHierarchyUpdateSync(request, dataLibrary, payloadId, ref newHash, ref oldHash, payloadNextId);

            }
            string selectQuery = @"SELECT ChangeType, Operation, IsActive, StatusRemarks, UpdatedAt
                                   FROM ChangeLogs
                                   WHERE payloadNextId = @payloadNextId";

            var selectParams = new ParameterCollection();
            selectParams.Add("@payloadNextId", payloadNextId);
            DataLibraryHelper dataLibrary1 = base.GetDataLibraryInstance();
            var dt1 = dataLibrary1.SQLGetDataTable(selectQuery, selectParams);
            List<ChangeLogResponse> response = new List<ChangeLogResponse>();
            if (Hashash)
            {
                foreach (DataRow row in dt1.Rows)
                {
                    response.Add(new ChangeLogResponse
                    {
                        ChangeType = row["ChangeType"]?.ToString(),
                        Operation = row["Operation"]?.ToString(),
                        IsActive = Convert.ToBoolean(row["IsActive"]),
                        StatusRemarks = row["StatusRemarks"]?.ToString(),
                        Timestamp = row["UpdatedAt"] != DBNull.Value ? Convert.ToDateTime(row["UpdatedAt"]) : DateTime.UtcNow
                    });
                }

                return response;
            }
            else
            {
                foreach (DataRow row in dt1.Rows)
                {
                    response.Add(new ChangeLogResponse
                    {
                        ChangeType = row["ChangeType"]?.ToString(),
                        Operation = row["Operation"]?.ToString(),
                        IsActive = Convert.ToBoolean(row["IsActive"]),
                        StatusRemarks = "Office Hierarchy not found"?.ToString(),
                        Timestamp = row["UpdatedAt"] != DBNull.Value ? Convert.ToDateTime(row["UpdatedAt"]) : DateTime.UtcNow
                    });
                }

                return response;
            }
        }
        public bool PerformInternalHierarchyUpdateSync(HierarchyChangeRequestSync request, DataLibraryHelper dataLibrary, int payloadId, ref string newhash, ref string oldhash, Guid payloadNextId)
        {
            string finalstatusofInsertion = string.Empty;
            string ComposeHashString(string[] parts)
            {
                return (parts == null || parts.Length <= 1)
                    ? null
                    : string.Join("$", parts).ToLowerInvariant();
            }
            string newhashstring = string.Empty;

            string substationCode = request.SubstationCode;
            string feederCode = request.FeederCode;
            string dtCode = request.DtcCode;

            string substationName = request.SubstationName ?? "";
            string feederName = request.FeederName ?? "";
            string dtName = request.DtcName ?? "";

            var newParts = request.OfficeHierarchy?.Split("/");
            newhash = ComposeHashString(newParts);

            var param = new ParameterCollection();
            param.Add("@hash", newhash);
            string checkHashSql = "SELECT id FROM hierarchy WHERE hash = MD5(@hash)";
            var existingId = dataLibrary.ExecuteScalar(checkHashSql, param, null);
            bool hashExists = existingId != null && existingId != DBNull.Value;
            if (hashExists)
            {

                finalstatusofInsertion = SyncNetworkHierarchy(dataLibrary, request, newhash, Convert.ToInt32(existingId));
            }
            else
            { return false; }
            UpdateChangeLogStatus(dataLibrary, payloadId, request.Dtcfdr, Convert.ToString(request.RequestType), finalstatusofInsertion, payloadNextId);


            return true;
        }

        #region v2
        public int UpdateNetworkDeviceCodeComponentV2(
                           string componentToUpdate,
                           string[] newParts,      // Complete new hierarchy [substation, feeder] or [substation, feeder, dt]
                           string[] codeParts,     // Existing hierarchy [substation, feeder] or [substation, feeder, dt]
                           int officeHierarchyId,
                           int newofficeHierarchyId,
                           DataLibraryHelper dataLibrary)
        {
            if (codeParts == null || codeParts.Length < 2 || newParts == null || newParts.Length < 2)
                throw new ArgumentException("Both old and new network hierarchy must have at least [substation, feeder] parts.");

            string oldNwdvccode = string.Join("/", codeParts);
            string newNwdvccode = string.Join("/", newParts);

            // Step 1: Check for full existing nwdvccode
            string fetchFullQuery = @"SELECT nwdvccode FROM meterinstallation 
                       WHERE nwdvccode = @nwdvccode AND ofclhrchy = @ofclhrchy";

            ParameterCollection fullParams = new ParameterCollection();
            fullParams.Add("@nwdvccode", oldNwdvccode);
            fullParams.Add("@ofclhrchy", officeHierarchyId);

            string existingFullCode = Convert.ToString(dataLibrary.ExecuteScalar(fetchFullQuery, fullParams, null));

            if (!string.IsNullOrWhiteSpace(existingFullCode))
            {
                //Full nwdvccode found, perform direct update
                string updateQuery = @"UPDATE meterinstallation 
                        SET nwdvccode = @updatednwdvc ,ofclhrchy=@newofclhrchy
                        WHERE nwdvccode = @nwdvccode AND ofclhrchy = @ofclhrchy";

                ParameterCollection updateParams = new ParameterCollection();
                updateParams.Add("@updatednwdvc", newNwdvccode);
                updateParams.Add("@nwdvccode", oldNwdvccode);
                updateParams.Add("@ofclhrchy", officeHierarchyId);
                updateParams.Add("@newofclhrchy", newofficeHierarchyId);
                return Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(updateQuery, updateParams, true));
            }
            else
            {
                // Full code not found, perform component-wise search
                if (string.IsNullOrWhiteSpace(componentToUpdate))
                    throw new Exception($"Full nwdvccode '{oldNwdvccode}' not found. Component name required for partial update.");

                componentToUpdate = componentToUpdate.ToLower();
                string condition = "";
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@ofclhrchy", officeHierarchyId);
                parameters.Add("@newofclhrchy", newofficeHierarchyId);

                switch (componentToUpdate)
                {
                    case "substation":
                        condition = "split_part(nwdvccode, '/', 1) = @oldValue";
                        parameters.Add("@oldValue", codeParts[0]);
                        // Search
                        string querySubstation = $@"SELECT nwdvccode FROM meterinstallation 
                                     WHERE {condition} AND ofclhrchy = @ofclhrchy";

                        string existsSubstation = Convert.ToString(dataLibrary.ExecuteScalar(querySubstation, parameters, null));
                        if (string.IsNullOrWhiteSpace(existsSubstation))
                            throw new Exception($"Substation code '{codeParts[0]}' not found.");

                        // Update
                        string updateSubstation = @"
                        UPDATE meterinstallation 
                        SET nwdvccode = concat(@newValue, '/', split_part(nwdvccode, '/', 2), 
                            CASE WHEN array_length(string_to_array(nwdvccode, '/'), 1) = 3 THEN concat('/', split_part(nwdvccode, '/', 3)) ELSE '' END), ofclhrchy = @newofclhrchy
                        WHERE split_part(nwdvccode, '/', 1) = @oldValue AND ofclhrchy = @ofclhrchy";

                        parameters.Add("@newValue", newParts[0]);
                        return Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(updateSubstation, parameters, true));

                    case "feeder":
                        if (codeParts.Length < 2 || newParts.Length < 2)
                            throw new Exception("Feeder code missing.");

                        condition = "split_part(nwdvccode, '/', 2) = @oldValue";
                        parameters.Add("@oldValue", codeParts[1]);

                        string queryFeeder = $@"SELECT nwdvccode FROM meterinstallation 
                                 WHERE {condition} AND ofclhrchy = @ofclhrchy";

                        string existsFeeder = Convert.ToString(dataLibrary.ExecuteScalar(queryFeeder, parameters, null));
                        if (string.IsNullOrWhiteSpace(existsFeeder))
                            throw new Exception($"Feeder code '{codeParts[1]}' not found.");

                        string updateFeeder = @"
             UPDATE meterinstallation 
             SET nwdvccode = concat(split_part(nwdvccode, '/', 1), '/', @newValue, 
                 CASE WHEN array_length(string_to_array(nwdvccode, '/'), 1) = 3 THEN concat('/', split_part(nwdvccode, '/', 3)) ELSE '' END), ofclhrchy = @newofclhrchy
             WHERE split_part(nwdvccode, '/', 2) = @oldValue AND ofclhrchy = @ofclhrchy";

                        parameters.Add("@newValue", newParts[1]);
                        return Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(updateFeeder, parameters, true));

                    case "dt":
                        if (codeParts.Length != 3 || newParts.Length != 3)
                            throw new Exception("DT code missing.");

                        condition = "split_part(nwdvccode, '/', 3) = @oldValue";
                        parameters.Add("@oldValue", codeParts[2]);

                        string queryDt = $@"SELECT nwdvccode FROM meterinstallation 
                             WHERE {condition} AND ofclhrchy = @ofclhrchy";

                        string existsDt = Convert.ToString(dataLibrary.ExecuteScalar(queryDt, parameters, null));
                        if (string.IsNullOrWhiteSpace(existsDt))
                            throw new Exception($"DT code '{codeParts[2]}' not found.");

                        string updateDt = @"
             UPDATE meterinstallation 
             SET nwdvccode = concat(split_part(nwdvccode, '/', 1), '/', split_part(nwdvccode, '/', 2), '/', @newValue),ofclhrchy = @newofclhrchy
             WHERE split_part(nwdvccode, '/', 3) = @oldValue AND ofclhrchy = @ofclhrchy";

                        parameters.Add("@newValue", newParts[2]);
                        return Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(updateDt, parameters, true));

                    default:
                        throw new ArgumentException($"Unknown component '{componentToUpdate}'. Allowed: substation, feeder, dt.");
                }
            }
        }

        #region hierarchyv3
        /// <summary>
        /// NetworkHierarchy as well as OfficeHierarchy
        /// </summary>
        /// <param name="request"></param>
        /// <param name="hasNetAndOffcHierarchy"></param>
        /// <returns></returns>
        public async Task<IEnumerable<ChangeLogResponseModel>> SaveHierarchyChangesAsyncV3(HierarchyChangeRequestModel request, bool hasNetAndOffcHierarchy)
        {
            // using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            //{ // Serialize request payload
            var fullPayload = JsonSerializer.Serialize(request);
            var parameters = new DynamicParameters();
            int index = 0;
            int levelCount = 0;
            foreach (var change in request.Changes)
            {
                if (hasNetAndOffcHierarchy)//newtwork office hierarchy
                {
                    if (change.ChangeType == ChangeTypeConstants.OfficeHierarchy)
                    {
                        levelCount = change.ChangeTypeValue.New_Code.Split("$$").Length;
                        if (levelCount > 4 && levelCount < 7)//| GAA -  5 for rajasthan| 6 for msedcl and upcl |
                        {
                            parameters.Add("@p_entityid", request.Id);
                            parameters.Add("@p_changetype", ChangeTypeConstants.NetworkHierarchy);
                            parameters.Add("@p_operation", request.Operation);

                            parameters.Add("@p_new_officehierarchy_levels", change.ChangeTypeValue.New_Code);
                            parameters.Add("@p_new_officehierarchy_level_names", change.ChangeTypeValue.New_Name);
                            parameters.Add("@p_old_officehierarchy_levels", change.ChangeTypeValue.Old_Code);
                        }
                        else
                        {
                            return new List<ChangeLogResponseModel> { new ChangeLogResponseModel { StatusRemarks = HierarchyMessageConstants.InvalidOfficeHierarchyLength, Id = request.Id, Payload = JsonSerializer.Serialize(change) } };
                        }

                    }
                    else if (change.ChangeType == ChangeTypeConstants.NetworkHierarchy)
                    {
                        parameters.Add("@p_new_networkhierarchy_levels", change.ChangeTypeValue.New_Code);
                        parameters.Add("@p_new_networkhierarchy_levels_names", change.ChangeTypeValue.New_Name);
                        parameters.Add("@p_old_networkhierarchy_levels", change.ChangeTypeValue.Old_Code);
                        parameters.Add("@p_fullpayload", fullPayload);

                    }
                    index++;
                    if (index == 2)
                    {
                        return await _assetDataStoreContext.CallFunctionForListAsync<ChangeLogResponseModel>("public.process_network_hierarchy", parameters);
                    }
                }
                else //only office hierarchy
                {
                    if (change.ChangeType == ChangeTypeConstants.OfficeHierarchy)
                    {
                        parameters.Add("@p_new_officehierarchy_levels", change.ChangeTypeValue.New_Code);
                        parameters.Add("@p_new_officehierarchy_level_names", change.ChangeTypeValue.New_Name);
                        parameters.Add("@p_old_officehierarchy_levels", change.ChangeTypeValue.Old_Code);
                        parameters.Add("@p_fullpayload", fullPayload);
                        parameters.Add("@p_entityid", request.Id);
                        parameters.Add("@p_changetype", change.ChangeType);
                        parameters.Add("@p_operation", request.Operation);
                    }
                    return await _assetDataStoreContext.CallFunctionForListAsync<ChangeLogResponseModel>("public.process_office_hierarchy", parameters);
                }
            }
            //}
            return null;
        }

        /// <summary>
        /// save newtwork and office hierarchy Against metrer : here I need to add discome name and code as well 
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<IEnumerable<ChangeLogResponseModel>> SaveHierarchyAssociateMeterChangesAsyncV3(HierarchyChangeRequestModel request)
        {
            var responses = new List<ChangeLogResponseModel>();

            foreach (var change in request.Changes)
            {
                int levelCount = change.ChangeTypeValue.New_Code.Split("$$").Length;

                if (levelCount <= 6 || levelCount >= 10)
                {
                    responses.Add(new ChangeLogResponseModel
                    {
                        StatusRemarks = HierarchyMessageConstants.InvalidHierarchyLength,
                        Id = request.Id,
                        Payload = JsonSerializer.Serialize(change)
                    });
                    continue;
                }

                var parameters = new DynamicParameters();
                parameters.Add("@p_new_meternumber", change.ChangeTypeValue.Meter_Number);
                parameters.Add("@p_new_office_network_hierarchy_levels",
                               change.ChangeTypeValue.New_Code);
                parameters.Add("@p_entityid", request.Id);
                parameters.Add("@p_new_office_network_hierarchy_level_names",
                               change.ChangeTypeValue.New_Name);
                parameters.Add("@p_fullpayload", null);
                parameters.Add("@p_changetype", change.ChangeType);
                parameters.Add("@p_operation", request.Operation);

                var result = await _assetDataStoreContext
                        .CallFunctionForListAsync<ChangeLogResponseModel>("public.process_meter_installation", parameters);

                responses.Add(result.FirstOrDefault());
            }
            return responses;
        }
        #endregion hierarchyv3

        public async Task<List<ChangeLogResponse>> SaveHierarchyChangesAsyncV2(HierarchyChangeRequest request, bool hasNetAndOffcHierarchy)
        {
            // Serialize request payload
            var fullPayload = JsonSerializer.Serialize(request);

            int rowsInserted = 0;
            int payloadId = await GetNextPayloadIdAsync();
            Guid payloadNextId = await GetNextPayloadNextIdAsync();

            string newHash = null;
            string oldHash = null;

            var responses = new List<ChangeLogResponse>();

            // ** Open DB connection once outside loop for performance **
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                foreach (var change in request.Changes)
                {
                    var values = change.ChangeTypeValue;

                    string oldCode = values.ContainsKey("old_code") ? values["old_code"] : null;
                    string oldName = values.ContainsKey("old_name") ? values["old_name"] : null;
                    string newCode = values.GetValueOrDefault("new_code");
                    string newName = values.GetValueOrDefault("new_name");

                    const string sqlQuery = @"
                    INSERT INTO ChangeLogs (
                        PayloadId, EntityID, ChangeType, Operation,
                        OldCode, OldName, NewCode, NewName,
                        StatusRemarks, IsActive, FullPayload, UpdatedAt, payloadNextId
                    ) VALUES (
                        @PayloadId, @EntityID, @ChangeType, @Operation,
                        @OldCode, @OldName, @NewCode, @NewName,
                        'Received', TRUE, @FullPayload, NOW(), @payloadNextId
                    ) ";

                    var parameters = new ParameterCollection();
                    parameters.Add("@PayloadId", payloadId);
                    parameters.Add("@EntityID", request.Id);
                    parameters.Add("@ChangeType", change.ChangeType);
                    parameters.Add("@Operation", request.Operation);
                    parameters.Add("@OldCode", oldCode);
                    parameters.Add("@OldName", oldName);
                    parameters.Add("@NewCode", newCode);
                    parameters.Add("@NewName", newName);
                    parameters.Add("@FullPayload", fullPayload);
                    parameters.Add("@payloadNextId", payloadNextId);

                    // Execute insert and check affected rows
                    int affected = Convert.ToInt32(await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true));
                    rowsInserted += affected;

                    if (affected > 0)
                    {
                        // Perform hierarchy update after successful insert
                        var updateResult = await PerformInternalHierarchyUpdateAsyncV2(
                            change, request, newCode, newName, oldCode, oldName,
                            dataLibrary, payloadId, newHash, oldHash, payloadNextId, hasNetAndOffcHierarchy);

                        newHash = updateResult.NewHash;
                        oldHash = updateResult.OldHash;

                        // ** Updated ChangeLogResponse (removed Payload/Entity fields) **
                        responses.Add(new ChangeLogResponse
                        {
                            ChangeType = change.ChangeType,
                            Operation = request.Operation,
                            StatusRemarks = "Success",  // ** changed from "Received" to "Success" for clarity **
                            IsActive = true,
                            Timestamp = DateTime.UtcNow  // ** uses UTC timestamp as per class definition **
                        });
                    }
                    else
                    {
                        // Add response for failed insert
                        responses.Add(new ChangeLogResponse
                        {
                            ChangeType = change.ChangeType,
                            Operation = request.Operation,
                            StatusRemarks = "Failed",   // ** changed from "Failed to insert" to "Failed" to align enum style **
                            IsActive = false,
                            Timestamp = DateTime.UtcNow
                        });
                    }
                }
            }

            return responses;
        }

        public async Task<string> InsertNetworkHierarchyAsyncV2(DataLibraryHelper dataLibrary, string[] newcodes, string[] oldcodes, string[] names, string hash, int existingId, int newexistingId, string operation)
        {
            string status = string.Empty;
            int substationInserted = 0, substationUpdated = 0;
            int feederInserted = 0, feederUpdated = 0;
            int dtInserted = 0, dtUpdated = 0;
            int mappingInserted = 0, mappingUpdated = 0;


            int substationId;
            // Insert or update substation
            var substationParam = new ParameterCollection();

            substationParam.Add("@code", SafeGet(newcodes, 0));
            substationParam.Add("@oldcode", SafeGet(oldcodes, 0));
            substationParam.Add("@name", names.ElementAtOrDefault(0) ?? null);
            substationParam.Add("@ofclhrchy", existingId);
            substationParam.Add("@newofclhrchy", newexistingId);
            if (operation == "New")
            {
                // --- Substation ---
                string checkSubstation = "SELECT id FROM substation WHERE substationcode = @code AND ofclhrchy = @ofclhrchy";
                var substationExists = await dataLibrary.ExecuteScalarAsync(checkSubstation, substationParam, null);
                if (substationExists != null)
                {
                    string updateSubstation = "UPDATE substation SET substationname = @name WHERE substationcode = @code AND ofclhrchy = @ofclhrchy";
                    await dataLibrary.SQLExecuteNonQueryAsync(updateSubstation, substationParam, true);
                    substationUpdated++;
                    substationId = Convert.ToInt32(substationExists);
                }
                else
                {
                    string insertSubstation = "INSERT INTO substation(substationcode, substationname, ofclhrchy) VALUES (@code, @name, @ofclhrchy)";
                    await dataLibrary.SQLExecuteNonQueryAsync(insertSubstation, substationParam, true);
                    substationInserted++;
                    var getInsertedId = "SELECT id FROM substation WHERE substationcode = @code AND ofclhrchy = @ofclhrchy";
                    substationId = Convert.ToInt32(await dataLibrary.ExecuteScalarAsync(getInsertedId, substationParam, null));
                }

                // --- Feeder ---
                var feederParam = new ParameterCollection();
                feederParam.Add("@code", SafeGet(newcodes, 1));
                feederParam.Add("@oldcode", SafeGet(oldcodes, 1));
                feederParam.Add("@name", names.ElementAtOrDefault(1) ?? "");
                feederParam.Add("@ofclhrchy", existingId);
                feederParam.Add("@pss", substationId);

                string checkFeeder = "SELECT feedercode FROM feedermaster WHERE feedercode = @code AND pss = @pss AND ofclhrchy = @ofclhrchy";
                var feederExists = await dataLibrary.ExecuteScalarAsync(checkFeeder, feederParam, null);

                if (feederExists != null)
                {
                    string updateFeeder = "UPDATE feedermaster SET feedername = @name WHERE feedercode = @code AND pss = @pss AND ofclhrchy = @ofclhrchy";
                    await dataLibrary.SQLExecuteNonQueryAsync(updateFeeder, feederParam, true);
                    feederUpdated++;
                }
                else if (!string.IsNullOrEmpty(SafeGet(newcodes, 1)))
                {
                    string insertFeeder = "INSERT INTO feedermaster(feedercode, feedername, ofclhrchy, pss, feedercapacity) VALUES (@code, @name, @ofclhrchy, @pss, 0)";
                    await dataLibrary.SQLExecuteNonQueryAsync(insertFeeder, feederParam, true);
                    feederInserted++;
                }

                // --- DT ---
                var dtParam = new ParameterCollection();
                dtParam.Add("@code", SafeGet(newcodes, 2));
                dtParam.Add("@oldcode", SafeGet(oldcodes, 2));
                dtParam.Add("@name", names.ElementAtOrDefault(2) ?? null);
                dtParam.Add("@ofclhrchy", existingId);

                string checkDt = "SELECT dtcode FROM dtmaster WHERE dtcode = @code AND ofclhrchy = @ofclhrchy";
                var dtExists = await dataLibrary.ExecuteScalarAsync(checkDt, dtParam, null);

                if (dtExists != null)
                {
                    string updateDt = "UPDATE dtmaster SET dtname = @name WHERE dtcode = @code AND ofclhrchy = @ofclhrchy";
                    await dataLibrary.SQLExecuteNonQueryAsync(updateDt, dtParam, true);
                    dtUpdated++;
                }
                else if (!string.IsNullOrEmpty(SafeGet(newcodes, 2)))
                {
                    string insertDt = "INSERT INTO dtmaster(dtcode, dtname, ofclhrchy, dtcapacity, typeofdt) VALUES (@code, @name, @ofclhrchy, 0, 'Public')";
                    await dataLibrary.SQLExecuteNonQueryAsync(insertDt, dtParam, true);
                    dtInserted++;
                }

                // --- Feeder-DT Mapping ---
                if (!string.IsNullOrWhiteSpace(SafeGet(newcodes, 1)) && !string.IsNullOrWhiteSpace(SafeGet(newcodes, 2)))
                {
                    var mappingParam = new ParameterCollection();
                    mappingParam.Add("@feedercode", SafeGet(newcodes, 1));
                    mappingParam.Add("@dtcode", SafeGet(newcodes, 2));

                    string checkMapping = "SELECT COUNT(*) FROM feederdtmapping WHERE feedercode = @feedercode AND dtcode = @dtcode";
                    var mappingExists = Convert.ToInt32(await dataLibrary.ExecuteScalarAsync(checkMapping, mappingParam, null));
                    if (mappingExists == 0)
                    {
                        string insertMapping = "INSERT INTO feederdtmapping(feedercode, dtcode) VALUES (@feedercode, @dtcode)";
                        await dataLibrary.SQLExecuteNonQueryAsync(insertMapping, mappingParam, true);
                        mappingInserted++;
                    }
                }
            }
            else if (operation == "Update")
            {
                // Check if substation with old code exists
                string checkSubstation = "SELECT id FROM substation WHERE substationcode = @oldcode AND ofclhrchy = @ofclhrchy";
                var substationExists = dataLibrary.ExecuteScalar(checkSubstation, substationParam, null);
                substationId = Convert.ToInt32(substationExists);
                if (substationExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 0)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 0)) && existingId > 0)
                {
                    string updateSubstation = @" 
                           UPDATE substation 
                           SET substationcode = @code, substationname = @name,ofclhrchy=@newofclhrchy 
                           WHERE substationcode = @oldcode AND ofclhrchy = @ofclhrchy";

                    await dataLibrary.SQLExecuteNonQueryAsync(updateSubstation, substationParam, true);
                    substationUpdated++;
                    try
                    {
                        UpdateNetworkDeviceCodeComponentV2("substation", newcodes, oldcodes, existingId, newexistingId, dataLibrary);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    //Check if new substation code already exists
                    string checkNewSubstation = "SELECT id FROM substation WHERE substationcode = @code AND ofclhrchy = @ofclhrchy";
                    var newSubstationExists = await dataLibrary.ExecuteScalarAsync(checkNewSubstation, substationParam, null);
                    substationId = Convert.ToInt32(newSubstationExists);
                    if (newSubstationExists == null && !string.IsNullOrEmpty(SafeGet(newcodes, 0)) && existingId > 0)
                    {
                        string insertSubstation = @"
                          INSERT INTO substation(substationcode, substationname, ofclhrchy) 
                          VALUES (@code, @name, @ofclhrchy)";

                        substationId = Convert.ToInt32(await dataLibrary.SQLExecuteNonQueryAsync(insertSubstation, substationParam, true));
                        substationInserted++;
                        try
                        {
                            UpdateNetworkDeviceCodeComponentV2("substation", newcodes, oldcodes, existingId, newexistingId, dataLibrary);
                        }
                        catch (Exception)
                        {
                        }
                    }

                }
                // Update feeder
                var feederParam = new ParameterCollection();
                feederParam.Add("@code", SafeGet(newcodes, 1));
                feederParam.Add("@oldcode", SafeGet(oldcodes, 1));
                feederParam.Add("@name", names.ElementAtOrDefault(1) ?? null);
                feederParam.Add("@ofclhrchy", existingId);
                feederParam.Add("@newofclhrchy", newexistingId);
                feederParam.Add("@pss", substationId);
                // Check if feeder with old code exists

                string checkFeeder = "SELECT feedercode FROM feedermaster WHERE feedercode = @oldcode AND pss = @pss limit 1";
                var feederExists = await dataLibrary.ExecuteScalarAsync(checkFeeder, feederParam, null);
                if (feederExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 1)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 1)) && existingId > 0)
                {
                    string updateFeeder = "UPDATE feedermaster SET feedercode = @code,feedername = @name,ofclhrchy=@newofclhrchy WHERE feedercode = @oldcode AND pss = @pss";
                    await dataLibrary.SQLExecuteNonQueryAsync(updateFeeder, feederParam, true);
                    feederUpdated++;
                    try
                    {
                        UpdateNetworkDeviceCodeComponentV2("feeder", newcodes, oldcodes, existingId, newexistingId, dataLibrary);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    // Check if new feeder code already exists
                    string checkNewFeeder = "SELECT feedercode FROM feedermaster WHERE feedercode = @code AND pss = @pss limit 1";
                    var newFeederExists = await dataLibrary.ExecuteScalarAsync(checkNewFeeder, feederParam, null);
                    if (newFeederExists == null && !string.IsNullOrEmpty(SafeGet(newcodes, 1)) && existingId > 0 && substationId > 0)
                    {
                        string insertFeeder = "INSERT INTO feedermaster(feedercode, feedername, ofclhrchy, pss,feedercapacity,installedon) VALUES (@code, @name, @newofclhrchy, @pss,0,now())";
                        await dataLibrary.SQLExecuteNonQueryAsync(insertFeeder, feederParam, true);
                        feederInserted++;
                    }
                    else if (newFeederExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 1)) && existingId > 0)
                    {
                        string updateFeeder = "UPDATE feedermaster SET feedername = @name, ofclhrchy = @newofclhrchy WHERE feedercode = @code AND pss = @pss";
                        await dataLibrary.SQLExecuteNonQueryAsync(updateFeeder, feederParam, true);
                        feederUpdated++;
                        try
                        {
                            UpdateNetworkDeviceCodeComponentV2("feeder", newcodes, oldcodes, existingId, newexistingId, dataLibrary);
                        }
                        catch (Exception)
                        {
                        }
                    }
                }
                //Update DT
                var dtParam = new ParameterCollection();
                dtParam.Add("@code", SafeGet(newcodes, 2));
                dtParam.Add("@oldcode", SafeGet(oldcodes, 2));
                dtParam.Add("@name", names.ElementAtOrDefault(2) ?? null);
                dtParam.Add("@ofclhrchy", existingId);
                dtParam.Add("@newofclhrchy", newexistingId);
                // Check if dt with old code exists
                string checkDt = "SELECT dtcode FROM dtmaster WHERE dtcode = @oldcode limit 1";
                var dtExists = await dataLibrary.ExecuteScalarAsync(checkDt, dtParam, null);
                if (dtExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 2)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 2)) && existingId > 0)
                {
                    string updateDt = "UPDATE dtmaster SET dtcode = @code,dtname = @name,ofclhrchy=@newofclhrchy WHERE dtcode = @oldcode and ofclhrchy= @ofclhrchy";
                    await dataLibrary.SQLExecuteNonQueryAsync(updateDt, dtParam, true);
                    dtUpdated++;
                    try
                    {
                        UpdateNetworkDeviceCodeComponentV2("dt", newcodes, oldcodes, existingId, newexistingId, dataLibrary);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    // Check if new feeder code already exists
                    string checknewDt = "SELECT dtcode FROM dtmaster WHERE dtcode = @code limit 1";
                    var dtnewExists = await dataLibrary.ExecuteScalarAsync(checknewDt, dtParam, null);
                    if (dtnewExists == null && !string.IsNullOrEmpty(SafeGet(newcodes, 2)) && existingId > 0)
                    {
                        string insertDt = "INSERT INTO dtmaster(dtcode, dtname, ofclhrchy, dtcapacity,typeofdt,installedon) VALUES (@code, @name, @newofclhrchy,0,'Public',now())";
                        await dataLibrary.SQLExecuteNonQueryAsync(insertDt, dtParam, true);
                        dtInserted++;
                    }
                    else if (dtnewExists != null && !string.IsNullOrEmpty(SafeGet(newcodes, 2)) && existingId > 0)
                    {
                        string updateDt = "UPDATE dtmaster SET dtname = @name, ofclhrchy = @newofclhrchy WHERE dtcode = @code  and ofclhrchy= @ofclhrchy";
                        await dataLibrary.SQLExecuteNonQueryAsync(updateDt, dtParam, true);
                        dtUpdated++;
                        try
                        {
                            UpdateNetworkDeviceCodeComponentV2("dt", newcodes, oldcodes, existingId, newexistingId, dataLibrary);
                        }
                        catch (Exception)
                        {
                        }

                    }
                }
                // Insert or Update feeder-dt mapping if not exists
                if (!string.IsNullOrWhiteSpace(SafeGet(newcodes, 1)) && !string.IsNullOrWhiteSpace(SafeGet(newcodes, 2)))
                {
                    var mappingParam = new ParameterCollection();
                    mappingParam.Add("@feedercode", SafeGet(newcodes, 1));
                    mappingParam.Add("@oldfeedercode", SafeGet(oldcodes, 1));
                    mappingParam.Add("@dtcode", SafeGet(newcodes, 2));
                    mappingParam.Add("@olddtcode", SafeGet(oldcodes, 2));
                    //check for both old feedercode and dtcode
                    string checkMapping = "SELECT COUNT(*) FROM feederdtmapping WHERE feedercode = @oldfeedercode AND dtcode = @olddtcode";
                    var mappingExists = await dataLibrary.ExecuteScalarAsync(checkMapping, mappingParam, null);
                    if (Convert.ToInt16(mappingExists) != 0 && !string.IsNullOrEmpty(SafeGet(oldcodes, 1)) && !string.IsNullOrEmpty(SafeGet(oldcodes, 2)))
                    {
                        string insertMapping = "UPDATE feederdtmapping SET dtcode = @dtcode,feedercode = @feedercode WHERE feedercode = @oldfeedercode AND dtcode = @olddtcode ";
                        await dataLibrary.SQLExecuteNonQueryAsync(insertMapping, mappingParam, true);
                        mappingUpdated++;
                    }
                    else
                    {
                        // check for both new feedercode and dtcode
                        string checkNewMapping = "SELECT COUNT(*) FROM feederdtmapping WHERE feedercode = @feedercode AND dtcode = @dtcode";
                        var mappingNewExists = await dataLibrary.ExecuteScalarAsync(checkNewMapping, mappingParam, null);
                        if (Convert.ToInt16(mappingNewExists) == 0)
                        {
                            string insertMapping = "INSERT INTO feederdtmapping(feedercode, dtcode) VALUES (@feedercode, @dtcode)";
                            await dataLibrary.SQLExecuteNonQueryAsync(insertMapping, mappingParam, true);
                            mappingInserted++;
                        }
                    }
                }
            }
            status = $"Substation: Inserted={substationInserted}, Updated={substationUpdated}; " +
            $"Feeder: Inserted={feederInserted}, Updated={feederUpdated}; " +
            $"DT: Inserted={dtInserted}, Updated={dtUpdated}; " +
            $"Feeder-DT Mapping: Inserted={mappingInserted}, Updated={mappingUpdated}";
            //Determine final status message based on operation type and counters
            bool anyInserted = substationInserted + feederInserted + dtInserted + mappingInserted > 0;
            bool anyUpdated = substationUpdated + feederUpdated + dtUpdated + mappingUpdated > 0;
            string finalStatus;

            if (operation == "New")
            {
                // For New: Nochange if no insertion or updation; Success if any insertion or updation
                if (!anyInserted)
                    finalStatus = "No Change";
                else
                    finalStatus = "Success";
            }
            else if (operation == "Update")
            {
                // For Update: Nochange if no updation; Success if any updation or insertion
                if (!anyUpdated)
                    finalStatus = "No Change";
                else
                    finalStatus = "Success";
            }
            else
            {
                // fallback
                finalStatus = "Unknown operation type";
            }

            // Optionally include detailed counts in final return
            return finalStatus;
        }

        private async Task<HierarchyUpdateResult> PerformInternalHierarchyUpdateAsyncV2(
                GenericHierarchyChange change,
                HierarchyChangeRequest request,
                string newCode,
                string newName,
                string oldCode,
                string oldName,
                DataLibraryHelper dataLibrary,
                int payloadId,
                string newHash,
                string oldHash,
                Guid payloadNextId, bool hasNetAndOffcHierarchy)
        {
            string finalStatusOfInsertion = string.Empty;

            string newhash = string.Empty;
            string oldhash = string.Empty;

            // Helper: Safe string join for hierarchy hash generation
            string ComposeHashString(string[] parts)
            {
                return (parts == null || parts.Length <= 1)
                    ? null
                    : string.Join("$", parts.Skip(1).Take(5)).ToLowerInvariant();
            }

            string SafeGet(string[] arr, int index) =>
                (arr != null && arr.Length > index) ? arr[index] : string.Empty;

            // Track computed hashes
            string computedNewHash = newHash;
            string computedOldHash = oldHash;
            bool operationSucceeded = false;

            // --------------------------- OFFICE HIERARCHY ----------------------------
            if (change.ChangeType.Equals("OfficeHierarchy", StringComparison.OrdinalIgnoreCase))
            {
                string[] newParts = newCode?.Split("$$") ?? Array.Empty<string>();
                string[] oldParts = oldCode?.Split("$$") ?? Array.Empty<string>();
                string[] newNames = newName?.Split("$$") ?? Array.Empty<string>();

                if (oldParts.Length < 2)
                {
                    UpdateChangeLogStatus(dataLibrary, payloadId, change.ChangeType, request.Operation, "Invalid oldCode", payloadNextId);
                    return new HierarchyUpdateResult(operationSucceeded, computedNewHash, computedOldHash);
                }

                string hashString = ComposeHashString(newParts);
                string oldHashString = ComposeHashString(oldParts);
                computedNewHash = hashString?.ToLowerInvariant();
                computedOldHash = oldHashString?.ToLowerInvariant();

                if (!hasNetAndOffcHierarchy)
                {
                    if (request.Operation.Equals("New", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.IsNullOrEmpty(hashString))
                            throw new ArgumentException("Invalid newCode format for hierarchy.");

                        var checkParams = new ParameterCollection();
                        checkParams.Add("@hashString", hashString);

                        string checkSql = "SELECT COUNT(*) FROM hierarchy WHERE hash = MD5(@hashString)";
                        int count = Convert.ToInt32(await dataLibrary.ExecuteScalarAsync(checkSql, checkParams, null));

                        if (count == 0)
                        {
                            var levelParts = newParts?.Skip(1).Take(5).ToArray() ?? Array.Empty<string>();
                            var levelNames = newNames?.Skip(1).Take(5).ToArray() ?? Array.Empty<string>();

                            string insertSql = @"
                              INSERT INTO public.hierarchy(
                                  definitionid, l1, l2, l3, l4, l5, l6, hash,
                                  l1_name, l2_name, l3_name, l4_name, l5_name, l6_name)
                              VALUES (
                                  1, @l1, @l2, @l3, @l4, @l5, @l6, MD5(@hashString),
                                  @l1_name, @l2_name, @l3_name, @l4_name, @l5_name, @l6_name)";

                            var insertParams = new ParameterCollection();
                            insertParams.Add("@l1", levelParts.ElementAtOrDefault(0) ?? "");
                            insertParams.Add("@l2", levelParts.ElementAtOrDefault(1) ?? "");
                            insertParams.Add("@l3", levelParts.ElementAtOrDefault(2) ?? "");
                            insertParams.Add("@l4", levelParts.ElementAtOrDefault(3) ?? "");
                            insertParams.Add("@l5", levelParts.ElementAtOrDefault(4) ?? "");
                            insertParams.Add("@l6", levelParts.ElementAtOrDefault(5) ?? "");
                            insertParams.Add("@l1_name", levelNames.ElementAtOrDefault(0) ?? "");
                            insertParams.Add("@l2_name", levelNames.ElementAtOrDefault(1) ?? "");
                            insertParams.Add("@l3_name", levelNames.ElementAtOrDefault(2) ?? "");
                            insertParams.Add("@l4_name", levelNames.ElementAtOrDefault(3) ?? "");
                            insertParams.Add("@l5_name", levelNames.ElementAtOrDefault(4) ?? "");
                            insertParams.Add("@l6_name", levelNames.ElementAtOrDefault(5) ?? "");
                            insertParams.Add("@hashString", hashString);

                            await dataLibrary.SQLExecuteNonQueryAsync(insertSql, insertParams, true);
                            await UpdateChangeLogStatusAsync(dataLibrary, payloadId, change.ChangeType, request.Operation, "Success", payloadNextId);
                            operationSucceeded = true;
                        }
                        else
                        {
                            await UpdateChangeLogStatusAsync(dataLibrary, payloadId, change.ChangeType, request.Operation, "No Change", payloadNextId);
                        }
                    }
                    else if (request.Operation.Equals("Update", StringComparison.OrdinalIgnoreCase))
                    {

                        // ====================================
                        // 1. FIND ALL MATCHING ROWS (NO LIMIT)
                        // oldParts: [company, l1, l2, l3, l4]
                        // ====================================

                        var pFind = new ParameterCollection();
                        List<string> where = new List<string>();

                        int oldLevelCount = oldParts.Length - 1;
                        if (oldLevelCount > 4) oldLevelCount = 4;

                        for (int i = 1; i <= oldLevelCount; i++)
                        {
                            where.Add($"l{i} = @l{i}");
                            pFind.Add($"@l{i}", oldParts[i]);
                        }

                        string sqlFind = $@"
    SELECT id,
           l1, l2, l3, l4,
           l1_name, l2_name, l3_name, l4_name
    FROM hierarchy
    WHERE {string.Join(" AND ", where)};
";

                        DataTable dtRows = dataLibrary.SQLGetDataTable(sqlFind, pFind);

                        if (dtRows == null || dtRows.Rows.Count == 0)
                        {
                            UpdateChangeLogStatus(dataLibrary, payloadId, change.ChangeType, request.Operation, "Old Code not exist", payloadNextId);
                            return new HierarchyUpdateResult(operationSucceeded, computedNewHash, computedOldHash);
                        }

                        // ===============================
                        //   PROCESS EACH ROW
                        // ===============================

                        foreach (DataRow existing in dtRows.Rows)
                        {
                            int existingId = Convert.ToInt32(existing["id"]);

                            string[] finalL = new string[4];
                            string[] finalN = new string[4];

                            // Load original DB values
                            for (int i = 0; i < 4; i++)
                            {
                                finalL[i] = existing[$"l{i + 1}"]?.ToString() ?? "";
                                finalN[i] = existing[$"l{i + 1}_name"]?.ToString() ?? "";
                            }

                            // Apply new values
                            for (int i = 0; i < 4; i++)
                            {
                                if (newParts.Length > i + 1)
                                    finalL[i] = newParts[i + 1] ?? "";

                                if (newNames.Length > i + 1)
                                    finalN[i] = newNames[i + 1] ?? "";
                            }

                            // ===============================
                            // HASH CALCULATION
                            // ===============================

                            string newHashString = string.Join("$", finalL).ToLowerInvariant();
                            //string oldHashString = ComposeHashString(oldParts);

                            newhash = newHashString;
                            oldhash = oldHashString;
                            computedNewHash = newHashString;
                            computedOldHash = oldHashString;

                            // ===============================
                            // COLLISION CHECK
                            // ===============================
                            var pChk = new ParameterCollection();
                            pChk.Add("@hash", newHashString);

                            string sqlChk = "SELECT id FROM hierarchy WHERE hash = MD5(@hash) LIMIT 1";
                            object chkResult = dataLibrary.ExecuteScalar(sqlChk, pChk, null);

                            if (chkResult != null && chkResult != DBNull.Value)
                            {
                                int foundId = Convert.ToInt32(chkResult);
                                if (foundId != existingId)
                                {
                                    // skip this row — duplicate
                                    continue;
                                }
                            }

                            // ===============================
                            // CHANGE DETECTION
                            // ===============================

                            bool anyChange = false;

                            for (int i = 0; i < 4; i++)
                            {
                                if (!string.Equals(existing[$"l{i + 1}"]?.ToString() ?? "", finalL[i], StringComparison.OrdinalIgnoreCase))
                                {
                                    anyChange = true;
                                    break;
                                }
                            }

                            if (!anyChange)
                            {
                                for (int i = 0; i < 4; i++)
                                {
                                    if (!string.Equals(existing[$"l{i + 1}_name"]?.ToString() ?? "", finalN[i], StringComparison.OrdinalIgnoreCase))
                                    {
                                        anyChange = true;
                                        break;
                                    }
                                }
                            }

                            if (!anyChange)
                                continue;  // skip row

                            // ===============================
                            // UPDATE ROW (THIS IS NOW LOOPED)
                            // ===============================

                            var pUpd = new ParameterCollection();

                            for (int i = 0; i < 4; i++)
                            {
                                pUpd.Add($"@l{i + 1}", finalL[i]);
                                pUpd.Add($"@n{i + 1}", finalN[i]);
                            }

                            pUpd.Add("@hash", newHashString);
                            pUpd.Add("@id", existingId);

                            string sqlUpdate = @"
        UPDATE public.hierarchy SET
            l1=@l1, l2=@l2, l3=@l3, l4=@l4,
            l1_name=@n1, l2_name=@n2, l3_name=@n3, l4_name=@n4,
            hash = MD5(@hash)
        WHERE id = @id;
    ";

                            dataLibrary.SQLExecuteNonQuery(sqlUpdate, pUpd, false);

                            operationSucceeded = true;
                        }

                        UpdateChangeLogStatus(dataLibrary, payloadId, change.ChangeType, request.Operation, "Success", payloadNextId);

                        return new HierarchyUpdateResult(operationSucceeded, computedNewHash, computedOldHash);
                    }
                }

            }

            // --------------------------- NETWORK HIERARCHY ----------------------------
            if (change.ChangeType.Equals("NetworkHierarchy", StringComparison.OrdinalIgnoreCase))
            {
                string[] newParts = newCode?.Split("$$");
                string[] oldParts = oldCode?.Split("$$");
                string[] newNames = newName?.Split("$$");

                if (newParts == null || newParts.Length < 2)
                    return new HierarchyUpdateResult(operationSucceeded, computedNewHash, computedOldHash);

                if (request.Operation.Equals("New", StringComparison.OrdinalIgnoreCase))
                {
                    var param = new ParameterCollection();
                    param.Add("@hash", newhash);

                    string checkHashSql = "SELECT id FROM hierarchy WHERE hash = MD5(@hash)";
                    var existingId = await dataLibrary.ExecuteScalarAsync(checkHashSql, param, null);



                    if (existingId != DBNull.Value && int.TryParse(existingId.ToString(), out int existingIntId))
                    {
                        finalStatusOfInsertion = await InsertNetworkHierarchyAsyncV2(
                            dataLibrary, newParts, oldParts, newNames, computedNewHash, existingIntId, 0, request.Operation);

                        operationSucceeded = !string.IsNullOrWhiteSpace(finalStatusOfInsertion);
                    }

                    await UpdateChangeLogStatusAsync(dataLibrary, payloadId, change.ChangeType, request.Operation, finalStatusOfInsertion, payloadNextId);
                }
                else if (request.Operation.Equals("Update", StringComparison.OrdinalIgnoreCase))
                {
                    var param = new ParameterCollection();
                    param.Add("@newhash", newHash);
                    param.Add("@oldhash", oldHash);

                    string checkHashSql = "SELECT id FROM public.hierarchy WHERE hash = MD5(@newhash)";
                    var newexistingId = await dataLibrary.ExecuteScalarAsync(checkHashSql, param, null);

                    string checkoldHashSql = "SELECT id FROM public.hierarchy WHERE hash = MD5(@oldhash)";
                    var existingId = await dataLibrary.ExecuteScalarAsync(checkoldHashSql, param, null);

                    int oldId = 0;
                    int newId = 0;

                    if (existingId != null && int.TryParse(existingId.ToString(), out int tempOld))
                        oldId = tempOld;

                    if (newexistingId != null && int.TryParse(newexistingId.ToString(), out int tempNew))
                        newId = tempNew;


                    if (existingId != null && int.TryParse(existingId.ToString(), out int existingIntId))
                    {
                        finalStatusOfInsertion = await InsertNetworkHierarchyAsyncV2(
                            dataLibrary, newParts, oldParts, newNames, computedOldHash, oldId, newId, request.Operation);
                        operationSucceeded = !string.IsNullOrWhiteSpace(finalStatusOfInsertion);
                    }

                    await UpdateChangeLogStatusAsync(dataLibrary, payloadId, change.ChangeType, request.Operation, finalStatusOfInsertion, payloadNextId);
                }
            }

            // --------------------------- METER INSTALLATION ----------------------------
            if (change.ChangeType.Equals("MeterInstallation", StringComparison.OrdinalIgnoreCase))
            {
                // Future logic can go here
            }

            //Return final result correctly using your record constructor
            return new HierarchyUpdateResult(operationSucceeded, computedNewHash, computedOldHash);
        }

        public async Task UpdateMeterHierarchyAsyncV2(string meterNumber, string newCode, string newName)
        {
            using DataLibraryHelper dataLibrary = base.GetDataLibraryInstance(); // ? regular using

            string responsePayloadJson = string.Empty;

            try
            {


                var levels = newCode.Split("$$");
                var nameLevels = newName.Split("$$");

                //check meter type and levels for which type of meter.


                // 3. Compute hash (only first 4 levels)
                int ofclhrchyId = 0;
                string hierarchyHashString = string.Join("$", levels.Take(4));
                var hashParam = new ParameterCollection();
                hashParam.Add("@hash", MD5Hash(hierarchyHashString.ToLower()));


                string selectHierarchy = "SELECT id FROM hierarchy WHERE hash = @hash";
                var hierarchyIdObj = await dataLibrary.ExecuteScalarAsync(selectHierarchy, hashParam, null);
                var levelParts = levels?.Take(4).ToArray() ?? Array.Empty<string>();
                var levelNames = nameLevels?.Take(4).ToArray() ?? Array.Empty<string>();
                var networkNames = nameLevels?.Skip(4).Take(3) ?? Array.Empty<string>();
                var networkParts = levels?.Skip(4).Take(3);
                //inserting hierarchy if not found
                if (hierarchyIdObj == null || hierarchyIdObj == DBNull.Value)
                {



                    var checkParams = new ParameterCollection();
                    checkParams.Add("@hashString", hierarchyHashString);

                    string insertSql = @"
                              INSERT INTO public.hierarchy(
                                  definitionid, l1, l2, l3, l4, l5, l6, hash,
                                  l1_name, l2_name, l3_name, l4_name, l5_name, l6_name)
                              VALUES (
                                  1, @l1, @l2, @l3, @l4, @l5, @l6, MD5(@hashString),
                                  @l1_name, @l2_name, @l3_name, @l4_name, @l5_name, @l6_name)";

                    var insertParams = new ParameterCollection();
                    insertParams.Add("@l1", levelParts.ElementAtOrDefault(0) ?? "");
                    insertParams.Add("@l2", levelParts.ElementAtOrDefault(1) ?? "");
                    insertParams.Add("@l3", levelParts.ElementAtOrDefault(2) ?? "");
                    insertParams.Add("@l4", levelParts.ElementAtOrDefault(3) ?? "");
                    insertParams.Add("@l5", levelParts.ElementAtOrDefault(4) ?? "");
                    insertParams.Add("@l6", levelParts.ElementAtOrDefault(5) ?? "");
                    insertParams.Add("@l1_name", levelNames.ElementAtOrDefault(0) ?? "");
                    insertParams.Add("@l2_name", levelNames.ElementAtOrDefault(1) ?? "");
                    insertParams.Add("@l3_name", levelNames.ElementAtOrDefault(2) ?? "");
                    insertParams.Add("@l4_name", levelNames.ElementAtOrDefault(3) ?? "");
                    insertParams.Add("@l5_name", levelNames.ElementAtOrDefault(4) ?? "");
                    insertParams.Add("@l6_name", levelNames.ElementAtOrDefault(5) ?? "");
                    insertParams.Add("@hashString", hierarchyHashString);

                    ofclhrchyId = Convert.ToInt32(await dataLibrary.SQLExecuteNonQueryAsync(insertSql, insertParams, true));
                    //await UpdateChangeLogStatusAsync(dataLibrary, payloadId, change.ChangeType, request.Operation, "Success", payloadNextId);
                    //operationSucceeded = true;

                    var insertNetHierarchy = await InsertNetworkHierarchyAsync(
                          dataLibrary, networkParts.ToArray(), [], networkNames.ToArray(), hierarchyHashString, ofclhrchyId, "New");



                }
                else
                {
                    var updateHierachyParam = new ParameterCollection();
                    updateHierachyParam.Add("@l1_name", levelNames.ElementAtOrDefault(0) ?? "");
                    updateHierachyParam.Add("@l2_name", levelNames.ElementAtOrDefault(1) ?? "");
                    updateHierachyParam.Add("@l3_name", levelNames.ElementAtOrDefault(2) ?? "");
                    updateHierachyParam.Add("@l4_name", levelNames.ElementAtOrDefault(3) ?? "");
                    updateHierachyParam.Add("@l5_name", levelNames.ElementAtOrDefault(4) ?? "");
                    updateHierachyParam.Add("@l6_name", levelNames.ElementAtOrDefault(5) ?? "");
                    updateHierachyParam.Add("@ofclid", hierarchyIdObj);


                    string updatehierarchy = "UPDATE public.hierarchy SET l1_name=@l1_name, l2_name= @l2_name , l3_name = @l3_name, l4_name = @l4_name  WHERE id = @ofclid";
                    int rowshierachyAffected = Convert.ToInt32(await dataLibrary.SQLExecuteNonQueryAsync(updatehierarchy, updateHierachyParam, true));

                    var insertNetHierarchy = await InsertNetworkHierarchyAsync(
dataLibrary, networkParts.ToArray(), [], networkNames.ToArray(), hierarchyHashString, Convert.ToInt32(hierarchyIdObj), "New");

                }

                int hierarchyId = (hierarchyIdObj != null && Convert.ToInt32(hierarchyIdObj) > 0) ? Convert.ToInt32(hierarchyIdObj) : ofclhrchyId;

                // 4. Build network device code
                string nwDvCode = levels.Length == 7
                    ? $"{levels[4]}/{levels[5]}/{levels[6]}"
                    : $"{levels[4]}/{levels[5]}";

                // 5. Update meter installation
                var updateParam = new ParameterCollection();
                updateParam.Add("@ofclhrchy", hierarchyId);
                updateParam.Add("@nwdvccode", nwDvCode);
                updateParam.Add("@mtrno", meterNumber);

                string updateMeter = "UPDATE meterinstallation SET ofclhrchy = @ofclhrchy, nwdvccode = @nwdvccode WHERE mtrno = @mtrno";
                int rowsAffected = Convert.ToInt32(await dataLibrary.SQLExecuteNonQueryAsync(updateMeter, updateParam, true));

                // 6. Prepare response payload
                responsePayloadJson = JsonSerializer.Serialize(new
                {
                    Status = rowsAffected > 0 ? "Success" : "NoRowsUpdated",
                    Message = rowsAffected > 0 ? "Meter hierarchy updated successfully" : "No record updated",
                    MeterNumber = meterNumber,
                    HierarchyId = hierarchyId,
                    NwDeviceCode = nwDvCode
                });
            }
            catch (Exception ex)
            {
                // 7. Always capture failure response
                responsePayloadJson = JsonSerializer.Serialize(new
                {
                    Status = "Failed",
                    Message = ex.Message,
                    MeterNumber = meterNumber,
                    StackTrace = ex.StackTrace
                });

                throw;
            }
            finally
            {
                // 8. Always log both request and response payloads (even in failure)
                await InsertChangeLogForMeterUpdateAsync(dataLibrary, meterNumber, newCode, responsePayloadJson);
            }
        }
        public async Task<bool> ValidateMeterLevelAsync(
   string meterNo,
   string[] levels)
        {
            // Query
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();

            var param = new ParameterCollection();
            param.Add("@meterNumber", meterNo);

            const string query = "SELECT instlType FROM meterinstallation WHERE mtrno = @meterNumber";

            object result = dataLibrary.ExecuteScalar(query, param, null);

            string instlType = result?.ToString() ?? "";

            if (string.IsNullOrWhiteSpace(instlType))
                throw new KeyNotFoundException("Meter not found in system");

            int length = levels?.Length ?? 0;

            // Define allowed level lengths for each meter type
            var allowedLevels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        { "DT Meter", 6 },
        { "HTCT Meter", 7 },
        { "LTCT Meter", 7 },
        { "WC Meter", 7 }
    };

            // Validate meter type
            if (!allowedLevels.ContainsKey(instlType))
                throw new Exception($"Unknown meter type: {instlType}");

            // Check if length matches required level count
            if (length != allowedLevels[instlType])
            {
                //throw new Exception(
                //    $"Meter type '{instlType}' requires {allowedLevels[instlType]} levels, but got {length}."
                //);

                await InsertChangeLogForMeterUpdateAsync(dataLibrary, meterNo, instlType, $"Meter type '{instlType}' requires {allowedLevels[instlType]} levels, but got {length}.");
                return false;
            }

            return true; // Pass
        }

        #endregion v2

        string SyncNetworkHierarchy(DataLibraryHelper dataLibrary, HierarchyChangeRequestSync request, string hash, int existingId)
        {
            string status = string.Empty;
            int substationInserted = 0, substationUpdated = 0;
            int feederInserted = 0, feederUpdated = 0;
            int dtInserted = 0, dtUpdated = 0;
            int mappingInserted = 0, mappingUpdated = 0;


            int substationId;
            var substationParam = new ParameterCollection();

            substationParam.Add("@code", request.SubstationCode);
            substationParam.Add("@name", request.SubstationName ?? null);
            substationParam.Add("@ofclhrchy", existingId);
            if (request.RequestType == 1)
            {
                string checkSubstation = "SELECT id FROM substation WHERE substationcode = @code AND ofclhrchy = @ofclhrchy ";
                var substationExists = dataLibrary.ExecuteScalar(checkSubstation, substationParam, null);
                substationId = Convert.ToInt32(substationExists);
                if (substationExists != null)
                {

                    string updateSubstation = "UPDATE substation SET substationname = @name WHERE substationcode = @code AND ofclhrchy = @ofclhrchy";
                    dataLibrary.SQLExecuteNonQuery(updateSubstation, substationParam, true);
                    substationUpdated++;

                }
                else
                {
                    string insertSubstation = "INSERT INTO substation(substationcode, substationname, ofclhrchy) VALUES (@code, @name, @ofclhrchy) ";
                    substationId = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(insertSubstation, substationParam, true));
                    substationInserted++;
                }
                var feederParam = new ParameterCollection();
                feederParam.Add("@code", request.FeederCode);
                feederParam.Add("@name", request.FeederName ?? "");
                feederParam.Add("@typeoffeeder", request.FeederCategory ?? "");
                feederParam.Add("@longitude", (double)(request.Longitude ?? 0));
                feederParam.Add("@latitude", (double)(request.Latitude ?? 0));

                // Extract numeric voltage value
                string voltageString = request.FeederSupplyVoltage?.ToUpper().Replace("KV", "").Trim();

                // Try to parse to a number
                if (decimal.TryParse(voltageString, out decimal voltageValue))
                {
                    feederParam.Add("@voltagelevel", voltageValue);
                }
                else
                {
                    // Set a default value or handle the error appropriately
                    feederParam.Add("@voltagelevel", DBNull.Value); // or 0, depending on your logic
                }

                //feederParam.Add("@voltagelevel", request.FeederSupplyVoltage ?? "");

                feederParam.Add("@ofclhrchy", existingId);
                feederParam.Add("@pss", substationId);
                string checkFeeder = "SELECT feedercode FROM feedermaster WHERE feedercode = @code AND pss = @pss AND ofclhrchy = @ofclhrchy";
                var feederExists = dataLibrary.ExecuteScalar(checkFeeder, feederParam, null);

                if (feederExists != null)
                {
                    string updateFeeder = "UPDATE feedermaster SET feedername = @name, typeoffeeder = @typeoffeeder, voltagelevel = @voltagelevel WHERE feedercode = @code AND pss = @pss AND ofclhrchy = @ofclhrchy";
                    dataLibrary.SQLExecuteNonQuery(updateFeeder, feederParam, true);
                    feederUpdated++;
                }
                else if (!string.IsNullOrEmpty(request.FeederCode) && existingId > 0)
                {
                    string insertFeeder = "INSERT INTO feedermaster(feedercode, feedername, ofclhrchy, pss,feedercapacity, typeoffeeder, voltagelevel, longitude, latitude) VALUES (@code, @name, @ofclhrchy, @pss, 11, @typeoffeeder, @voltagelevel, @longitude, @latitude)";
                    dataLibrary.SQLExecuteNonQuery(insertFeeder, feederParam, true);
                    feederInserted++;
                }
                var dtParam = new ParameterCollection();
                dtParam.Add("@code", request.DtcCode);
                dtParam.Add("@name", request.DtcName ?? null);
                dtParam.Add("@dtcapacity", (double)(request.DtcKva ?? 0));
                dtParam.Add("@longitude", (double)(request.Longitude ?? 0));
                dtParam.Add("@latitude", (double)(request.Latitude ?? 0));
                dtParam.Add("@adtnlname1", request.DtcAddress ?? null);
                dtParam.Add("@ofclhrchy", existingId);
                string checkDt = "SELECT dtcode FROM dtmaster WHERE dtcode = @code AND ofclhrchy = @ofclhrchy";
                var dtExists = dataLibrary.ExecuteScalar(checkDt, dtParam, null);

                if (dtExists != null)
                {
                    string updateDt = "UPDATE dtmaster SET dtname = @name, adtnlname1 = @adtnlname1, dtcapacity = @dtcapacity WHERE dtcode = @code AND ofclhrchy = @ofclhrchy";
                    dataLibrary.SQLExecuteNonQuery(updateDt, dtParam, true);
                    dtUpdated++;
                }
                else if (!string.IsNullOrEmpty(request.DtcCode) && existingId > 0)
                {
                    string insertDt = "INSERT INTO dtmaster(dtcode, dtname, ofclhrchy,typeofdt,adtnlname1,dtcapacity, longitude, latitude) VALUES (@code, @name, @ofclhrchy,'Public',@adtnlname1,@dtcapacity, @longitude, @latitude)";
                    dataLibrary.SQLExecuteNonQuery(insertDt, dtParam, true);
                    dtInserted++;
                }
                if (!string.IsNullOrWhiteSpace(request.FeederCode) && !string.IsNullOrWhiteSpace(request.DtcCode))
                {
                    var mappingParam = new ParameterCollection();
                    mappingParam.Add("@feedercode", request.FeederCode);
                    mappingParam.Add("@dtcode", request.DtcCode);
                    string checkMapping = "SELECT COUNT(*) FROM feederdtmapping WHERE feedercode = @feedercode AND dtcode = @dtcode";
                    var mappingExists = Convert.ToInt32(dataLibrary.ExecuteScalar(checkMapping, mappingParam, null));
                    if (mappingExists == 0)
                    {
                        string insertMapping = "INSERT INTO feederdtmapping(feedercode, dtcode) VALUES (@feedercode, @dtcode)";
                        dataLibrary.SQLExecuteNonQuery(insertMapping, mappingParam, true);
                        mappingInserted++;
                    }
                }
            }

            status = $"Substation: Inserted={substationInserted}, Updated={substationUpdated}; " +
            $"Feeder: Inserted={feederInserted}, Updated={feederUpdated}; " +
            $"DT: Inserted={dtInserted}, Updated={dtUpdated}; " +
            $"Feeder-DT Mapping: Inserted={mappingInserted}, Updated={mappingUpdated}";
            bool anyInserted = substationInserted + feederInserted + dtInserted + mappingInserted > 0;
            bool anyUpdated = substationUpdated + feederUpdated + dtUpdated + mappingUpdated > 0;
            string finalStatus;

            if (request.RequestType == 1)
            {
                if (!anyInserted)
                    finalStatus = "No Change";
                else
                    finalStatus = "Success";
            }
            else
            {
                finalStatus = "Unknown operation type";
            }
            return finalStatus;
        }
        //TODO: MI Uodate Meter Hierarchy need to be write

        // Utility
        private static string MD5Hash(string input)
        {
            using var md5 = System.Security.Cryptography.MD5.Create();
            var inputBytes = System.Text.Encoding.UTF8.GetBytes(input);
            var hashBytes = md5.ComputeHash(inputBytes);
            return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
        }

        #endregion RJFeeder


    }
}
