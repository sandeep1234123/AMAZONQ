using System;
using System.Data;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Web
{
    public class CustomDataTableConverter : JsonConverter<DataTable>
    {
        public CustomDataTableConverter()
        {
        }
        public override void Write(Utf8JsonWriter writer, DataTable data, JsonSerializerOptions options)
        {
            Newtonsoft.Json.JsonSerializerSettings settings = new Newtonsoft.Json.JsonSerializerSettings();
            settings.Formatting = Newtonsoft.Json.Formatting.None;

            object dateTimeFormat = data.ExtendedProperties["fullDateTimeFormat"];
            if(dateTimeFormat is not null)
            {
                settings.DateFormatString = dateTimeFormat.ToString();
            }
            writer.WriteRawValue(Newtonsoft.Json.JsonConvert.SerializeObject(data, settings));
        }
      
        public override DataTable Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            throw new NotImplementedException("Class: CustomDataTableConverter, Method: Read - not implemented");
        }
    }
}