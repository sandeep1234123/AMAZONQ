using Genus.IoT.Essentials.DataStructures;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Genus.IoT.Essentials.Extensions
{
    public class RangeRequestExtensions
    {
        public static RangeRequest BuildRangeRequest(string base64JsonString, int lookBackInMonth = 0, int lookBackInDays = 0)
        {
            RangeRequest rangeRequest = null;

            int? start = null;
            int? end = null;
            int? totalRecords = null;
            Dictionary<string, string> search = null;
            Dictionary<string, object> filters = null;

            if (string.IsNullOrWhiteSpace(base64JsonString))
            {
                start = 1;
                end = 10;
                if (lookBackInMonth > 0)
                {
                    filters = new Dictionary<string, object>() {
                        { "createdDateFrom", DateTime.Now.Date.AddMonths(-lookBackInMonth)},
                        { "createdDateTo", DateTime.Now.Date.AddDays(1).AddMinutes(-1)},
                    };
                }
                if (lookBackInDays > 0)
                {
                    filters = new Dictionary<string, object>() {
                        { "createdDateFrom", DateTime.Now.Date.AddDays(-lookBackInDays)},
                        { "createdDateTo", DateTime.Now.Date.AddDays(1).AddMinutes(-1)},
                    };
                }


                rangeRequest = BuildRangeRequest(null, start, end, totalRecords, search, filters);
            }
            else
            {
                rangeRequest = BuildRangeRequest(base64JsonString, null, null, null);
                if (rangeRequest.Filters?.Count == 0 && lookBackInDays > 0)
                {
                    filters = new Dictionary<string, object>() {
                        { "createdDateFrom", DateTime.Now.Date.AddDays(-lookBackInDays)},
                        { "createdDateTo", DateTime.Now.Date.AddDays(1).AddMinutes(-1)},
                    };
                    rangeRequest.Filters = filters;
                }
            }

            return rangeRequest;
        }
        public static RangeRequest BuildRangeRequest(string filterAsBase64JsonString,
                int? start = null, int? end = null, int? totalRecords = null,
                Dictionary<string, string> search = null, Dictionary<string, object> filters = null)
        {
            RangeRequest rangeRequest = null;

            if (!string.IsNullOrWhiteSpace(filterAsBase64JsonString))
            {
                string decodedJson = Encoding.UTF8.GetString(Convert.FromBase64String(filterAsBase64JsonString));
                rangeRequest = JsonSerializer.Deserialize<RangeRequest>(decodedJson, JsonExtensions.GetSerializerOptions());

                if (rangeRequest.Filters is not null)
                {
                    foreach (var parameter in rangeRequest.Filters)
                    {
                        if (parameter.Value is JsonElement && parameter.Value is not null)
                        {
                            rangeRequest.Filters[parameter.Key] = JsonExtensions.GetValueFromJson(parameter.Key, parameter.Value);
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



    }
}
