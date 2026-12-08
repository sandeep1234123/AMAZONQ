using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Genus.IoT.Essentials.DataStructures
{
    public class RangeRequest : ReportFilter
    {
        #region For Asset Management
        public int? TotalRecords { get; set; }
        public int? Start { get; set; }
        public int? End { get; set; }

        [Obsolete]
        public RangeRequest()
        { }

        public RangeRequest(Int32? start = null, Int32? end = null, Int32? totalRecords = null,
          Dictionary<string, string> search = null,
          Dictionary<string, Object> additionalFilters = null)
          : base(search, additionalFilters)
        {
            Start = start;
            End = end;
            TotalRecords = totalRecords;
        }
        #endregion

        //#region For HES
        //public string DeviceID { get; set; }
        //public int? TotalRecords { get; set; }
        //public int Start { get; set; }
        //public int End { get; set; }
        //public Dictionary<string, string> AdditionalFilters { get; set; }
        //public RangeRequest()
        //   : this(null, null)
        //{
        //}
        //public RangeRequest(DateTime? defaultStartDate, DateTime? defaultEndDate)
        //    : base(defaultStartDate, defaultEndDate)
        //{
        //    Initialize();
        //}
        //public RangeRequest(string base64JsonString, DateTime? defaultStartDate, DateTime? defaultEndDate)
        //    : base(base64JsonString, defaultStartDate, defaultEndDate)
        //{
        //    Initialize();

        //    if (!string.IsNullOrEmpty(base64JsonString))
        //    {
        //        string decodedString = Encoding.UTF8.GetString(Convert.FromBase64String(base64JsonString));
        //        Dictionary<string, object> filterObject = JsonSerializer.Deserialize<Dictionary<string, Object>>(decodedString);

        //        this.DeviceID = GetValueFromJson<string>(filterObject, "MeterId", this.DeviceID);
        //        this.TotalRecords = GetValueFromJson<int?>(filterObject, "TotalRecords", this.TotalRecords);
        //        this.Start = GetValueFromJson<int>(filterObject, "Start", this.Start);
        //        this.End = GetValueFromJson<int>(filterObject, "End", this.End);

        //        if (filterObject?.Count > 0 && filterObject.ContainsKey("AdditionalFilters"))
        //        {
        //            this.AdditionalFilters = JsonSerializer.Deserialize<Dictionary<string, string>>(filterObject["AdditionalFilters"].ToString());
        //        }
        //    }
        //}

        //public RangeRequest(DateTime? defaultStartDate, DateTime? defaultEndDate, int? startRecordNumber, int? endRecordNumber)
        //   : base(null, defaultStartDate, defaultEndDate)
        //{
        //    Initialize();
        //    if (startRecordNumber.HasValue)
        //    {
        //        Start = startRecordNumber.Value;
        //    }

        //    if (endRecordNumber.HasValue)
        //    {
        //        End = endRecordNumber.Value;
        //    }
        //}
        //private void Initialize()
        //{
        //    Start = 0;
        //    End = 10;
        //}
        //#endregion
    }
}
