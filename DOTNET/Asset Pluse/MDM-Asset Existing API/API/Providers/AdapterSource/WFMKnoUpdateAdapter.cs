using Providers.AdapterFactory;
using Providers.Repository.Data.Model;
using System.Threading.Tasks;

namespace Providers.AdapterSource
{
    public class WFMKnoUpdateAdapter : IRequestAdapter
    {
        public Task<CommonParameterRequest> ConvertAsync(object input)
        {
            // You can later map actual WFM fields here

            var result = new CommonParameterRequest
            {
                ConsumerNo = "",
                MeterNo = "",   /// new meternumber
                applicationID="",
                
                Source = "WFM"
            };

            return Task.FromResult(result);
        }
    }
}