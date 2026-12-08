using Providers.Repository.Data.DTOs.Request;

namespace Providers.AdapterFactory;

public interface IAdapterFactory
{
    IRequestAdapter GetAdapter(string source, string serviceType);
    IRequestWFMAdapter GetWFMAdapter(string source);
    IRequestWFMAdapter GetWFMknoUpdate(string source);
}
