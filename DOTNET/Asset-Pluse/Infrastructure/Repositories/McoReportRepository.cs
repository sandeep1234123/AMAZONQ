using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastructure.Repositories
{
    public class McoReportRepository: IMCOReportRepository
    {
        private readonly AppDbContext _db;
        public McoReportRepository(AppDbContext db) => _db = db;
        public async Task<List<MCOReport>> GetAllAsync(
     DateOnly fromDate,
     DateOnly toDate,
     CancellationToken cancellationToken)
        {
            return await _db.Set<MCOReport>()
                .FromSqlInterpolated($@"
            SELECT
                phase_type AS ""PhaseType"",
                installation_type AS ""InstallationType"",
                total_mi AS ""TotalMi"",
                mco_sent AS ""McoSent"",
                mco_received AS ""McoReceived""
            FROM public.get_mco_dashboard_plus({fromDate}, {toDate})")
                .ToListAsync(cancellationToken);
        }
    }
}
