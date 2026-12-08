using AssetPulse.Application.Common.Interfaces;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace AssetPulse.Infrastructure.Persistence.Repositories;

public class DashboardRepository(IConfiguration config) : BaseRepository(config), IDashboardRepository
{
    public async Task<object> GetMiSummaryAsync()
    {
        using var conn = CreateConnection();
        var row = await conn.QueryFirstOrDefaultAsync(
            "SELECT * FROM assetpulse.sp_get_dashboard()");
        return row ?? new { };
    }
}
