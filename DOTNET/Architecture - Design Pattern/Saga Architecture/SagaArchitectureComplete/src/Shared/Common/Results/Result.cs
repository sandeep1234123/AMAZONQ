namespace Shared.Common.Results;

/// <summary>
/// Base result class for operation outcomes
/// Provides consistent error handling across all services
/// </summary>
public class Result
{
    protected Result(bool isSuccess, string error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string Error { get; }

    public static Result Success() => new(true, string.Empty);
    public static Result Failure(string error) => new(false, error);

    public static Result<T> Success<T>(T value) => new(value, true, string.Empty);
    public static Result<T> Failure<T>(string error) => new(default, false, error);
}

/// <summary>
/// Generic result class with return value
/// </summary>
public class Result<T> : Result
{
    private readonly T? _value;

    protected internal Result(T? value, bool isSuccess, string error) : base(isSuccess, error)
    {
        _value = value;
    }

    public T Value => IsSuccess 
        ? _value! 
        : throw new InvalidOperationException("Cannot access value of failed result");

    public static implicit operator Result<T>(T value) => Success(value);
}

/// <summary>
/// Common error types for SAGA operations
/// </summary>
public static class ErrorTypes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string InsufficientInventory = "INSUFFICIENT_INVENTORY";
    public const string PaymentDeclined = "PAYMENT_DECLINED";
    public const string ServiceUnavailable = "SERVICE_UNAVAILABLE";
    public const string Timeout = "TIMEOUT";
    public const string UnknownError = "UNKNOWN_ERROR";
}