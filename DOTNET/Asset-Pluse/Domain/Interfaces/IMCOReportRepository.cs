using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Domain.Entities; 

namespace Domain.Interfaces
{
    public interface IMCOReportRepository
    {
            Task<List<MCOReport>> GetAllAsync(DateOnly fromDate,DateOnly toDate,CancellationToken cancellationToken);
    }
}
