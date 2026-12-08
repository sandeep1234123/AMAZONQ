using System.Text.Json;

namespace Shared.Common.Extensions;

/// <summary>
/// Extension methods for JSON serialization
/// Used for persisting complex objects in SAGA state
/// </summary>
public static class JsonExtensions
{
    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static string ToJson<T>(this T obj) where T : class
    {
        return obj == null ? string.Empty : JsonSerializer.Serialize(obj, DefaultOptions);
    }

    public static T? FromJson<T>(this string json) where T : class
    {
        return string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<T>(json, DefaultOptions);
    }
}

/// <summary>
/// Extension methods for DateTime operations
/// </summary>
public static class DateTimeExtensions
{
    public static bool IsExpired(this DateTime dateTime)
    {
        return dateTime < DateTime.UtcNow;
    }

    public static TimeSpan TimeUntilExpiry(this DateTime dateTime)
    {
        var timeSpan = dateTime - DateTime.UtcNow;
        return timeSpan < TimeSpan.Zero ? TimeSpan.Zero : timeSpan;
    }
}

/// <summary>
/// Extension methods for Guid operations
/// </summary>
public static class GuidExtensions
{
    public static bool IsEmpty(this Guid guid)
    {
        return guid == Guid.Empty;
    }

    public static bool IsNotEmpty(this Guid guid)
    {
        return guid != Guid.Empty;
    }
}