using AssetPulse.Application.Common.Interfaces;
using AssetPulse.Application.MeterInstallation.DTOs;
using AssetPulse.SharedKernel.Exceptions;
using AssetPulse.SharedKernel.Models;
using MediatR;

namespace AssetPulse.Application.MeterInstallation.Queries;

// ── Search ───────────────────────────────────────────────────
public record SearchMiQuery(MiSearchRequest Request) : IRequest<PagedResponse<MiRowDto>>;

public class SearchMiQueryHandler(IMeterInstallationRepository repo)
    : IRequestHandler<SearchMiQuery, PagedResponse<MiRowDto>>
{
    public async Task<PagedResponse<MiRowDto>> Handle(SearchMiQuery req, CancellationToken ct)
    {
        var r = req.Request;
        var p = new MiSearchParams(
            r.MeterNo, r.ConsumerNo, r.Search, r.InstallTypes,
            r.DateFrom, r.DateTo, r.SyncStatus,
            r.Zone, r.Circle, r.Division, r.SubDivision, r.Substation,
            r.Lifecycle, r.Page, r.PageSize);

        var (rows, total) = await repo.SearchAsync(p);

        return new PagedResponse<MiRowDto>
        {
            Items     = rows.Select(MapRow),
            TotalCount = total,
            Page      = r.Page,
            PageSize  = r.PageSize
        };
    }

    private static MiRowDto MapRow(dynamic d) => new(
        (string)d.id,
        (string)d.meter_no,
        (string)d.install_type,
        (string)d.consumer_name,
        (string)d.consumer_no,
        (string)d.dt_code,
        (string)d.dt_name,
        new HierarchyDto(
            (string)d.zone, (string)d.circle,
            (string)d.division, (string)d.sub_division, (string)d.substation),
        (DateTime)d.installed_on,
        (string)d.lifecycle_stage,
        (string)d.overall_sync_status,
        (string)d.last_event
    );
}

// ── Detail ───────────────────────────────────────────────────
public record GetMiDetailQuery(string Id) : IRequest<MiDetailDto>;

public class GetMiDetailQueryHandler(IMeterInstallationRepository repo)
    : IRequestHandler<GetMiDetailQuery, MiDetailDto>
{
    public async Task<MiDetailDto> Handle(GetMiDetailQuery req, CancellationToken ct)
    {
        dynamic d = await repo.GetDetailAsync(req.Id)
            ?? throw new NotFoundException("MeterInstallation", req.Id);

        return new MiDetailDto(
            (string)d.id, (string)d.meter_no, (string)d.install_type,
            (string)d.consumer_name, (string)d.consumer_no,
            (string)d.dt_code, (string)d.dt_name,
            new HierarchyDto(
                (string)d.zone, (string)d.circle,
                (string)d.division, (string)d.sub_division, (string)d.substation),
            (DateTime)d.installed_on,
            (string)d.lifecycle_stage, (string)d.overall_sync_status,
            (string)d.last_event,
            d.superseded_by_id as string,
            new UpdateInfoDto(
                (string)d.created_by,
                d.approved_by as string,
                (string)d.source_channel,
                (DateTime)d.created_on,
                d.last_modified_on as DateTime?
            )
        );
    }
}

// ── Sync Matrix ──────────────────────────────────────────────
public record GetSyncMatrixQuery(string Id) : IRequest<SyncMatrixDto>;

public class GetSyncMatrixQueryHandler(IMeterInstallationRepository repo)
    : IRequestHandler<GetSyncMatrixQuery, SyncMatrixDto>
{
    public async Task<SyncMatrixDto> Handle(GetSyncMatrixQuery req, CancellationToken ct)
    {
        var cells = await repo.GetSyncMatrixAsync(req.Id);
        return new SyncMatrixDto(req.Id, cells.Select(MapCell));
    }

    private static SyncCellDto MapCell(dynamic d) => new(
        (string)d.target_system, (string)d.operation, (string)d.status,
        d.failure_reason as string,
        (int)d.retry_count, (int)d.retry_limit,
        d.last_attempt as DateTime?
    );
}

// ── Payload ──────────────────────────────────────────────────
public record GetPayloadQuery(string MiId) : IRequest<IEnumerable<PayloadDto>>;

public class GetPayloadQueryHandler(ICommunicationLogRepository repo)
    : IRequestHandler<GetPayloadQuery, IEnumerable<PayloadDto>>
{
    public async Task<IEnumerable<PayloadDto>> Handle(GetPayloadQuery req, CancellationToken ct)
    {
        // Returns all rows for this MI record via sp_get_payload
        var result = await repo.GetPayloadAsync(req.MiId, string.Empty, string.Empty);
        if (result is IEnumerable<object> list)
            return list.Select(MapPayload);
        return [];
    }

    private static PayloadDto MapPayload(dynamic d) => new(
        (string)d.target_system, (string)d.operation, (string)d.status,
        d.request_payload  as string,
        d.response_payload as string,
        d.http_status      as int?,
        d.latency_ms       as double?,
        d.last_attempt     as DateTime?,
        d.failure_reason   as string,
        (int)d.retry_count, (int)d.retry_limit
    );
}

// ── Dashboard ────────────────────────────────────────────────
public record GetMiDashboardQuery : IRequest<DashboardSummaryDto>;

public class GetMiDashboardQueryHandler(IMeterInstallationRepository repo)
    : IRequestHandler<GetMiDashboardQuery, DashboardSummaryDto>
{
    public async Task<DashboardSummaryDto> Handle(GetMiDashboardQuery req, CancellationToken ct)
    {
        dynamic d = await repo.GetDashboardSummaryAsync();
        return new DashboardSummaryDto(
            (long)d.total_installations,
            (long)d.inventory_count,
            (long)d.installed_count,
            (long)d.replaced_count,
            (long)d.synced_count,
            (long)d.pending_count,
            (long)d.failed_count
        );
    }
}

// ── Hierarchy Nodes ──────────────────────────────────────────
public record GetHierarchyNodesQuery(string Level, string? ParentValue)
    : IRequest<IEnumerable<HierarchyNodeDto>>;

public class GetHierarchyNodesQueryHandler(IMeterInstallationRepository repo)
    : IRequestHandler<GetHierarchyNodesQuery, IEnumerable<HierarchyNodeDto>>
{
    public async Task<IEnumerable<HierarchyNodeDto>> Handle(GetHierarchyNodesQuery req, CancellationToken ct)
    {
        var nodes = await repo.GetHierarchyNodesAsync(req.Level, req.ParentValue);
        return nodes.Select(n => { dynamic d = n; return new HierarchyNodeDto((string)d.value, (string)d.label); });
    }
}
