using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.AdapterFactory
{
    public interface IRequestWFMAdapter
    {
        Task<List<IncrementalCommonParameters>> ConvertAsync(object input);
        Task<List<UPPCLCommonParameterknoUpdate>> ConvertAsyncknoUpdate(object input);
    }
   
}
