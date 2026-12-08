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
/// Evaluates all active mta.disconnect_rules before a DISCONNECT job is published.
///
/// Hierarchy rules (network hierarchy / office hierarchy):
///   - payload_text defines which meters ARE ALLOWED to be disconnected.
///   - A meter that MATCHES the hierarchy → ALLOWED (passes the rule).
///   - A meter that does NOT match → BLOCKED (not in the allowed scope).
///   - If no hierarchy rule has a payload_text configured → rule is SKIPPED (all meters pass).
///
/// Rules are applied in rule_priority ASC, id ASC order.
/// If no rules are active (rules.Count == 0) → open policy, all meters ALLOWED.
/// </summary>
public sealed class DisconnectPolicyProvider : IDisconnectPolicyProvider
{
    private readonly DatabaseConfig _databaseConfig;
    private readonly IDisconnectRuleRepository _ruleRepository;
    private readonly ILogger<DisconnectPolicyProvider> _logger;

    // In-invocation quota counters so multiple jobs in one batch consume quota progressively.
    private int? _totalUsage;
    private readonly Dictionary<string, int> _userUsage   = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _clientUsage = new(StringComparer.OrdinalIgnoreCase);

    public DisconnectPolicyProvider(
        DatabaseConfig databaseConfig,
        IDisconnectRuleRepository ruleRepository,
        ILogger<DisconnectPolicyProvider> logger)
    {
        _databaseConfig = databaseConfig;
        _ruleRepository = ruleRepository;
        _logger         = logger;
    }

