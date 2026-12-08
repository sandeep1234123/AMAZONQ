using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using System.Threading.Tasks;

namespace Providers.AdapterFactory;


public interface IRequestAdapter
{
    Task<CommonParameterRequest> ConvertAsync(object request);
}
