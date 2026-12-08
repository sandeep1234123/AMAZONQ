
using GenusPulse.Application.Common.Interfaces;
using MediatR;
using GenusPulse.SharedKernel.Exceptions;

namespace GenusPulse.Application.MeterInventory;

public sealed class MeterInventoryDetailDto
{
    public string MeterNo { get; set; } = "";
    public string? OldMeterNo { get; set; }

    public List<InventoryTableDetailDto> Tables { get; set; }
        = new();

    public bool IsSmToSm { get; set; }
    public string? ConsumerNo { get; set; }
    public string? CurrentStatus { get; set; }

    public bool CanMoveToInventory { get; set; }
    public string? RestrictionReason { get; set; }
}

public sealed class InventoryTableDetailDto
{
    public string TableName { get; set; } = "";
    public long RecordCount { get; set; }
    public string? Details { get; set; }
}

public sealed record MeterInventoryExcelRow(
    string MeterNo,
    string? OldMeterNo,
    string? ConsumerNo,
    string? CurrentStatus,
    bool IsSmToSm,
    bool CanMoveToInventory,
    string? RestrictionReason);

public sealed record MeterInventoryExcelExportRequest(
    IReadOnlyCollection<MeterInventoryExcelRow>? Rows);

public sealed record SearchMeterInventoryQuery(
    IReadOnlyCollection<string> MeterNumbers)
    : IRequest<IReadOnlyList<MeterInventoryDetailDto>>;

public sealed record ChangeMeterInventoryCommand(
    IReadOnlyCollection<string> MeterNumbers,
    string RequestedBy)
    : IRequest<MeterInventoryResultDto>;

public sealed class MeterInventoryResultDto
{
    public Guid RequestId { get; set; }
    public int TotalRequested { get; set; }
    public int TotalProcessed { get; set; }
    public int TotalSkipped { get; set; }
    public int TotalFailed { get; set; }

    public IReadOnlyList<string> ProcessedMeters { get; set; }
        = Array.Empty<string>();

    public IReadOnlyList<string> SkippedMeters { get; set; }
        = Array.Empty<string>();
}

internal static class MeterInventoryRules
{
    private const int MaxMetersPerRequest = 1000;

    public static string[] Normalize(IEnumerable<string>? meters)
    {
        var result = (meters ?? Enumerable.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (result.Length == 0)
            throw new ValidationException(
                new List<string> { "Enter at least one meter number." });

        if (result.Length > MaxMetersPerRequest)
            throw new ValidationException(
                new List<string> { $"Maximum {MaxMetersPerRequest} meters allowed per request." });

        if (result.Any(x =>
            x.Length > 50 || x.Any(char.IsControl)))
            throw new ValidationException(
                new List<string> { "Invalid meter number supplied." });

        return result;
    }
}

public sealed class SearchMeterInventoryHandler(
    IMeterInventoryRepository repository)
    : IRequestHandler<SearchMeterInventoryQuery,
        IReadOnlyList<MeterInventoryDetailDto>>
{
    public Task<IReadOnlyList<MeterInventoryDetailDto>> Handle(
        SearchMeterInventoryQuery request,
        CancellationToken cancellationToken)
    {
        var meters = MeterInventoryRules.Normalize(
            request.MeterNumbers);

        return repository.SearchAsync(meters, cancellationToken);
    }
}

public sealed class ChangeMeterInventoryHandler(
    IMeterInventoryRepository repository)
    : IRequestHandler<ChangeMeterInventoryCommand,
        MeterInventoryResultDto>
{
    public Task<MeterInventoryResultDto> Handle(
        ChangeMeterInventoryCommand request,
        CancellationToken cancellationToken)
    {
        var meters = MeterInventoryRules.Normalize(
            request.MeterNumbers);

        if (string.IsNullOrWhiteSpace(request.RequestedBy))
            throw new ValidationException(
                new List<string> { "Authenticated user is required." });

        return repository.ChangeToInventoryAsync(
            meters,
            request.RequestedBy,
            cancellationToken);
    }
}
