using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Genus.IoT.Essentials.DataStructures
{
    public class ReportFilter
    {
        #region For Asset Management
        public Dictionary<string, string> Search { get; set; }
        public Dictionary<string, Object> Filters { get; set; }

        public ReportFilter(Dictionary<string, string> search = null,
            Dictionary<string, Object> filters = null)
        {
            Search = search;
            Filters = filters;
        }
        #endregion

        #region For HES
        //public Range<DateTime> Range { get; set; }
        //public ReportFilter(DateTime? defaultStartDate = null, DateTime? defaultEndDate = null)
        //{
        //    Range = new Range<DateTime>();
        //    Range.End = defaultEndDate.HasValue ? defaultEndDate.Value : DateTime.Now.AddDays(1).Date.AddSeconds(-1);
        //    Range.Start = defaultStartDate.HasValue ? defaultStartDate.Value : Range.End.Date.AddDays(-7);
        //}
        //public ReportFilter(string base64JsonString, DateTime? defaultStartDate = null, DateTime? defaultEndDate = null)
        //    : this(defaultStartDate, defaultEndDate)
        //{
        //    if (!string.IsNullOrEmpty(base64JsonString))
        //    {
        //        string decodedString = Encoding.UTF8.GetString(Convert.FromBase64String(base64JsonString));
        //        Dictionary<string, object> filterObject = JsonSerializer.Deserialize<Dictionary<string, Object>>(decodedString);

        //        this.Range.Start = GetValueFromJson<DateTime>(filterObject, "FromDate", this.Range.Start).ToLocalTime();
        //        this.Range.End = GetValueFromJson<DateTime>(filterObject, "ToDate", this.Range.End).ToLocalTime();

        //        this.Range.Start = this.Range.Start.Date;
        //        this.Range.End = this.Range.End.Date.AddDays(1).AddSeconds(-1);
        //    }
        //}
        //protected T GetValueFromJsonOld<T>(Dictionary<string, Object> model, string attributeName, T defaultValue)
        //{
        //    T returnValue = defaultValue;

        //    if (model != null && model.ContainsKey(attributeName))
        //    {
        //        returnValue = (T)Convert.ChangeType(model[attributeName], typeof(T));
        //    }

        //    return returnValue;
        //}

        //public TType GetValueFromJson<TType>(Dictionary<string, Object> model, string name, TType defaultValue)
        //{
        //    TType returnValue = defaultValue;

        //    if (model?.Count > 0 && model.ContainsKey(name))
        //    {
        //        object modelValue = model[name];
        //        if (modelValue is not null)
        //        {
        //            JsonValueKind jsonValueKind = ((JsonElement)model[name]).ValueKind;

        //            switch (jsonValueKind)
        //            {
        //                case JsonValueKind.Array:
        //                    {
        //                        returnValue = System.Text.Json.JsonSerializer.Deserialize<TType>(
        //                            model[name].ToString());
        //                        break;
        //                    }

        //                default:
        //                    {
        //                        Type targetType = typeof(TType);
        //                        targetType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        //                        returnValue = (TType)System.Convert.ChangeType(model[name].ToString(),
        //                            (targetType));

        //                        break;
        //                    }
        //            }

        //        }
        //    }
        //    return returnValue;
        //}
        #endregion
    }
}

