using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IChangeLogService : IBaseApplicationService
    {
        Task<List<ChangeLog>> GetAllChangeLogsAsync(ChangeLogRequest request);
    }
}
