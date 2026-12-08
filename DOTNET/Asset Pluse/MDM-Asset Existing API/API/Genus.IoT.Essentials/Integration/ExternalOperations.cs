using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Integration
{
    public enum ExternalOperation
    {
        None,
        CreateMeter,
        InstallMeter,
        SMART_PREPAY,
        CONNECT,
        DISCONNECT,
        RELAY_STATUS,
        Ping,
        NAMEPLATE,
        INSTANTANEOUS,
        BLOCK_LOAD,
        DAILY_LOAD,
        BILLING,
        EVENTS,
        DEMAND_RESET,
        TARIFF_CALENDAR,
        TARIFF_CALENDAR_READ,
        RTC_RESET,
        AUTO_BILL_DAY,
        DEMAND_INTEGRATION_PERIOD,
        LOAD_SURVEY_INTEGRATION_PERIOD,
        GENERAL_SETTINGS,
        GENERAL_SETTINGS_READ
    }
    public class ExternalOperationJsonConverter : JsonConverter<ExternalOperation>
    {
        public override ExternalOperation Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            string operationValueInJson = reader.GetString();
            ExternalOperation operation = ExternalOperation.None;

            switch (operationValueInJson.ToLower())
            {
                case "nameplate":
                    {
                        operation = ExternalOperation.NAMEPLATE;
                        break;
                    }
                case "instantaneous":
                    {
                        operation = ExternalOperation.INSTANTANEOUS;
                        break;
                    }
                case "block_load":
                    {
                        operation = ExternalOperation.BLOCK_LOAD;
                        break;
                    }
                case "daily_load":
                    {
                        operation = ExternalOperation.DAILY_LOAD;
                        break;
                    }
                case "billing":
                    {
                        operation = ExternalOperation.BILLING;
                        break;
                    }
                case "events":
                    {
                        operation = ExternalOperation.EVENTS;
                        break;
                    }
                default:
                    {
                        Enum.TryParse<ExternalOperation>(operationValueInJson, true, out operation);
                        break;
                    }
            }

            return operation;
        }

        public override void Write(Utf8JsonWriter writer, ExternalOperation value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString());
        }
    }
}
