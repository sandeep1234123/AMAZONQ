using DocumentFormat.OpenXml.InkML;
using DocumentFormat.OpenXml.Spreadsheet;
using Genus.IoT.Essentials.ConfigurationManagement;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Providers.Common.DTO
{
    public class DeviceInstallationDto
    {
        public short DeviceTypeId { get; set; }

        public string SerialNumber { get; set; }

        public string Imei { get; set; }

        public string Manufacturer { get; set; }

        public short DeviceStatusId { get; set; }

        public string ConsumerNo { get; set; }

        public int? OfcLhrchy { get; set; }

        public int? NetHrchy { get; set; }

        public DateTime InstallationDatetime { get; set; }

        public decimal Latitude { get; set; }

        public decimal Longitude { get; set; }

        public short InstallationTypeId { get; set; }

        public bool IsSmToSm { get; set; }

        public short InstallationStatusId { get; set; }
    }

    //[JsonConverter(typeof(JsonStringEnumConverter))]
    [JsonConverter(typeof(InstallationTypeConverter))]
    public enum InstallationType
    {
        [EnumMember(Value = "Smart NIC")]
        SmartNIC = 1,

        [EnumMember(Value = "Gateway")]
        Gateway = 2
    }

    public class DeviceInstallationRequestDto : IValidatableObject
    {
        public DateTime? Timestamp { get; set; }
        public Guid? Id { get; set; }
        [Required]
        public InstallationType InstallationType { get; set; }
        [Required]
        public DateTime InstallationDateTime { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }

        public string? OfficeHierarchy { get; set; }
        public string? NetworkHierarchy { get; set; }

        public string? GatewaySerialNumber { get; set; }
        public string? NewMeterSerialNumber { get; set; }
        public string? ConsumerNumber { get; set; }
        public string? NewNICCardIMEINo { get; set; }

        public ExtensionDto? Extension { get; set; }
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {

            if (InstallationType == InstallationType.Gateway)
            {
                if (OfficeHierarchy == null && NetworkHierarchy == null)
                {
                    yield return new ValidationResult(
                        "Location is required for Gateway installation",
                        new[] { nameof(Location) });
                }

                if (string.IsNullOrWhiteSpace(GatewaySerialNumber))
                {
                    yield return new ValidationResult(
                        "GatewaySerialNumber is required for Gateway installation",
                        new[] { "Device.GatewaySerialNumber" });
                }
            }

            if (InstallationType == InstallationType.SmartNIC)
            {
                //if (string.IsNullOrWhiteSpace(Device.ConsumerNumber))
                //    yield return new ValidationResult(
                //        "ConsumerNumber is required for SmartNIC");

                if (string.IsNullOrWhiteSpace(NewMeterSerialNumber))
                    yield return new ValidationResult(
                        "MeterSerialNumber is required for SmartNIC");

                if (string.IsNullOrWhiteSpace(NewNICCardIMEINo))
                    yield return new ValidationResult(
                        "NicCardImei is required for SmartNIC");
            }
        }
    }

    public class ExtensionDto
    {
        public string IsSMToSM { get; set; }
    }

    public class DeviceInstallationRequest
    {
        public DateTime Timestamp { get; set; }
        public Guid Id { get; set; }
        public InstallationType InstallationType { get; set; }

        [Required]
        public DateTime InstallationDateTime { get; set; }

        [Required]
        public decimal? Latitude { get; set; }

        [Required]
        public decimal? Longitude { get; set; }

        public LocationHierarchy? Location { get; set; }

        [Required]
        public DeviceDetails DeviceDetails { get; set; }

        public ExtensionDto? Extension { get; set; }
    }

    public class LocationHierarchy
    {
        public string? OfficeHierarchy { get; set; }
        public string? NetworkHierarchy { get; set; }
        public string? DiscomName { get; set; }
        public string? DiscomCode { get; set; }

        public string? ZoneName { get; set; }
        public string? ZoneCode { get; set; }

        public string? CircleName { get; set; }
        public string? CircleCode { get; set; }

        public string? DivisionName { get; set; }
        public string? DivisionCode { get; set; }

        public string? SubDivisionName { get; set; }
        public string? SubDivisionCode { get; set; }

        public string? SubstationName { get; set; }
        public string? SubstationCode { get; set; }

        public string? FeederName { get; set; }
        public string? FeederCode { get; set; }

        public string? DtName { get; set; }
        public string? DtCode { get; set; }
    }


    public class DeviceDetails
    {
        public string? ConsumerNumber { get; set; }

        public string? MeterSerialNumber { get; set; }
        public string? GatewaySerialNumber { get; set; }


        public string? NicCardImei { get; set; }

    }

    public class DeviceInstallationResponse
    {
        public bool Success { get; set; }

        public long DeviceId { get; set; }

        public Guid RequestId { get; set; }
    }
    public class InstallationTypeConverter : JsonConverter<InstallationType>
    {
        private static readonly Dictionary<string, InstallationType> _map =
            Enum.GetValues(typeof(InstallationType))
                .Cast<InstallationType>()
                .ToDictionary(
                    e => GetEnumMemberValue(e),
                    e => e,
                    StringComparer.OrdinalIgnoreCase);

        private static string GetEnumMemberValue(InstallationType value)
        {
            var member = typeof(InstallationType).GetMember(value.ToString()).First();
            var attr = member.GetCustomAttribute<EnumMemberAttribute>();

            return attr?.Value ?? value.ToString();
        }

        public override InstallationType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var value = reader.GetString();

            if (value != null && _map.TryGetValue(value, out var result))
            {
                return result;
            }

            throw new JsonException($"Unknown InstallationType: {value}");
        }

        public override void Write(Utf8JsonWriter writer, InstallationType value, JsonSerializerOptions options)
        {
            // writer.WriteStringValue(GetEnumMemberValue(value));
            // Force enum name (no EnumMember)
            writer.WriteStringValue(value.ToString());
        }
    }
}
