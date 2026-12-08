using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.MeterInstallation.DTOs;
using Dapper;

namespace GenusPulse.Infrastructure.Persistence.Repositories;

public class DashboardRepository(DatabaseConnectionFactory connectionFactory) : BaseRepository(connectionFactory), IDashboardRepository
{
    public async Task<object> GetMiSummaryAsync()
    {
        using var conn = CreateConnection();
        var row = await conn.QueryFirstOrDefaultAsync(
            @"
            SELECT
                COUNT(*) AS total_installations,
                COUNT(*) FILTER (WHERE lifecycle_stage = 'inventory') AS inventory_count,
                COUNT(*) FILTER (WHERE lifecycle_stage = 'installed') AS installed_count,
                COUNT(*) FILTER (WHERE lifecycle_stage = 'replaced') AS replaced_count,
                COUNT(*) FILTER (WHERE overall_sync_status = 'synced') AS synced_count,
                COUNT(*) FILTER (WHERE overall_sync_status = 'pending') AS pending_count,
                COUNT(*) FILTER (WHERE overall_sync_status = 'failed') AS failed_count
            FROM assetpulse.meter_installation");
        return row ?? new { };
    }

    public async Task<IEnumerable<MeterTrackerStatusCountDto>> GetStatusOverviewAsync()
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<MeterTrackerStatusCountDto>(
            "SELECT display_order, status_name, total_count FROM assetpulse.sp_get_dashboard_overview()");
    }
}
