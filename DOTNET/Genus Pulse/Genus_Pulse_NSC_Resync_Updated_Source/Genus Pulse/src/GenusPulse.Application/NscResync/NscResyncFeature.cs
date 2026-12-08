using GenusPulse.Application.Common.Interfaces;
using MediatR;
using GenusPulse.SharedKernel.Exceptions;

namespace GenusPulse.Application.NscResync;

public sealed class NscResyncRowDto
{
    public string ApplicationId { get; set; } = string.Empty;
    public bool SyncRequired { get; set; }
    public string? SyncRemarks { get; set; }
    public DateTime? SyncDate { get; set; }
    public int SyncAttemptCount { get; set; }
}

public sealed record SearchNscApplicationsQuery(IReadOnlyCollection<string> ApplicationIds)
    : IRequest<IReadOnlyList<NscResyncRowDto>>;

public sealed record RepushNscApplicationsCommand(IReadOnlyCollection<string> ApplicationIds, string RequestedBy)
    : IRequest<NscRepushResultDto>;

public sealed class NscRepushResultDto
{
    public int TotalRequested { get; set; }
    public int TotalUpdated { get; set; }
    public IReadOnlyList<string> UpdatedApplicationIds { get; set; } = Array.Empty<string>();
}

internal static class NscApplicationIdRules
{

    public static string[] NormalizeAndValidate(IEnumerable<string> ids)
    {
        var normalized = (ids ?? Enumerable.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (normalized.Length == 0)
            throw new ValidationException(new List<string>
        {
            "At least one application ID is required."
        });

        if (normalized.Length > 200)
            throw new ValidationException(new List<string>
        {
            "A maximum of 200 application IDs is allowed per request."
        });

        var invalid = normalized
            .Where(x => x.Length > 30 ||
                        x.Any(char.IsControl))
            .ToArray();

        if (invalid.Length > 0)
            throw new ValidationException(new List<string>
        {
            $"Invalid application ID(s): {string.Join(", ", invalid)}. Maximum 30 characters allowed."
        });

        return normalized;
    }

}

public sealed class SearchNscApplicationsHandler(INscResyncRepository repository)
    : IRequestHandler<SearchNscApplicationsQuery, IReadOnlyList<NscResyncRowDto>>
{
    public Task<IReadOnlyList<NscResyncRowDto>> Handle(SearchNscApplicationsQuery request, CancellationToken cancellationToken)
    {
        var ids = NscApplicationIdRules.NormalizeAndValidate(request.ApplicationIds);
        return repository.SearchAsync(ids, cancellationToken);
    }
}

public sealed class RepushNscApplicationsHandler(INscResyncRepository repository)
    : IRequestHandler<RepushNscApplicationsCommand, NscRepushResultDto>
{
    public Task<NscRepushResultDto> Handle(RepushNscApplicationsCommand request, CancellationToken cancellationToken)
    {
        var ids = NscApplicationIdRules.NormalizeAndValidate(request.ApplicationIds);
        return repository.RepushAsync(ids, request.RequestedBy, cancellationToken);
    }
}
