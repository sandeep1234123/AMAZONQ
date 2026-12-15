namespace GenusPulse.Application.Common.Interfaces;

public sealed record BulkUpdateMatchTypeResponse(
    string Id,
    string Label);

public sealed record BulkUpdateTypeResponse(
    string Id,
    string Label,
    string Description,
    IReadOnlyList<BulkUpdateMatchTypeResponse> MatchTypes);

public sealed record BulkUpdateBatchResponse(
    Guid BatchId,
    string FileName,
    string UpdateTypeId,
    string Status,
    IReadOnlyList<string> TargetProfiles,
    int BatchSize,
    long TotalRecords,
    long SuccessRecords,
    long FailedRecords,
    long DuplicateRecords,
    long PendingRecords,
    long CurrentBatch,
    long TotalBatches,
    DateTimeOffset UploadedAtUtc,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    long? ProcessingTimeMs,
    string? LastError);

public sealed record BulkUpdateAuditResponse(
    long Id,
    Guid BatchId,
    string ProfileId,
    long RowNumber,
    string UpdateTypeId,
    string FileName,
    string MatchValue,
    string? OldValue,
    string NewValue,
    string Status,
    DateTimeOffset ProcessDate,
    string Actor,
    string Remarks,
    string? ErrorMessage);

public sealed record BulkUpdatePageResponse<T>(
    IReadOnlyList<T> Items,
    long TotalCount,
    int Page,
    int PageSize);

public interface IBulkUpdateRepository
{
    Task<IReadOnlyList<BulkUpdateTypeResponse>> GetTypesAsync(
        CancellationToken cancellationToken);

    Task<BulkUpdateBatchResponse> UploadAsync(
        Stream fileStream,
        string fileName,
        string updateTypeId,
        string? matchType,
        IReadOnlyCollection<string> targetProfiles,
        int batchSize,
        long? uploadedByUserId,
        string uploadedBy,
        CancellationToken cancellationToken);

    Task<BulkUpdateBatchResponse?> ValidateAsync(
        Guid batchId,
        CancellationToken cancellationToken);

    Task<BulkUpdateBatchResponse?> ExecuteAsync(
        Guid batchId,
        string actor,
        CancellationToken cancellationToken);

    Task<BulkUpdateBatchResponse?> GetStatusAsync(
        Guid batchId,
        CancellationToken cancellationToken);

    Task<BulkUpdatePageResponse<BulkUpdateAuditResponse>> GetAuditAsync(
        Guid? batchId,
        string? profileId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<byte[]> GetTemplateAsync(
        CancellationToken cancellationToken);

    Task<byte[]> ExportReportAsync(
        Guid batchId,
        string reportType,
        string format,
        CancellationToken cancellationToken);

    Task<BulkUpdateBatchResponse?> RollbackAsync(
        Guid batchId,
        string actor,
        CancellationToken cancellationToken);
}
