using Dapper;
using Genus.MDM.ODR.Controller.Model;
using Genus.MDM.ODR.Controller.Services.Contracts;
using Genus.MDM.RCDC.Scheduler.Configs;
using Microsoft.Extensions.Logging;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.Services;

/// <summary>
/// Evaluates active disconnect rules before a DISCONNECT job is published.
///
/// Blocking semantics:
/// - A meter matching an active network hierarchy rule is BLOCKED.
/// - A meter matching an active office hierarchy rule is BLOCKED.
/// - If either hierarchy matches, the meter is blocked (OR semantics).
/// - A missing/inactive hierarchy rule does not restrict meters.
/// - Weekday rules form an allow-list: the current day must match at least one
///   active weekday rule. Holiday, time-window, quota, and blocked-client rules
///   can independently block a job.
///
/// Rules are read from the database with is_active = TRUE and evaluated in
/// rule_priority ASC, id ASC order. If there are no active rules, the policy is open.
/// </summary>
public sealed class DisconnectPolicyProvider : IDisconnectPolicyProvider
{
    private readonly DatabaseConfig _databaseConfig;
    private readonly IDisconnectRuleRepository _ruleRepository;
    private readonly ILogger<DisconnectPolicyProvider> _logger;

    // In-invocation quota counters so multiple jobs in one batch consume quota progressively.
    private int? _totalUsage;
    private readonly Dictionary<string, int> _userUsage = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _clientUsage = new(StringComparer.OrdinalIgnoreCase);

    public DisconnectPolicyProvider(
        DatabaseConfig databaseConfig,
        IDisconnectRuleRepository ruleRepository,
        ILogger<DisconnectPolicyProvider> logger)
    {
        _databaseConfig = databaseConfig;
        _ruleRepository = ruleRepository;
        _logger = logger;
    }

    public Task<List<DisconnectRule>> GetActiveRulesAsync(CancellationToken cancellationToken) =>
        _ruleRepository.GetActiveRulesAsync(cancellationToken);




