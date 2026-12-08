using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IChangeLogRepository
    {
        Task<List<ChangeLog>> GetAllAsync(ChangeLogRequest request);
    }
}
