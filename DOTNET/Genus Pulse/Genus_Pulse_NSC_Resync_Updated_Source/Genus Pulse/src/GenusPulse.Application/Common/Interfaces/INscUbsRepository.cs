
using GenusPulse.Application.NscUbsRepush;

public interface INscUbsRepository
{
    Task<IReadOnlyList<NscUbsRowDto>> SearchAsync(
        string[] values,
        NscUbsSearchType searchType,
        CancellationToken cancellationToken);

    Task<NscUbsRepushResultDto> RepushAsync(
        string[] values,
        NscUbsSearchType searchType,
        string requestedBy,
        CancellationToken cancellationToken);
}
