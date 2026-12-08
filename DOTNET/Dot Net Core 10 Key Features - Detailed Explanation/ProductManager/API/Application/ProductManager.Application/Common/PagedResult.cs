namespace ProductManager.Application.Common;

/// <summary>
/// Generic paged result using record type (.NET 10 feature)
/// </summary>
public record PagedResult<T>(
    IEnumerable<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
)
{
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}

/// <summary>
/// API Response wrapper using record type
/// </summary>
public record ApiResponse<T>(
    bool Success,
    T? Data = default,
    string? Message = null,
    IEnumerable<string>? Errors = null
)
{
    public static ApiResponse<T> SuccessResult(T data, string? message = null) =>
        new(true, data, message);

    public static ApiResponse<T> ErrorResult(string message, IEnumerable<string>? errors = null) =>
        new(false, default, message, errors);
}