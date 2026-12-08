using Providers.AdapterFactory;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using System;
using System.Threading.Tasks;

namespace Providers.AdapterSource
{
    public class MeterAdapter : IRequestAdapter
    {
        public Task<CommonParameterRequest> ConvertAsync(object input)
        {
            if (input == null)
                return Task.FromResult<CommonParameterRequest>(null);

            var source = input as OnboardingRequest;

            if (source == null)
                throw new Exception("Invalid input type for MeterAdapter");
            var meterTypeCode = source.MeterType;

            var installType = meterTypeCode switch
            {
                "0" => "WC",
                "1" => "WC",
                "2" => "HTCT",
                "3" => "LTCT",
                _ => string.Empty
            };
            var result = new CommonParameterRequest
            {
                MeterNo = source.MeterNumber,
                Mf = (decimal?)source.MultiplyingFactor,
                pymtmode = source.ConsumerType,
                phasetype = source.PhaseType,
                InstallType = installType,
                Source = "Meter"
            };

            return Task.FromResult(result);
        }
    }
}