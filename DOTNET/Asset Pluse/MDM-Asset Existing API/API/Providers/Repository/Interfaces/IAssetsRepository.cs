using Providers.Common.Data;
using System.Data;

namespace Providers.Repository.Interfaces
{
    public interface IAssetsRepository
    {
        BooleanResponse SaveAssetsData(string query, DataTable parameters);
    }
}