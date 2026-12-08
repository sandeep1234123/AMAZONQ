using Genus.IoT.Essentials.DataStructures;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Genus.IoT.Essentials.Extensions
{
    public class JsonExtensions
    {
        public static JsonSerializerOptions GetSerializerOptions()
        {
            JsonSerializerOptions serializerOptions = new JsonSerializerOptions()
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true,
            };

            //if (TenantConfiguration is not null)
            //{
            //    serializerOptions.Converters.Add(new CustomDateTimeConverter(TenantConfiguration.OrgConfig.CultureInfo.DateTimeFormats.FullDateTimePattern));
            //}

            //serializerOptions.Converters.Add(new JsonStringEnumConverter());

            return serializerOptions;
        }
        public static object GetValueFromJson(string key, object jsonObject)
        {
            object returnValue = null;

            JsonElement jsonValue = (JsonElement)jsonObject;
            JsonValueKind jsonValueKind = jsonValue.ValueKind;

            switch (jsonValueKind)
            {
                case JsonValueKind.Array:
                case JsonValueKind.Object:
                    {
                        returnValue = jsonValue;
                        break;
                    }
                case JsonValueKind.String:
                    {
                        returnValue = jsonValue.GetString();
                        break;
                    }
                case JsonValueKind.Number:
                    {
                        returnValue = jsonValue.GetInt32();
                        break;
                    }
                case JsonValueKind.True:
                case JsonValueKind.False:
                    {
                        returnValue = jsonValue.GetBoolean();
                        break;
                    }
                case JsonValueKind.Null:
                    {
                        returnValue = null;
                        break;
                    }

                case JsonValueKind.Undefined:
                default:
                    {
                        throw new NotImplementedException($"JsonValueKind: {jsonValueKind} for key :{key} not supported");
                    }
            }

            return returnValue;
        }
        public static string GetJsonProperty(string json, string propertyName)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;

            try
            {
                using var doc = JsonDocument.Parse(json);

                return doc.RootElement.TryGetProperty(propertyName, out var prop) &&
                       prop.ValueKind == JsonValueKind.String
                    ? prop.GetString()
                    : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

    }
}
