using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.AdapterFactory;
//GENERIC BASE ADAPTER (CORE FIX)
public abstract class RequestAdapterBase<TSource> : IRequestAdapter
{
    public async Task<CommonParameterRequest> ConvertAsync(object request)
    {
        if (request is not TSource typedRequest)
            throw new ArgumentException(
                $"Invalid request type. Expected {typeof(TSource).Name}");

        return await ConvertAsync(typedRequest);
    }

    protected abstract Task<CommonParameterRequest> ConvertAsync(TSource request);
}