    /// <summary>
    /// Returns meter IDs that are not blocked by either hierarchy rule.
    /// Option B: a match against network OR office hierarchy blocks the meter.
    /// </summary>
    public async Task<HashSet<string>> GetHierarchyAllowedMetersAsync(
        IEnumerable<string> meterIds,
        List<DisconnectRule> rules,
        CancellationToken cancellationToken)
    {
        var allMeters = meterIds
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Select(m => m.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var allowed = new HashSet<string>(allMeters, StringComparer.OrdinalIgnoreCase);
        if (allMeters.Length == 0)
        {
            _logger.LogDebug("Hierarchy filter skipped: batch contains no meter IDs.");
            return allowed;
        }

        // Be defensive: callers may pass a list that contains inactive rules.
        var activeRules = (rules ?? new List<DisconnectRule>())
            .Where(r => r.IsActive)
            .ToList();

        var networkRules = activeRules
            .Where(r => Normalize(r.RuleType) == "network hierarchy" && !string.IsNullOrWhiteSpace(r.PayloadText))
            .ToList();
        var officeRules = activeRules
            .Where(r => Normalize(r.RuleType) == "office hierarchy" && !string.IsNullOrWhiteSpace(r.PayloadText))
            .ToList();

        if (networkRules.Count == 0 && officeRules.Count == 0)
        {
            _logger.LogInformation(
                "Hierarchy filter: no active hierarchy payloads; all {MeterCount} meters pass hierarchy checks.",
                allMeters.Length);
            return allowed;
        }

        await using var connection = new NpgsqlConnection(_databaseConfig.BuildMDMConnection());
        var blockedByNetwork = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var blockedByOffice = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Matching a configured network hierarchy means the meter is blocked.
        if (networkRules.Count > 0)
        {
            const string sql = """
                SELECT DISTINCT m.meter_id::text
                FROM master.meters m
                JOIN mta.disconnect_rules r
                  ON r.is_active = TRUE
                 AND LOWER(TRIM(r.rule_type)) = 'network hierarchy'
                 AND NULLIF(TRIM(r.payload_text), '') IS NOT NULL
                WHERE m.meter_id::text = ANY(@MeterIds)
                  AND m.network_hierarchy::text ILIKE '%' || TRIM(r.payload_text) || '%';
                """;

            var rows = await connection.QueryAsync<string>(new CommandDefinition(
                sql, new { MeterIds = allMeters }, cancellationToken: cancellationToken));
            blockedByNetwork.UnionWith(rows.Where(x => !string.IsNullOrWhiteSpace(x)));
        }

        // Matching a configured office hierarchy also means the meter is blocked.
        if (officeRules.Count > 0)
        {
            const string sql = """
                SELECT DISTINCT m.meter_id::text
                FROM master.meters m
                JOIN mta.disconnect_rules r
                  ON r.is_active = TRUE
                 AND LOWER(TRIM(r.rule_type)) = 'office hierarchy'
                 AND NULLIF(TRIM(r.payload_text), '') IS NOT NULL
                WHERE m.meter_id::text = ANY(@MeterIds)
                  AND m.official_hierarchy::text ILIKE '%' || TRIM(r.payload_text) || '%';
                """;

            var rows = await connection.QueryAsync<string>(new CommandDefinition(
                sql, new { MeterIds = allMeters }, cancellationToken: cancellationToken));
            blockedByOffice.UnionWith(rows.Where(x => !string.IsNullOrWhiteSpace(x)));
        }

        // OR semantics are intentional: a match in either hierarchy blocks the meter.
        var blocked = new HashSet<string>(blockedByNetwork, StringComparer.OrdinalIgnoreCase);
        blocked.UnionWith(blockedByOffice);
        allowed.ExceptWith(blocked);

        _logger.LogInformation(
            "Hierarchy filter completed for {Total} meters: {NetworkBlocked} matched network rule(s), " +
            "{OfficeBlocked} matched office rule(s), {Blocked} unique meter(s) blocked, {Allowed} eligible.",
            allMeters.Length, blockedByNetwork.Count, blockedByOffice.Count, blocked.Count, allowed.Count);

        foreach (var meterId in blockedByNetwork.Intersect(allMeters, StringComparer.OrdinalIgnoreCase))
        {
            var alsoOfficeBlocked = blockedByOffice.Contains(meterId);
            _logger.LogInformation(
                "Disconnect blocked by network hierarchy. MeterId={MeterId}; AlsoMatchedOfficeHierarchy={AlsoOfficeBlocked}.",
                meterId, alsoOfficeBlocked);
        }

        foreach (var meterId in blockedByOffice.Except(blockedByNetwork, StringComparer.OrdinalIgnoreCase)
                     .Intersect(allMeters, StringComparer.OrdinalIgnoreCase))
        {
            _logger.LogInformation(
                "Disconnect blocked by office hierarchy. MeterId={MeterId}.", meterId);
        }

        return allowed;
    }

    public async Task<DisconnectPolicyResult> EvaluateAsync(
        PendingRCDCJobModel job,
        CancellationToken cancellationToken)
    {
        var rules = await GetActiveRulesAsync(cancellationToken);
        var activeHierarchyRules = rules.Where(r => r.IsActive &&
            (Normalize(r.RuleType) == "network hierarchy" || Normalize(r.RuleType) == "office hierarchy") &&
            !string.IsNullOrWhiteSpace(r.PayloadText)).ToList();

        // This overload can be called without the manager's bulk pre-filter, so enforce
        // hierarchy blocking here as well. The bulk overload assumes the caller pre-filtered.
        if (activeHierarchyRules.Count > 0 && !string.IsNullOrWhiteSpace(job.meterid))
        {
            var hierarchyAllowed = await GetHierarchyAllowedMetersAsync(
                new[] { job.meterid }, rules, cancellationToken);
            if (!hierarchyAllowed.Contains(job.meterid))
            {
                const string reason = "Meter matched an active network or office hierarchy block rule.";
                _logger.LogInformation(
                    "Disconnect blocked by hierarchy policy. RecordId={RecordId}, MeterId={MeterId}, RuleTypes={RuleTypes}.",
                    job.id, job.meterid,
                    string.Join(",", activeHierarchyRules.Select(r => Normalize(r.RuleType).Replace(' ', '-')).Distinct()));
                return Reject(reason, rules.Where(r => r.IsActive).ToList());
            }
        }

        return await EvaluateAsync(job, rules, cancellationToken);
    }

    // Overload 2: uses pre-loaded rules, hierarchy already pre-filtered ─────
    // Hierarchy rules are NOT re-evaluated here — they are handled in bulk
    // by GetHierarchyAllowedMetersAsync before this loop runs.
    // This method only evaluates: window, weekend, holiday, quota rules.
    public async Task<DisconnectPolicyResult> EvaluateAsync(
        PendingRCDCJobModel job,
        List<DisconnectRule> rules,
        CancellationToken cancellationToken)
    {
        rules = (rules ?? new List<DisconnectRule>()).Where(r => r.IsActive)
            .OrderBy(r => r.RulePriority).ThenBy(r => r.Id).ToList();

        if (rules.Count == 0)
        {
            _logger.LogInformation(
                "Disconnect policy allowed job because no active rules apply. RecordId={RecordId}, MeterId={MeterId}.",
                job.id, job.meterid);
            return DisconnectPolicyResult.Allowed(rules);
        }

        _logger.LogDebug(
            "Evaluating {RuleCount} active disconnect rule(s). RecordId={RecordId}, MeterId={MeterId}.",
            rules.Count, job.id, job.meterid);

        var now = DateTime.Now;

        // Multiple weekday rows (for example Monday and Tuesday) together define
        // the allowed days. Reject only when today is not present in that allow-list.
        var weekdayRules = rules.Where(r => Normalize(r.RuleType) == "weekday").ToList();
        if (weekdayRules.Count > 0)
        {
            var configuredDays = weekdayRules
                .Select(r => ParseDay(r.PayloadText))
                .Where(day => Enum.IsDefined(typeof(DayOfWeek), day))
                .Distinct()
                .ToList();

            if (configuredDays.Count == 0)
            {
                const string reason = "Active weekday rule has no valid configured weekday.";
                _logger.LogWarning(
                    "Disconnect blocked because weekday configuration is invalid. RecordId={RecordId}, MeterId={MeterId}, Payloads={Payloads}.",
                    job.id, job.meterid, string.Join(",", weekdayRules.Select(r => r.PayloadText)));
                return Reject(reason, rules);
            }

            if (!configuredDays.Contains(now.DayOfWeek))
            {
                var reason = $"Today ({now.DayOfWeek}) is not in the configured disconnect weekdays: {string.Join(", ", configuredDays)}.";
                _logger.LogInformation(
                    "Disconnect blocked by weekday allow-list. RecordId={RecordId}, MeterId={MeterId}, Today={Today}, AllowedDays={AllowedDays}.",
                    job.id, job.meterid, now.DayOfWeek, string.Join(",", configuredDays));
                return Reject(reason, rules);
            }

            _logger.LogDebug(
                "Weekday allow-list passed. RecordId={RecordId}, MeterId={MeterId}, Today={Today}.",
                job.id, job.meterid, now.DayOfWeek);
        }

        foreach (var rule in rules.OrderBy(r => r.RulePriority).ThenBy(r => r.Id))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var type = Normalize(rule.RuleType);

            switch (type)
            {
                // ── Rule 1: disconnect window ────────────────────────────────
                case "disconnect window":
                    if (!IsWithinWindow(rule.PayloadText, now.TimeOfDay))
                    {
                        var reason = $"Outside disconnect window '{rule.PayloadText}'. Now={now:HH:mm}.";
                        _logger.LogInformation(
                            "Rule [{Priority}] disconnect window → BLOCKED. RecordId={Id}, Meter={Meter}, {Reason}",
                            rule.RulePriority, job.id, job.meterid, reason);
                        return Reject(reason, rules);
                    }
                    _logger.LogInformation(
                        "Rule [{Priority}] disconnect window → PASSED. RecordId={Id}, Meter={Meter}, Window={Window}, Now={Now:HH:mm}",
                        rule.RulePriority, job.id, job.meterid, rule.PayloadText, now);
                    break;

                // ── Rule: weekday allow-list (evaluated as a group above) ────
                case "weekday":
                    // Do not return early here: all other active rules must still run.
                    _logger.LogDebug(
                        "Weekday rule passed as part of the configured allow-list. RecordId={RecordId}, MeterId={MeterId}, ConfiguredDay={ConfiguredDay}.",
                        job.id, job.meterid, rule.PayloadText);
                    break;

                // ── Rule 3: holiday ──────────────────────────────────────────
                case "holiday":
                    if (!TryGetHolidayDate(rule, out var holiday))
                    {
                        var invalidReason = $"Active holiday rule has an invalid date: '{rule.PayloadText ?? string.Empty}'.";
                        _logger.LogWarning(
                            "Disconnect blocked because holiday rule configuration is invalid. RecordId={RecordId}, MeterId={MeterId}, RuleId={RuleId}, Payload={Payload}.",
                            job.id, job.meterid, rule.Id, rule.PayloadText);
                        return Reject(invalidReason, rules);
                    }

                    if (now.Date == holiday)
                    {
                        var reason = $"Disconnect processing is blocked for configured holiday '{holiday:yyyy-MM-dd}'.";
                        _logger.LogInformation(
                            "Disconnect blocked by holiday rule. RecordId={RecordId}, MeterId={MeterId}, HolidayDate={HolidayDate}, RuleId={RuleId}.",
                            job.id, job.meterid, holiday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), rule.Id);
                        return Reject(reason, rules);
                    }

                    _logger.LogDebug(
                        "Holiday rule passed. RecordId={RecordId}, MeterId={MeterId}, ConfiguredHoliday={HolidayDate}, Today={Today}.",
                        job.id, job.meterid, holiday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                    break;

                // ── Hierarchy rules: enforced by the bulk pre-filter in the job manager ──
                // The single-job overload above also checks hierarchy before reaching here.
                case "network hierarchy":
                case "office hierarchy":
                    _logger.LogDebug(
                        "Hierarchy rule already evaluated. RecordId={RecordId}, MeterId={MeterId}, RuleType={RuleType}.",
                        job.id, job.meterid, rule.RuleType);
                    break;

                // ── Rule: blocked-client ─────────────────────────────────────
                case "blocked client":
                    if (string.IsNullOrWhiteSpace(rule.PayloadText))
                    {
                        const string invalidReason = "Active blocked-client rule has an empty client identifier.";
                        _logger.LogWarning(
                            "Blocked-client rule is invalid and the job is blocked to fail safely. RecordId={RecordId}, MeterId={MeterId}, RuleId={RuleId}.",
                            job.id, job.meterid, rule.Id);
                        return Reject(invalidReason, rules);
                    }

                    if (string.IsNullOrWhiteSpace(job.clientid))
                    {
                        var missingClientReason = $"Cannot evaluate blocked-client rule '{rule.PayloadText}': job has no client ID.";
                        _logger.LogWarning(
                            "Disconnect blocked because client ID is missing while blocked-client rule is active. RecordId={RecordId}, MeterId={MeterId}, BlockedClient={BlockedClient}.",
                            job.id, job.meterid, rule.PayloadText);
                        return Reject(missingClientReason, rules);
                    }

                    if (string.Equals(rule.PayloadText.Trim(), job.clientid.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        var blockedClientReason = $"Client '{job.clientid}' is blocked by an active disconnect rule.";
                        _logger.LogInformation(
                            "Disconnect blocked by blocked-client rule. RecordId={RecordId}, MeterId={MeterId}, ClientId={ClientId}, RuleId={RuleId}.",
                            job.id, job.meterid, job.clientid, rule.Id);
                        return Reject(blockedClientReason, rules);
                    }

                    _logger.LogDebug(
                        "Blocked-client rule passed because client does not match configured blocked client. RecordId={RecordId}, MeterId={MeterId}, ClientId={ClientId}, BlockedClient={BlockedClient}.",
                        job.id, job.meterid, job.clientid, rule.PayloadText);
                    break;

                // ── Rule: total limit/day ────────────────────────────────────
                case "total limit/day":
                    if (rule.PayloadValue <= 0)
                    {
                        var reason = "Active total daily disconnect limit is zero.";
                        _logger.LogInformation(
                            "Rule [{Priority}] total limit/day → BLOCKED. RecordId={Id}, Meter={Meter}, Limit=0",
                            rule.RulePriority, job.id, job.meterid);
                        return Reject(reason, rules);
                    }
                    _totalUsage ??= await _ruleRepository.GetTodayUsageAsync(cancellationToken);
                    if (_totalUsage.Value >= rule.PayloadValue)
                    {
                        var reason = $"Total daily disconnect limit reached ({_totalUsage}/{rule.PayloadValue}).";
                        _logger.LogInformation(
                            "Rule [{Priority}] total limit/day → BLOCKED. RecordId={Id}, Meter={Meter}, {Reason}",
                            rule.RulePriority, job.id, job.meterid, reason);
                        return Reject(reason, rules);
                    }
                    _logger.LogInformation(
                        "Rule [{Priority}] total limit/day → PASSED. RecordId={Id}, Meter={Meter}, Usage={Usage}/{Limit}",
                        rule.RulePriority, job.id, job.meterid, _totalUsage, rule.PayloadValue);
                    break;

                // ── Rule 7: total limit/day/user ─────────────────────────────
                case "total limit/day/user":
                    if (rule.PayloadValue <= 0)
                    {
                        var reason = "Active per-user daily disconnect limit is zero.";
                        _logger.LogInformation(
                            "Rule [{Priority}] total limit/day/user → BLOCKED. RecordId={Id}, Meter={Meter}, Limit=0",
                            rule.RulePriority, job.id, job.meterid);
                        return Reject(reason, rules);
                    }
                    if (string.IsNullOrWhiteSpace(job.createdby))
                    {
                        var reason = "Job has no createdby value for the active per-user limit.";
                        _logger.LogInformation(
                            "Rule [{Priority}] total limit/day/user → BLOCKED. RecordId={Id}, Meter={Meter}, no createdby",
                            rule.RulePriority, job.id, job.meterid);
                        return Reject(reason, rules);
                    }
                    if (!_userUsage.TryGetValue(job.createdby, out var userUsage))
                        _userUsage[job.createdby] = userUsage =
                            await _ruleRepository.GetTodayUserUsageAsync(job.createdby, cancellationToken);
                    if (userUsage >= rule.PayloadValue)
                    {
                        var reason = $"Daily disconnect limit reached for user '{job.createdby}'.";
                        _logger.LogInformation(
                            "Rule [{Priority}] total limit/day/user → BLOCKED. RecordId={Id}, Meter={Meter}, User={User}, Usage={Usage}/{Limit}",
                            rule.RulePriority, job.id, job.meterid, job.createdby, userUsage, rule.PayloadValue);
                        return Reject(reason, rules);
                    }
                    _logger.LogInformation(
                        "Rule [{Priority}] total limit/day/user → PASSED. RecordId={Id}, Meter={Meter}, User={User}, Usage={Usage}/{Limit}",
                        rule.RulePriority, job.id, job.meterid, job.createdby, userUsage, rule.PayloadValue);
                    break;

                // ── Rule 8: total limit/day/client ───────────────────────────
                case "total limit/day/client":
                    if (rule.PayloadValue == 0)
                    {
                        _logger.LogInformation(
                            "Rule [{Priority}] total limit/day/client → SKIPPED (unlimited). RecordId={Id}, Meter={Meter}",
                            rule.RulePriority, job.id, job.meterid);
                        break;
                    }
                    if (rule.PayloadValue < 0)
                    {
                        var reason = "Active per-client daily disconnect limit is invalid.";
                        _logger.LogInformation(
                            "Rule [{Priority}] total limit/day/client → BLOCKED. RecordId={Id}, Meter={Meter}, invalid limit",
                            rule.RulePriority, job.id, job.meterid);
                        return Reject(reason, rules);
                    }
                    if (string.IsNullOrWhiteSpace(job.clientid))
                    {
                        var reason = "Job has no clientid value for the active per-client limit.";
                        _logger.LogInformation(
                            "Rule [{Priority}] total limit/day/client → BLOCKED. RecordId={Id}, Meter={Meter}, no clientid",
                            rule.RulePriority, job.id, job.meterid);
                        return Reject(reason, rules);
                    }
                    if (!string.IsNullOrWhiteSpace(rule.PayloadText) &&
                        !string.Equals(rule.PayloadText.Trim(), job.clientid.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogInformation(
                            "Rule [{Priority}] total limit/day/client → SKIPPED (different client). RecordId={Id}, Meter={Meter}",
                            rule.RulePriority, job.id, job.meterid);
                        break;
                    }
                    if (!_clientUsage.TryGetValue(job.clientid, out var clientUsage))
                        _clientUsage[job.clientid] = clientUsage =
                            await _ruleRepository.GetTodayClientUsageAsync(job.clientid, cancellationToken);
                    if (clientUsage >= rule.PayloadValue)
                    {
                        var reason = $"Daily disconnect limit reached for client '{job.clientid}'.";
                        _logger.LogInformation(
                            "Rule [{Priority}] total limit/day/client → BLOCKED. RecordId={Id}, Meter={Meter}, Client={Client}, Usage={Usage}/{Limit}",
                            rule.RulePriority, job.id, job.meterid, job.clientid, clientUsage, rule.PayloadValue);
                        return Reject(reason, rules);
                    }
                    _logger.LogInformation(
                        "Rule [{Priority}] total limit/day/client → PASSED. RecordId={Id}, Meter={Meter}, Client={Client}, Usage={Usage}/{Limit}",
                        rule.RulePriority, job.id, job.meterid, job.clientid, clientUsage, rule.PayloadValue);
                    break;
            }
        }

        // All rules passed — consume in-memory quota for next job in this batch.
        if (rules.Any(r => Normalize(r.RuleType) == "total limit/day"))
            _totalUsage = (_totalUsage ?? 0) + 1;

        if (!string.IsNullOrWhiteSpace(job.createdby) &&
            rules.Any(r => Normalize(r.RuleType) == "total limit/day/user"))
            _userUsage[job.createdby] = _userUsage.GetValueOrDefault(job.createdby) + 1;

        if (!string.IsNullOrWhiteSpace(job.clientid) &&
            rules.Any(r => Normalize(r.RuleType) == "total limit/day/client" &&
                           r.PayloadValue > 0 &&
                           (string.IsNullOrWhiteSpace(r.PayloadText) ||
                            string.Equals(r.PayloadText.Trim(), job.clientid.Trim(),
                                StringComparison.OrdinalIgnoreCase))))
            _clientUsage[job.clientid] = _clientUsage.GetValueOrDefault(job.clientid) + 1;

        _logger.LogInformation(
            "All {Count} rule(s) PASSED. RecordId={Id}, Meter={Meter} → ELIGIBLE",
            rules.Count, job.id, job.meterid);

        return DisconnectPolicyResult.Allowed(rules);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static bool IsWithinWindow(string? value, TimeSpan now)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var parts = value.Trim().Split(value.Contains('-') ? '-' : ':');
        if (parts.Length != 2 ||
            !TryTime(parts[0], out var start) ||
            !TryTime(parts[1], out var end))
            return false;
        return start <= end ? now >= start && now <= end : now >= start || now <= end;
    }

    private static bool TryTime(string value, out TimeSpan time)
    {
        time = default;
        return DateTime.TryParseExact(value.Trim(), "HHmm",
                   CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
               && (time = parsed.TimeOfDay) >= TimeSpan.Zero;
    }

    private static DayOfWeek ParseDay(string? value) =>
        Enum.TryParse<DayOfWeek>(value?.Trim(), true, out var day) ? day : (DayOfWeek)(-1);

    private static bool TryGetHolidayDate(DisconnectRule rule, out DateTime date)
    {
        if (rule.PayloadDate.HasValue) { date = rule.PayloadDate.Value.Date; return true; }
        var text = rule.PayloadText?.Trim();
        var formats = new[] { "yyyy-MM-dd", "dd-MM-yyyy", "MM-dd-yyyy" };
        if (DateTime.TryParseExact(text, formats,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        { date = parsed.Date; return true; }
        date = default;
        return false;
    }

    private static string Normalize(string? value) =>
        (value ?? string.Empty).Trim().ToLowerInvariant()
            .Replace('-', ' ')
            .Replace('_', ' ')
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Aggregate(string.Empty, (current, part) =>
                current.Length == 0 ? part : current + " " + part);

    private static DisconnectPolicyResult Reject(string reason, List<DisconnectRule> rules) =>
        DisconnectPolicyResult.Rejected(reason, rules);
}
