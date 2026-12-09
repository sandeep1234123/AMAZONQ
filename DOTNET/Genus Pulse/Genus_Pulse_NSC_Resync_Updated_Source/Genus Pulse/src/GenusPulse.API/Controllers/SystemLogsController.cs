using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/system-logs")]
[Authorize(Policy = "logs:read")]
public sealed class SystemLogsController(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<SystemLogsController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] string? search,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = configuration["Observability:Loki:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return Ok(new
            {
                data = new
                {
                    configured = false,
                    message = "Centralized logs are not configured. Set Observability:Loki:BaseUrl on the API server.",
                    items = Array.Empty<LokiLogEntry>()
                }
            });
        }

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var lokiUri) ||
            lokiUri.Scheme is not ("http" or "https"))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "The configured Loki URL is invalid."
            });

        if (limit is < 1 or > 500)
            return BadRequest(new { message = "Log limit must be between 1 and 500." });

        var end = toUtc?.ToUniversalTime() ?? DateTime.UtcNow;
        var start = fromUtc?.ToUniversalTime() ?? end.AddHours(-24);
        if (start >= end || end - start > TimeSpan.FromDays(7))
            return BadRequest(new { message = "Choose a valid time range of no more than seven days." });

        var selector = "{}";
        if (!string.IsNullOrWhiteSpace(search))
        {
            var safeSearch = search.Trim().Replace("\\", "\\\\").Replace("\"", "\\\"")
                .Replace("\r", " ").Replace("\n", " ");
            selector += $" |= \"{safeSearch}\"";
        }

        var query = new Dictionary<string, string>
        {
            ["query"] = selector,
            ["start"] = ToUnixNanoseconds(start),
            ["end"] = ToUnixNanoseconds(end),
            ["limit"] = limit.ToString(CultureInfo.InvariantCulture),
            ["direction"] = "backward"
        };
        var queryString = string.Join("&", query.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        var endpoint = new Uri(
            lokiUri.ToString().TrimEnd('/') + "/loki/api/v1/query_range?" + queryString);
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        var apiToken = configuration["Observability:Loki:ApiToken"];
        if (!string.IsNullOrWhiteSpace(apiToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiToken);
        var tenantId = configuration["Observability:Loki:TenantId"];
        if (!string.IsNullOrWhiteSpace(tenantId))
            request.Headers.TryAddWithoutValidation("X-Scope-OrgID", tenantId);

        try
        {
            using var response = await httpClientFactory.CreateClient("loki")
                .SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Loki returned HTTP status {StatusCode}.", (int)response.StatusCode);
                return StatusCode(StatusCodes.Status502BadGateway, new
                {
                    message = "The centralized log service could not complete the query."
                });
            }

            await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
            var entries = ParseEntries(document.RootElement);
            return Ok(new
            {
                data = new
                {
                    configured = true,
                    message = (string?)null,
                    items = entries
                }
            });
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("The Loki log query exceeded its configured timeout.");
            return StatusCode(StatusCodes.Status504GatewayTimeout, new
            {
                message = "The centralized log service timed out."
            });
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "The Loki log query could not reach the configured service.");
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                message = "The centralized log service is unavailable."
            });
        }
        catch (JsonException exception)
        {
            logger.LogError(exception, "The Loki service returned an invalid response.");
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                message = "The centralized log service returned an invalid response."
            });
        }
    }

    private static List<LokiLogEntry> ParseEntries(JsonElement root)
    {
        var entries = new List<LokiLogEntry>();
        if (!root.TryGetProperty("data", out var data) ||
            !data.TryGetProperty("result", out var streams) ||
            streams.ValueKind != JsonValueKind.Array)
            return entries;

        foreach (var stream in streams.EnumerateArray())
        {
            var labels = stream.TryGetProperty("stream", out var labelObject)
                ? labelObject.EnumerateObject().ToDictionary(item => item.Name, item => item.Value.ToString())
                : new Dictionary<string, string>();
            if (!stream.TryGetProperty("values", out var values) ||
                values.ValueKind != JsonValueKind.Array)
                continue;

            foreach (var value in values.EnumerateArray())
            {
                if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() < 2 ||
                    !long.TryParse(value[0].GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var timestamp))
                    continue;

                entries.Add(new LokiLogEntry(
                    DateTimeOffset.FromUnixTimeMilliseconds(timestamp / 1_000_000).UtcDateTime,
                    labels.TryGetValue("level", out var level) ? level : "—",
                    labels.TryGetValue("module", out var module)
                        ? module
                        : labels.TryGetValue("service_name", out var service) ? service : "—",
                    value[1].GetString() ?? string.Empty,
                    labels));
            }
        }

        return entries;
    }

    private static string ToUnixNanoseconds(DateTime value) =>
        checked((value.Ticks - DateTime.UnixEpoch.Ticks) * 100)
            .ToString(CultureInfo.InvariantCulture);
}

public sealed record LokiLogEntry(
    DateTime TimestampUtc,
    string Level,
    string Module,
    string Message,
    IReadOnlyDictionary<string, string> Labels);
