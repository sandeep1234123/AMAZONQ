using Microsoft.AspNetCore.Mvc.ModelBinding;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace API.Validation
{
    public static class HierarchyValidation
    {
        public static HierarchyChangeResponse BuildDynamicErrorResponse(
     IEnumerable<KeyValuePair<string, ModelStateEntry>> payload,
     IEnumerable<HierarchyChangeRequestModel> requests)
        {
            var hierarchyErrors = requests.ToList();

            foreach (var entry in payload)
            {
                if (!entry.Value.Errors.Any()) continue;

                int itemIndex = ExtractIndex(entry.Key);
                int changeIndex = ExtractChangeIndex(entry.Key);
                string field = ExtractFieldName(entry.Key).ToLower();

                var item = hierarchyErrors[itemIndex];

                foreach (var err in entry.Value.Errors)
                {
                    string errorMsg = err.ErrorMessage;
                    bool isUpdate = item.Operation?.Equals("Update", StringComparison.OrdinalIgnoreCase) ?? false;
                    string finalError = isUpdate ? $"ERROR: {field} cannot be empty" : $"ERROR: {field} cannot be empty";

                    // -------------------------
                    // TOP LEVEL: id / operation / timestamp
                    // -------------------------
                    if (field == "id")
                    {
                        item.Id = finalError;
                        continue;
                    }
                    if (field == "operation")
                    {
                        item.Operation = finalError;
                        continue;
                    }
                    if (field == "timestamp")
                    {
                        item.Timestamp = isUpdate
                            ? "ERROR: timestamp cannot be empty for update"
                            : finalError;
                        continue;
                    }

                    // -------------------------
                    // CHANGE BLOCK
                    // -------------------------
                    while (item.Changes.Count <= changeIndex)
                    {
                        item.Changes.Add(new GenericHierarchyChangeModel
                        {
                            ChangeTypeValue = new ChangeTypeValue()
                        });
                    }

                    var changeBlock = item.Changes[changeIndex];

                    // changeType missing
                    if (field == "changetype")
                    {
                        changeBlock.ChangeType = "ERROR: changeType cannot be empty";
                        continue;
                    }

                    if (changeBlock.ChangeTypeValue == null)
                        changeBlock.ChangeTypeValue = new ChangeTypeValue();

                    // -------------------------
                    // changeTypeValue fields
                    // -------------------------
                    switch (field)
                    {
                        case "old_code":
                            changeBlock.ChangeTypeValue.Old_Code = finalError;
                            break;

                        case "new_code":
                            changeBlock.ChangeTypeValue.New_Code = finalError;
                            break;

                        case "new_name":
                            changeBlock.ChangeTypeValue.New_Name = finalError;
                            break;

                        case "meter_number":
                            changeBlock.ChangeTypeValue.Meter_Number = finalError;
                            break;
                    }
                }
            }

            return new HierarchyChangeResponse
            {
                StartTimestamp = DateTime.UtcNow,
                EndTimestamp = DateTime.UtcNow,
                RequestId = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(),
                Message = "Request validation failed",
                HierarchyChanges = hierarchyErrors
            };
        }


        public static int ExtractIndex(string key)
        {
            string[] parts = key.Split('.');

            foreach (var p in parts)
            {
                // Match [0]
                if (p.StartsWith("[") && p.EndsWith("]"))
                {
                    if (int.TryParse(p.Trim('[', ']'), out int index))
                        return index;
                }

                // Match something like "0"
                if (int.TryParse(p, out int simpleIndex))
                    return simpleIndex;

                // Match something like "model[1]" or "items[3]"
                int open = p.IndexOf('[');
                int close = p.IndexOf(']');
                if (open > 0 && close > open)
                {
                    string number = p.Substring(open + 1, close - open - 1);
                    if (int.TryParse(number, out int result))
                        return result;
                }
            }

            return 0; // default
        }



        public static string ExtractFieldName(string key)
        {
            return key.Split('.').Last().ToLower();
        }
        public static int ExtractChangeIndex(string key)
        {
            // Split by '.'
            string[] parts = key.Split('.');

            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim();

                // Match both: changes[2], Changes[2]
                if (p.StartsWith("changes[", StringComparison.OrdinalIgnoreCase))
                {
                    int start = p.IndexOf('[') + 1;
                    int end = p.IndexOf(']');
                    if (start > 0 && end > start)
                    {
                        string number = p.Substring(start, end - start);
                        if (int.TryParse(number, out int result))
                            return result;
                    }
                }
            }

            return 0; // default index
        }
    }
}
