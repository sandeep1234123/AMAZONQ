using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class OnboardingRequestAck
    {
        public string ResultCodeDescription { get; set; }
        public string UtilityCode { get; set; }
    }
    public class OnboardingResponse
    {
        public List<OnboardingRequestAck> OnboardingRequestAck { get; set; }
    }
    public class OnboardingRequestPayload
    {
        public string TransactionId { get; set; }
        public List<OnboardingRequest> OnboardingRequest { get; set; }
    }

    public class OnboardingRequest
    {
        // Mandatory - Long
        public long RequestID { get; set; }

        // Mandatory - String
        public string UtilityCode { get; set; }

        // Mandatory - String
        public string AccountNo { get; set; }

        // Mandatory - Enum (as string)
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string ServiceType { get; set; }

        // Conditional - Enum as string
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? MeterReplacmentType { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? ReplacementReason { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? ReplacementInitiatedBy { get; set; }

        // Mandatory
        public long DivisionID { get; set; }
        public int SubDivisionID { get; set; }
        public long SectionID { get; set; }
        public string FeederCode { get; set; }
        public string DTCode { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string AreaType { get; set; }
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? MRUNumber { get; set; }

      
        public string? EffectiveFromDate { get; set; }
        public string ConsumerName { get; set; }
        public string? Address1 { get; set; }
        public string? Address2 { get; set; }
        public string MobileNumber { get; set; }
        public string? EmailAddress { get; set; }
        public string Category { get; set; }
        public string CategoryCode { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? SupplyVoltage { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string PhaseType { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string LoadUnit { get; set; }

        public float ContractDemand { get; set; }
        public float SanctionLoad { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string AccountStatus { get; set; }

        public string ConsumerType { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string PrivilegeGroup { get; set; }

        public string GovtConsumerFlag { get; set; }
        public float? Latitude { get; set; }
        public float? Longitude { get; set; }
        public string PostalAddress { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string NetMetering { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string TOD { get; set; }

        public string MeterNumber { get; set; }
        public string MeterMake { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string MeterType { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string MeterPhase { get; set; }
       
        public string? MeterInstallationDate { get; set; }
        public float MultiplyingFactor { get; set; }
        public string MeterBodySealNo { get; set; }
        public string? MeterBoxSealNo { get; set; }
        public string MeterTerminalSealNo { get; set; }
        public string? MeterCommunicationSealNo { get; set; }
        public int MeterRecycleUnit { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string OldMeterInstalled { get; set; }

        public string? OldMeterNumber { get; set; }
        public string? OldMeterMake { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? OldMeterPhase { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? OldMeterReadNote { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? ExternalCTRatio { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? ExternalPTRatio { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? MeterCTRatio { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? MeterPTRatio { get; set; }

        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? ConnectionType { get; set; }

        public string? MeterReadingDate { get; set; }
        public double? TotalImportkwh { get; set; }

        public double? ImportkwhTOD1 { get; set; }
        public double? ImportkwhTOD2 { get; set; }
        public double? ImportkwhTOD3 { get; set; }
        public double? ImportkwhTOD4 { get; set; }

        public double? TotalExportkwh { get; set; }
        public double? ExportkwhTOD1 { get; set; }
        public double? ExportkwhTOD2 { get; set; }
        public double? ExportkwhTOD3 { get; set; }
        public double? ExportkwhTOD4 { get; set; }

        public double? TotalImportkvah { get; set; }

        public double? ImportkvahTOD1 { get; set; }
        public double? ImportkvahTOD2 { get; set; }
        public double? ImportkvahTOD3 { get; set; }
        public double? ImportkvahTOD4 { get; set; }

        public double? TotalExportkvah { get; set; }
        public double? ExportkvahTOD1 { get; set; }
        public double? ExportkvahTOD2 { get; set; }
        public double? ExportkvahTOD3 { get; set; }
        public double? ExportkvahTOD4 { get; set; }

        public double? TotalImportkva { get; set; }
        public double? TotalImportkw { get; set; }

        public double? OldTotalImportkwh { get; set; }
        public double? OldImportkwhTOD1 { get; set; }
        public double? OldImportkwhTOD2 { get; set; }
        public double? OldImportkwhTOD3 { get; set; }
        public double? OldImportkwhTOD4 { get; set; }
        public double? OldTotalExportkwh { get; set; }
        public double? OldExportkwhTOD1 { get; set; }
        public double? OldExportkwhTOD2 { get; set; }
        public double? OldExportkwhTOD3 { get; set; }
        public double? OldExportkwhTOD4 { get; set; }
        public double? OldTotalImportkvah { get; set; }
        public double? OldImportkvahTOD1 { get; set; }
        public double? OldImportkvahTOD2 { get; set; }
        public double? OldImportkvahTOD3 { get; set; }
        public double? OldImportkvahTOD4 { get; set; }
        public double? OldTotalExportkvah { get; set; }
        public double? OldExportkvahTOD1 { get; set; }
        public double? OldExportkvahTOD2 { get; set; }
        public double? OldExportkvahTOD3 { get; set; }
        public double? OldExportkvahTOD4 { get; set; }
        public double? OldTotalImportkva { get; set; }
        public double? OldTotalImportkw { get; set; }

        public string ED { get; set; }

        public string? Source { get; set; }
    }

    public class AttributeChangePayload
    {
        public List<AttributeChangeRequest> AttributeChangeRequest { get; set; } = new();
    }

    public class AttributeChangeRequest
    {
        public long RequestID { get; set; }
        public string? accountNo { get; set; }
        public string? UtilityCode { get; set; } = string.Empty;
        public string attributeType { get; set; }
        public string? effectiveDate { get; set; }
        public Double kva { get; set; }
        public Double kvah { get; set; }
        public Double kwh { get; set; }
        public Double md_kw { get; set; }
        public string meterNo { get; set; }
        public string newAttributeValue { get; set; }
        public string oldAttributeValue { get; set; }
        public string newAttributeValue1 { get; set; }
        public string oldAttributeValue1 { get; set; }
        public string ExternalCTRatio { get; set; }
        public string oldExternalCTRatio { get; set; }
        public string ExternalPTRatio { get; set; }
        public string oldExternalPTRatio { get; set; }
        public string MeterCTRatio { get; set; }
        public string oldMeterCTRatio { get; set; }
        public string MeterPTRatio { get; set; }
        public string oldMeterPTRatio { get; set; }


    }

    public class FlexibleStringConverter : JsonConverter<string?>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.TokenType switch
            {
                JsonTokenType.String => reader.GetString(),
                JsonTokenType.Number => reader.GetDecimal().ToString(System.Globalization.CultureInfo.InvariantCulture),
                JsonTokenType.Null => null,
                _ => throw new JsonException($"Unexpected token {reader.TokenType} when parsing a string.")
            };
        }

        public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value);
        }
    }

    public class FlexibleIntConverter : JsonConverter<int?>
    {
        public override int? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.TokenType switch
            {
                JsonTokenType.Number => reader.GetInt32(),
                JsonTokenType.String => int.TryParse(reader.GetString(), out var value) ? value : null,
                JsonTokenType.Null => null,
                _ => throw new JsonException($"Unexpected token {reader.TokenType} when parsing int?")
            };
        }

        public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options)
        {
            if (value.HasValue)
                writer.WriteNumberValue(value.Value);
            else
                writer.WriteNullValue();
        }
    }

    public class ConsumerknoParameter
    {
        public string Kno { get; set; } = string.Empty;
        public string? ConsumerNo { get; set; }       
        public string? Source { get; set; }

        // WFM Parameter
        public string? NewMeterNumber { get; set; }
        public string? ApplicationID { get; set; }
        //public string? AccNo { get; set; }
    }
    public class ConsumerParameter
    {
        public string Kno { get; set; } = string.Empty;

        public string? ConsumerName { get; set; }
        public DateTime? Dob { get; set; }
        public string? Gender { get; set; }
        public string? Email { get; set; }
        public string? Mobile { get; set; }
        public string? Adds { get; set; }
        public string? City { get; set; }
        public string? District { get; set; }
        public string? State { get; set; }
        public string? Pincode { get; set; }
        public string? Source { get; set; }
    }

    public class MeterinstallationParameter
    {
        public string ConsumerNo { get; set; }
        public string MeterNo { get; set; }
        public string InstallType { get; set; }
        public string InstallAddress { get; set; }
        public string InstallRemark { get; set; }
        public decimal? SanctionedLoad { get; set; }
        public string TariffCategory { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string ConsumerName { get; set; }
        public decimal? ExternalCtRatio { get; set; }
        public decimal? ExternalPtRatio { get; set; }
        public decimal? CtRatio { get; set; }
        public decimal? PtRatio { get; set; }
        public decimal? Mf { get; set; }
        public string Source { get; set; }
        public string LoadUnit { get; set; }
    }

    public class MeterParameter
    {
        public string MeterNo { get; set; } = string.Empty;   
        public string? ManufacturerName { get; set; }        
        public decimal? MultiplicationFactor { get; set; }
        public string Source { get; set; }
        public string phasetype { get; set; }
        public string pymtmode { get; set; }
        public string ctwc { get; set; }
    }

    public class WfmRequest
    {
        public string? ConsumerNo { get; set; }
        public string? NewMeterNumber { get; set; }
        public string? ApplicationID { get; set; }
        public string? AccNo { get; set; }
    }

}
