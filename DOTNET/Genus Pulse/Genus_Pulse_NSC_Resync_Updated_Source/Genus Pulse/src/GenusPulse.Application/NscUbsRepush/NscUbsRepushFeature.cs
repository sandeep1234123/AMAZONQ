
using GenusPulse.Application.Common.Interfaces;
using MediatR;
using GenusPulse.SharedKernel.Exceptions;

namespace GenusPulse.Application.NscUbsRepush;

public enum NscUbsSearchType
{
    CONSUMER,
    METER
}

public sealed class NscUbsRowDto
{
    public string? Mtrno { get; set; }
    public string? Consumno { get; set; }
    public string? UbsSyncRemarks { get; set; }
    public bool? UbsSyncRequired { get; set; }
    public DateTime? UbsSyncDate { get; set; }
}

public sealed record SearchNscUbsQuery(
    IReadOnlyCollection<string> Values,
    NscUbsSearchType SearchType
) : IRequest<IReadOnlyList<NscUbsRowDto>>;

public sealed record RepushNscUbsCommand(
    IReadOnlyCollection<string> Values,
    NscUbsSearchType SearchType,
    string RequestedBy
) : IRequest<NscUbsRepushResultDto>;

public sealed class NscUbsRepushResultDto
{
    public Guid RequestId { get; set; }
    public int TotalRequested { get; set; }
    public int TotalFound { get; set; }
    public int TotalUpdated { get; set; }
    public IReadOnlyList<string> UpdatedMeterNumbers { get; set; }
        = Array.Empty<string>();
}

internal static class NscUbsInputRules
{
    public static string[] Normalize(
        IEnumerable<string>? values)
    {
        var result = (values ?? Enumerable.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (result.Length == 0)
            throw new ValidationException(
                new List<string> { "Enter at least one identifier." });

        if (result.Length > 200)
            throw new ValidationException(
                new List<string> { "Maximum 200 identifiers allowed." });

        if (result.Any(x =>
            x.Length > 50 ||
            x.Any(char.IsControl)))
        {
            throw new ValidationException(
                new List<string> { "Invalid identifier supplied." });
        }

        return result;
    }
}

public sealed class SearchNscUbsHandler(
    INscUbsRepository repository)
    : IRequestHandler<SearchNscUbsQuery,
        IReadOnlyList<NscUbsRowDto>>
{
    public Task<IReadOnlyList<NscUbsRowDto>> Handle(
        SearchNscUbsQuery request,
        CancellationToken cancellationToken)
    {
        var values = NscUbsInputRules.Normalize(request.Values);

        return repository.SearchAsync(
            values,
            request.SearchType,
            cancellationToken);
    }
}

public sealed class RepushNscUbsHandler(
    INscUbsRepository repository)
    : IRequestHandler<RepushNscUbsCommand,
        NscUbsRepushResultDto>
{
    public Task<NscUbsRepushResultDto> Handle(
        RepushNscUbsCommand request,
        CancellationToken cancellationToken)
    {
        var values = NscUbsInputRules.Normalize(request.Values);

        if (string.IsNullOrWhiteSpace(request.RequestedBy))
            throw new ValidationException(
                new List<string> { "Authenticated user is required." });

        return repository.RepushAsync(
            values,
            request.SearchType,
            request.RequestedBy,
            cancellationToken);
    }
}
