using Providers.AdapterFactory;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Providers.AdapterSource
{
    public class MeterInstallationSyncAdapter : IRequestAdapter
    {
        public Task<CommonParameterRequest> ConvertAsync(object input)
        {
            if (input == null)
                return Task.FromResult<CommonParameterRequest>(null);
            var source = input as OnboardingRequest;
            if (source == null)
                throw new Exception("Invalid input type for MeterInstallationSyncAdapter");

            var meterTypeCode = source.MeterType;

            var installType = meterTypeCode switch
            {
                "0" => "WC Meter",
                "1" => "WC Meter",
                "2" => "HTCT Meter",
                "3" => "LTCT Meter",
                _ => string.Empty
            };
            var result = new CommonParameterRequest
            {
                ConsumerNo = source.AccountNo,
                ConsumerName = source.ConsumerName,
                Mobile = source.MobileNumber,
                Email = source.EmailAddress,
                Address = string.Join(" $ ",
                    new[] { source.Address1, source.Address2 }
                    .Where(x => !string.IsNullOrWhiteSpace(x))),

                MeterNo = source.MeterNumber,
                // InstallType = source.MeterType,
                 InstallType = installType,
                InstallDate = DateTime.TryParse(source.MeterInstallationDate, out var dt) ? dt : (DateTime?)null,
                LoadUnit = source.LoadUnit,
                Mf = (decimal?)source.MultiplyingFactor,
                SanctionedLoad = (decimal?)source.SanctionLoad,
                TariffCategory = source.Category,
                ExternalCtRatio = decimal.TryParse(source.ExternalCTRatio, out var ct) ? ct : (decimal?)null,
                ExternalPtRatio = decimal.TryParse(source.ExternalPTRatio, out var pt) ? pt : (decimal?)null,
                ManufacturerName = source.MeterMake,
                Source = "MeterInstallation"
            };            
            return Task.FromResult(result);
        }
    }
}