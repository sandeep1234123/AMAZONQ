using Genus.IoT.Essentials.DataStructures;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;


namespace Providers.Repository.Interfaces
{
    public interface IOnMRepository
    {
        Task<object> ProcessPartialOnMAsync(JsonElement request, CancellationToken cancellationToken);
    }
}
