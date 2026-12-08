using System.Data;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Common.Data;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;

namespace BusinessIntelligence.Interface
{
    public interface IOnMIntegrationService : IBaseApplicationService
    { 
         
        Task<ApiResponses> ProcessPartialOnMAsync(JsonElement request, CancellationToken cancellationToken);
    }
}