    public Task<List<DisconnectRule>> GetActiveRulesAsync(CancellationToken cancellationToken) =>
        _ruleRepository.GetActiveRulesAsync(cancellationToken);

    
    
   
public async Task<HashSet<string>> GetHierarchyAllowedMetersAsync(
    IEnumerable<string> meterIds,
    List<DisconnectRule> rules,
    CancellationToken cancellationToken)
    {
        var allMeters = meterIds
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var eligible = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        // No meters to check.
        if (allMeters.Length == 0)
        {
            _logger.LogInformation(
                "Hierarchy: no meter IDs to check.");

            return eligible;
        }

        // Check active hierarchy rules.
        // The rules list is already expected to contain only active rules.
        var hasNetwork = rules.Any(r =>
            Normalize(r.RuleType) == "network hierarchy" &&
            !string.IsNullOrWhiteSpace(r.PayloadText));

        var hasOffice = rules.Any(r =>
            Normalize(r.RuleType) == "office hierarchy" &&
            !string.IsNullOrWhiteSpace(r.PayloadText));

        // No active hierarchy rules → all meters are eligible.
        if (!hasNetwork && !hasOffice)
        {
            _logger.LogInformation(
                "Hierarchy: no active hierarchy rules — all {Total} meters eligible",
                allMeters.Length);

            return new HashSet<string>(
                allMeters,
                StringComparer.OrdinalIgnoreCase);
        }

        await using var connection =
            new NpgsqlConnection(
                _databaseConfig.BuildMDMConnection());

        // =====================================================================
        // NETWORK HIERARCHY
        // =====================================================================
        //
        // Network Match    → Network BLOCKED → DO NOT ADD
        // Network No Match → Network ELIGIBLE → ADD
        //
        // Network is evaluated independently from Office.
        // =====================================================================

        if (hasNetwork)
        {
            const string sql = """
            SELECT DISTINCT m.meter_id::text
            FROM master.meters m
            JOIN mta.disconnect_rules r
              ON r.is_active = TRUE
             AND LOWER(TRIM(r.rule_type)) = 'network hierarchy'
             AND NULLIF(TRIM(r.payload_text), '') IS NOT NULL
            WHERE m.meter_id::text = ANY(@MeterIds)
              AND m.network_hierarchy::text ILIKE '%' || r.payload_text || '%';
            """;

            var rows = await connection.QueryAsync<string>(
                new CommandDefinition(
                    sql,
                    new { MeterIds = allMeters },
                    cancellationToken: cancellationToken));

            var networkMatched = new HashSet<string>(
                rows,
                StringComparer.OrdinalIgnoreCase);

            // Add ONLY Network-eligible meters.
            foreach (var meterId in allMeters)
            {
                if (!networkMatched.Contains(meterId))
                {
                    // Network No Match → Network Eligible → ADD
                    eligible.Add(meterId);

                    _logger.LogDebug(
                        "Hierarchy Network: Meter {MeterId} → ELIGIBLE",
                        meterId);
                }
                else
                {
                    // Network Match → Network Blocked → DO NOT ADD
                    _logger.LogDebug(
                        "Hierarchy Network: Meter {MeterId} → BLOCKED",
                        meterId);
                }
            }

            _logger.LogInformation(
                "Network hierarchy: {Blocked}/{Total} meters BLOCKED, {Eligible}/{Total} meters ELIGIBLE",
                networkMatched.Count,
                allMeters.Length,
                allMeters.Length - networkMatched.Count,
                allMeters.Length);
        }
        else
        {
            // No Network rule → every meter is Network Eligible.
            foreach (var meterId in allMeters)
            {
                eligible.Add(meterId);
            }

            _logger.LogInformation(
                "Network hierarchy: no active rule — all {Total} meters are Network eligible",
                allMeters.Length);
        }

        // =====================================================================
        // OFFICE HIERARCHY
        // =====================================================================
        //
        // Office Match    → Office BLOCKED → DO NOT ADD
        // Office No Match → Office ELIGIBLE → ADD
        //
        // Office is evaluated independently from Network.
        // =====================================================================

        if (hasOffice)
        {
            const string sql = """
            SELECT DISTINCT m.meter_id::text
            FROM master.meters m
            JOIN mta.disconnect_rules r
              ON r.is_active = TRUE
             AND LOWER(TRIM(r.rule_type)) = 'office hierarchy'
             AND NULLIF(TRIM(r.payload_text), '') IS NOT NULL
            WHERE m.meter_id::text = ANY(@MeterIds)
              AND m.official_hierarchy::text ILIKE '%' || r.payload_text || '%';
            """;

            var rows = await connection.QueryAsync<string>(
                new CommandDefinition(
                    sql,
                    new { MeterIds = allMeters },
                    cancellationToken: cancellationToken));

            var officeMatched = new HashSet<string>(
                rows,
                StringComparer.OrdinalIgnoreCase);

            // Add ONLY Office-eligible meters.
            foreach (var meterId in allMeters)
            {
                if (!officeMatched.Contains(meterId))
                {
                    // Office No Match → Office Eligible → ADD
                    eligible.Add(meterId);

                    _logger.LogDebug(
                        "Hierarchy Office: Meter {MeterId} → ELIGIBLE",
                        meterId);
                }
                else
                {
                    // Office Match → Office Blocked → DO NOT ADD
                    _logger.LogDebug(
                        "Hierarchy Office: Meter {MeterId} → BLOCKED",
                        meterId);
                }
            }

            _logger.LogInformation(
                "Office hierarchy: {Blocked}/{Total} meters BLOCKED, {Eligible}/{Total} meters ELIGIBLE",
                officeMatched.Count,
                allMeters.Length,
                allMeters.Length - officeMatched.Count,
                allMeters.Length);
        }
        else
        {
            // No Office rule → every meter is Office Eligible.
            foreach (var meterId in allMeters)
            {
                eligible.Add(meterId);
            }

            _logger.LogInformation(
                "Office hierarchy: no active rule — all {Total} meters are Office eligible",
                allMeters.Length);
        }

        // IMPORTANT:
        // Network and Office were evaluated independently above.
        //
        // There is intentionally NO:
        //     networkBlocked && officeBlocked
        //     networkBlocked || officeBlocked
        //     inNetwork && inOffice
        //
        // The HashSet contains meters that were eligible in either
        // independent hierarchy check.

        _logger.LogInformation(
            "Hierarchy filter: {Eligible}/{Total} unique meters eligible",
            eligible.Count,
            allMeters.Length);

        return eligible;
    }


    
    public async Task<DisconnectPolicyResult> EvaluateAsync(
        PendingRCDCJobModel job,
        CancellationToken cancellationToken)
    {
        var rules = await GetActiveRulesAsync(cancellationToken);
        return await EvaluateAsync(job, rules, cancellationToken);
    }

    // ── Overload 2: uses pre-loaded rules, hierarchy already pre-filtered ─────
    // Hierarchy rules are NOT re-evaluated here — they are handled in bulk
    // by GetHierarchyAllowedMetersAsync before this loop runs.
    // This method only evaluates: window, weekend, holiday, quota rules.
    public async Task<DisconnectPolicyResult> EvaluateAsync(
        PendingRCDCJobModel job,
        List<DisconnectRule> rules,
        CancellationToken cancellationToken)
    {
        if (rules.Count == 0)
        {
            _logger.LogInformation(
                "Policy OPEN (no active rules). RecordId={Id}, Meter={Meter} → ALLOWED",
                job.id, job.meterid);
            return DisconnectPolicyResult.Allowed(rules);
        }

        _logger.LogInformation(
            "Scanning {Count} rule(s) for RecordId={Id}, Meter={Meter}",
            rules.Count, job.id, job.meterid);

        var now = DateTime.Now;
        var activeWeekdayRules = rules.Where(r => Normalize(r.RuleType) == "weekday").ToList();
        if (activeWeekdayRules.Count > 0 && !activeWeekdayRules.Any(r => ParseDay(r.PayloadText) == now.DayOfWeek))
            return Reject($"Today ({now.DayOfWeek}) is not an allowed disconnect weekday.", rules);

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

                // ── Rule 2: weekday ──────────────────────────────────────────
                case "weekday":
                    // Weekday entries form an allow-list; the aggregate check above
                    // ensures at least one configured weekday matches. Do not return
                    // early here because later rules must still be evaluated.
                    break;

                // ── Rule 3: holiday ──────────────────────────────────────────
                case "holiday":
                    if (TryGetHolidayDate(rule, out var holiday) && now.Date == holiday)
                    {
                        var reason = $"Holiday rule blocked on '{holiday:yyyy-MM-dd}'.";
                        _logger.LogInformation(
                            "Rule [{Priority}] holiday → BLOCKED. RecordId={Id}, Meter={Meter}, {Reason}",
                            rule.RulePriority, job.id, job.meterid, reason);
                        return Reject(reason, rules);
                    }
                    _logger.LogInformation(
                        "Rule [{Priority}] holiday → PASSED. RecordId={Id}, Meter={Meter}",
                        rule.RulePriority, job.id, job.meterid);
                    break;

                // ── Rules 4 & 5: hierarchy — already handled in bulk before this loop ──
                case "network hierarchy":
                case "office hierarchy":
                    // Pre-filtered by GetHierarchyAllowedMetersAsync in RcDcJobManager.
                    // If this meter reached EvaluateAsync it already passed hierarchy.
                    _logger.LogInformation(
                        "Rule [{Priority}] {Type} → PASSED (pre-filtered). RecordId={Id}, Meter={Meter}",
                        rule.RulePriority, rule.RuleType, job.id, job.meterid);
                    break;

                // ── Rule 6: total limit/day ──────────────────────────────────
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
        var text    = rule.PayloadText?.Trim();
        var formats = new[] { "yyyy-MM-dd", "dd-MM-yyyy", "MM-dd-yyyy" };
        if (DateTime.TryParseExact(text, formats,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        { date = parsed.Date; return true; }
        date = default;
        return false;
    }

    private static string Normalize(string? value) =>
        (value ?? string.Empty).Trim().ToLowerInvariant();

    private static DisconnectPolicyResult Allow(string reason, List<DisconnectRule> rules) =>
        DisconnectPolicyResult.Allowed(rules);

    private static DisconnectPolicyResult Reject(string reason, List<DisconnectRule> rules) =>
        DisconnectPolicyResult.Rejected(reason, rules);
}
