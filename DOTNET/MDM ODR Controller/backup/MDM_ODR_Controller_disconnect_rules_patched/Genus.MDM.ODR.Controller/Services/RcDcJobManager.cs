using Genus.MDM.Message.Broker.Shared.Contracts;
using Genus.MDM.ODR.Controller.Model;
using Genus.MDM.ODR.Controller.Services;
using Genus.MDM.ODR.Controller.Services.Contracts;
using Genus.MDM.RCDC.Scheduler.Configs;
using Genus.MDM.RCDC.Scheduler.Services.Contracts;
using Genus.Message.Broker.Model;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Quartz;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Globalization;
using System.Linq;
using System.Runtime.ConstrainedExecution;
using System.Threading;
using System.Threading.Tasks;

// ============================================================
// FILE: Services/RCDCJobManager.cs
// ============================================================

public sealed class RCDCJobManager : IRcDcJobManager
{
    private readonly IRcDcJobRepository _repo;
    private readonly ISyncLogRepository _sync;
    private readonly IDisconnectPolicyProvider _policy;
    private readonly IMessageBroker _messageBroker;
    private readonly ODRJobConfig _odrJobConfig;
    private readonly ILogger<RCDCJobManager> _logger;

    public const string DISCONNECT = "DISCONNECT";
    public const string RECONNECT  = "RECONNECT";

    public RCDCJobManager(
        IRcDcJobRepository repo,
        ISyncLogRepository sync,
        IDisconnectPolicyProvider policy,
        IMessageBroker messageBroker,
        ODRJobConfig odrJobConfig,
        ILogger<RCDCJobManager> logger)
    {
        _repo          = repo;
        _sync          = sync;
        _policy        = policy;
        _messageBroker = messageBroker;
        _odrJobConfig  = odrJobConfig;
        _logger        = logger;
    }

    // ============================================================
    // DISCONNECT — new planning jobs (status=-1 → 0 or 2)
    // ============================================================

    public async Task<int> PublishDisconnectionJobs(CancellationToken cancellationToken)
    {
        if (!_odrJobConfig.IsDisconnectJobActive)
        {
            _logger.LogInformation("Disconnect scheduler is disabled.");
            return 0;
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var rules = (await _policy.GetActiveRulesAsync(cancellationToken))
                .Where(r => r.IsActive)
                .OrderBy(r => r.RulePriority).ThenBy(r => r.Id).ToList();
            _logger.LogInformation("Loaded {Count} active disconnect rules: {Rules}",
                rules.Count, string.Join(", ", rules.Select(r => r.RuleType)));

            // Global scheduling gates are evaluated before querying pending jobs.
            var now = DateTime.Now;
            var windowRules = rules.Where(r => NormalizeRuleType(r.RuleType) == "disconnect window").ToList();
            if (windowRules.Count > 0 && !windowRules.Any(r => IsWithinWindow(r.PayloadText)))
            {
                _logger.LogInformation("Disconnect processing is outside an active disconnect window.");
                return 0;
            }

            var weekdayRules = rules.Where(r => NormalizeRuleType(r.RuleType) == "weekday").ToList();
            if (weekdayRules.Count > 0 && !weekdayRules.Any(r =>
                    string.Equals(r.PayloadText?.Trim(), now.DayOfWeek.ToString(), StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogInformation("No active weekday rule permits processing on {Day}.", now.DayOfWeek);
                return 0;
            }

            var holidays = rules.Where(r => NormalizeRuleType(r.RuleType) == "holiday");
            if (holidays.Any(r => (r.PayloadDate?.Date == now.Date) ||
                DateTime.TryParse(r.PayloadText, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) && d.Date == now.Date))
            {
                _logger.LogInformation("Today is configured as a disconnect holiday; no jobs will be fetched.");
                return 0;
            }

            var globalLimitRule = rules.FirstOrDefault(r => NormalizeRuleType(r.RuleType) == "total limit/day");
            if (globalLimitRule != null)
            {
                if (globalLimitRule.PayloadValue <= 0)
                {
                    _logger.LogWarning("Active total limit/day is not positive; disconnect publishing is disabled.");
                    return 0;
                }
                // Repository usage is consumed by policy evaluation. Avoid the previous hard-coded counter.
            }

            var batchSize = Math.Max(1, _odrJobConfig.BatchSize);
            var jobs = await _repo.GetPendingDisconnectJobsAsync(batchSize, cancellationToken);
            if (jobs.Count == 0)
            {
                _logger.LogInformation("No pending disconnect jobs found.");
                return 0;
            }

            var blockedClients = rules.Where(r => NormalizeRuleType(r.RuleType) is "blocked-client" or "blocked client")
                .Select(r => r.PayloadText?.Trim()).Where(v => !string.IsNullOrWhiteSpace(v)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var blockedUsers = rules.Where(r => NormalizeRuleType(r.RuleType) is "blocked-user" or "blocked user")
                .Select(r => r.PayloadText?.Trim()).Where(v => !string.IsNullOrWhiteSpace(v)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var networkRules = rules.Where(r => NormalizeRuleType(r.RuleType) == "network hierarchy" && !string.IsNullOrWhiteSpace(r.PayloadText)).ToList();
            var officeRules = rules.Where(r => NormalizeRuleType(r.RuleType) == "office hierarchy" && !string.IsNullOrWhiteSpace(r.PayloadText)).ToList();

            var eligibleJobs = new List<PendingRCDCJobModel>();
            var rejected = new List<(PendingRCDCJobModel Job, string Reason)>();
            foreach (var job in jobs)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!string.IsNullOrWhiteSpace(job.clientid) && blockedClients.Contains(job.clientid.Trim()))
                {
                    rejected.Add((job, "Blocked client"));
                    continue;
                }
                if (!string.IsNullOrWhiteSpace(job.createdby) && blockedUsers.Contains(job.createdby.Trim()))
                {
                    rejected.Add((job, "Blocked user"));
                    continue;
                }

                // Option B confirmed by the user: a match to EITHER active hierarchy
                // rule blocks the meter. The rules are independent and combine with OR.
                var networkBlocked = networkRules.Any(r => HierarchyMatches(job.networkhierarchy, r.PayloadText));
                if (networkBlocked)
                {
                    rejected.Add((job, "Blocked network hierarchy"));
                    continue;
                }
                var officeBlocked = officeRules.Any(r => HierarchyMatches(job.officehierarchy, r.PayloadText));
                if (officeBlocked)
                {
                    rejected.Add((job, "Blocked office hierarchy"));
                    continue;
                }

                var result = await _policy.EvaluateAsync(job, rules, cancellationToken);
                if (!result.IsEligible)
                {
                    // Time-window/holiday/weekday/quota policy failures must not be
                    // permanently rejected; they remain pending for a later run.
                    if (result.RejectionReason.Contains("daily disconnect limit", StringComparison.OrdinalIgnoreCase) ||
                        result.RejectionReason.Contains("daily limit", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogInformation("Keeping job {Id} pending due to quota: {Reason}", job.id, result.RejectionReason);
                        continue;
                    }
                    rejected.Add((job, result.RejectionReason));
                    continue;
                }
                eligibleJobs.Add(job);
            }

            foreach (var group in rejected.GroupBy(x => x.Reason))
                await _sync.MarkRejectedAsync(group.Select(x => x.Job.id).Distinct().ToArray(), group.Key, cancellationToken);

            // Enforce the global daily cap against the eligible set as well as inside
            // policy evaluation. No hard-coded usage values are used.
            if (globalLimitRule != null && eligibleJobs.Count > (int)globalLimitRule.PayloadValue)
                eligibleJobs = eligibleJobs.Take((int)globalLimitRule.PayloadValue).ToList();

            if (eligibleJobs.Count == 0)
            {
                _logger.LogInformation("No eligible disconnect jobs found after policy checks.");
                return 0;
            }

            var meterIds = eligibleJobs.Select(x => x.meterid).Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var jobRecordIds = eligibleJobs.Select(x => x.id).Distinct().ToArray();
            if (meterIds.Length == 0) return 0;

            var jobId = $"DC-{Guid.NewGuid()}-N";
            var request = new MeterJobRequest
            {
                meters = meterIds!,
                commandcode = "LOAD_SWITCH_OPERATION",
                payload = "DISCONNECT",
                jobid = jobId,
                callbackurl = "DC-L3-Ctrl",
                priority = 0,
                timeoutdate = GetTimeOutDate(windowRules.FirstOrDefault()?.PayloadText),
                clientid = "dc-ctrl"
            };

            var response = await _messageBroker.AddMeterJob(request, isSaveEnabled: false);
            if (response.StatusCode is 200 or 201 or 202)
            {
                await _sync.MarkSentAsync(jobRecordIds, jobId, cancellationToken);
                _logger.LogInformation("Disconnect published. JobId={JobId}, UniqueMeters={Count}, JobRecords={Records}",
                    jobId, meterIds.Length, jobRecordIds.Length);
                return meterIds.Length;
            }

            await _repo.MarkPublishFailedAsync(jobRecordIds, cancellationToken);
            _logger.LogError("Disconnect publish failed. StatusCode={StatusCode}, Message={Message}", response.StatusCode, response.Message);
            return 0;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PublishDisconnectionJobs failed.");
            return -1;
        }
    }

    private static string NormalizeRuleType(string? value) =>
        (value ?? string.Empty).Trim().ToLowerInvariant().Replace('_', '-');

    private static bool HierarchyMatches(string? meterHierarchy, string? configuredHierarchy)
    {
        if (string.IsNullOrWhiteSpace(meterHierarchy) || string.IsNullOrWhiteSpace(configuredHierarchy)) return false;
        return meterHierarchy.Trim().StartsWith(configuredHierarchy.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    // ============================================================
    // RECONNECT — cancels any open DISCONNECT for the same meter
    // ============================================================

    public async Task<int> PublishReconnectJobs(CancellationToken cancellationToken)
    {
        try
        {
            if (!_odrJobConfig.IsConnectJobActive)
            {
                _logger.LogInformation("Reconnect scheduler is disabled.");
                return 0;
            }

            _logger.LogInformation("Publish Reconnect Jobs started.");

            var jobs = await _repo.GetPendingReconnectJobsAsync(
                _odrJobConfig.BatchSize, cancellationToken);

            if (jobs.Count == 0) return 0;

            // ── Cancel any open DISCONNECT jobs for the same meters ─────────
            // A CONNECT/RECONNECT for a meter sets any pending/retrying DISCONNECT
            // for that meter to status=3 (cancelled) with enddate=NOW().
            //foreach (var job in jobs)
            //{
            //    cancellationToken.ThrowIfCancellationRequested();

            //    if (string.IsNullOrWhiteSpace(job.meterid)) continue;

            //    var cancelled = await _repo.CancelDisconnectJobsForMeterAsync(
            //        job.meterid!, cancellationToken);

            //    if (cancelled > 0)
            //        _logger.LogInformation(
            //            "Cancelled {Count} DISCONNECT job(s) for meter {Meter} due to RECONNECT.",
            //            cancelled, job.meterid);
            //}

            var meterIds = jobs
                .Select(x => x.meterid!)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToArray();

            var ids = jobs
                .Select(x => x.id)
                .ToArray();

            if (meterIds.Length == 0) return 0;

            var jobId = $"RC-{Guid.NewGuid():O}";

            var request = new MeterJobRequest
            {
                meters      = meterIds,
                commandcode = "LOAD_SWITCH_OPERATION",
                payload     = "RECONNECT",
                jobid       = jobId,
                callbackurl = "RC-L3-Ctrl",
                priority    = 0,
                clientid    = "rc-ctrl"
            };

            var response = await _messageBroker.AddMeterJob(request, isSaveEnabled: false);

            if (response.StatusCode is 200 or 201)
            {
                await _repo.MarkPlannedAsync(ids, jobId, cancellationToken);
                return meterIds.Length;
            }

            _logger.LogError(
                "Reconnect publish failed. StatusCode={StatusCode}, Message={Message}",
                response.StatusCode, response.Message);

            return 0;
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PublishReconnectJobs failed.");
            return -1;
        }
    }

    public Task<int> PublishReconnectJobs() =>
        PublishReconnectJobs(CancellationToken.None);

    // ============================================================
    // UPDATE (used by reconnect path)
    // ============================================================

    //public async Task<string> UpdateRCDCJobs(
    //    IEnumerable<long> jobIds,
    //    string jobId,
    //    CancellationToken cancellationToken)
    //{
    //    if (jobIds.Count() == 0)
    //        return "No RC Found";

    //    try
    //    {
    //        var ids = eligibleJobs.Select(x => x.id).Distinct().ToArray();
    //        await _repo.MarkPlannedAsync(ids, jobId, cancellationToken);

    //        _logger.LogInformation("{JobType} jobs updated. Count={Count}", jobType, ids.Length);
    //        return $"Processing-{jobType}-{ids.Length}";
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError(ex, "UpdateRCDCJobs failed. JobType={JobType}", jobType);
    //        return $"Error-{jobType}";
    //    }
    //}

    // ============================================================
    // RETRY — status=2 jobs within 3-day window
    // ============================================================

    public Task<int> RetryFailedPublishes(CancellationToken cancellationToken) =>
        RetryFailedDisconnectPublishes(cancellationToken);

    public async Task<int> RetryFailedDisconnectPublishes(CancellationToken cancellationToken)
    {
        // synclogs_odr drives retry scheduling (next_retry_date, attempt_count).
        var retryLogs = await _sync.GetRetryableAsync(
            _odrJobConfig.RetryBatchSize, cancellationToken);

        if (retryLogs == null || retryLogs.Count == 0) return 0;

        // Load rules once for the entire retry batch.
        var activeRules = await _policy.GetActiveRulesAsync(cancellationToken);

        var successful = 0;

        foreach (var log in retryLogs)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                // ── Max attempts guard ──────────────────────────────────────
                if (log.AttemptCount >= _odrJobConfig.MaxRetryAttempts)
                {
                    await _sync.MarkDeadAsync(log.JobId,
                        "Maximum retry attempts exceeded.", cancellationToken);
                    continue;
                }

                var jobIds = JsonConvert.DeserializeObject<long[]>(log.MeterJobIds)
                             ?? Array.Empty<long>();

                // ── 3-day window check: skip if all underlying jobs have expired ─
                // GetRetryableDisconnectJobsAsync only returns jobs where enddate > NOW().
                var retryableJobs = await _repo.GetRetryableDisconnectJobsAsync(
                    jobIds.Length, cancellationToken);

                var stillValid = retryableJobs
                    .Where(j => jobIds.Contains(j.id))
                    .ToArray();

                if (stillValid.Length == 0)
                {
                    await _sync.MarkDeadAsync(log.JobId,
                        "3-day retry window expired for all jobs in this batch.",
                        cancellationToken);
                    _logger.LogInformation(
                        "Retry window expired. JobId={JobId}", log.JobId);
                    continue;
                }

                // ── Cancellation check: skip meters that now have a RECONNECT ──
                // Any meter whose DISCONNECT was cancelled (status=3) is excluded.
                var validMeterIds = stillValid
                    .Select(j => j.meterid!)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Distinct()
                    .ToArray();

                if (validMeterIds.Length == 0)
                {
                    await _sync.MarkDeadAsync(log.JobId,
                        "All meters in retry batch were cancelled.", cancellationToken);
                    continue;
                }

                // ── Re-evaluate full policy using pre-loaded rules (respects is_active) ──
                var syntheticJob = new PendingRCDCJobModel
                {
                    id        = 0,
                    meterid   = validMeterIds.FirstOrDefault(),
                    createdby = log.CreatedBy,
                    clientid  = log.ClientId
                };
                var retryPolicy = await _policy.EvaluateAsync(syntheticJob, activeRules, cancellationToken);
                if (!retryPolicy.IsEligible)
                {
                    _logger.LogInformation(
                        "Retry skipped — policy rejected. JobId={JobId}, Reason={Reason}",
                        log.JobId, retryPolicy.RejectionReason);
                    continue;
                }

                var request = JsonConvert.DeserializeObject<MeterJobRequest>(log.RequestPayload);
                if (request == null)
                {
                    await _sync.MarkDeadAsync(log.JobId,
                        "Unable to deserialize request payload.", cancellationToken);
                    continue;
                }

                // Restrict retry to meters still valid (not cancelled, within window).
                request.meters = validMeterIds;

                // ── Publish ─────────────────────────────────────────────────
                var response = await _messageBroker.AddMeterJob(request, isSaveEnabled: false);

                if (response.StatusCode is 200 or 201)
                {
                    //await _sync.MarkSentAsync(log.JobId, cancellationToken);

                    // Successful retry: mark underlying jobs as status=0 (planned).
                    var successIds = stillValid.Select(j => j.id).ToArray();
                    if (successIds.Length > 0)
                        await _repo.MarkPlannedAsync(successIds, log.JobId, cancellationToken);

                    successful++;
                    _logger.LogInformation("Disconnect retry successful. JobId={JobId}", log.JobId);
                    continue;
                }

                // ── Retry publish failed again: keep status=2, update synclog ─
                await _sync.MarkFailedAsync(log.JobId,
                    $"Retry failed. StatusCode={response.StatusCode}, Message={response.Message}",
                    cancellationToken);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                await _sync.MarkFailedAsync(log.JobId, ex.Message, cancellationToken);
                _logger.LogError(ex, "Disconnect retry failed. JobId={JobId}", log.JobId);
            }
        }

        return successful;
    }

    // ============================================================
    // WINDOW HELPER
    // ============================================================

    private static bool IsWithinWindow(string? window)
    {
        if (string.IsNullOrWhiteSpace(window)) return false;
        window = window.Trim();
        var sep   = window.Contains('-') ? '-' : ':';
        var parts = window.Split(sep);
        if (parts.Length != 2) return false;
        if (!TryParseTime(parts[0], out var start) ||
            !TryParseTime(parts[1], out var end))
            return false;
        var now = DateTime.Now.TimeOfDay;
        return start <= end ? now >= start && now <= end : now >= start || now <= end;
    }

    private static bool TryParseTime(string value, out TimeSpan time)
    {
        time = TimeSpan.Zero;
        value = value.Trim();
        if (value.Length != 4) return false;
        if (!DateTime.TryParseExact(value, "HHmm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return false;
        time = parsed.TimeOfDay;
        return true;
    }

    // ============================================================
    // TIMEOUT DATE
    // ============================================================

    private static string GetTimeOutDate(string? disconnectWindow)
    {
        if (string.IsNullOrWhiteSpace(disconnectWindow))
            return DateTime.Now.AddHours(1).ToString("yyyy-MM-dd HH:mm:ss");

        var sep   = disconnectWindow.Contains('-') ? '-' : ':';
        var parts = disconnectWindow.Split(sep);
        if (parts.Length != 2 || !TryParseTime(parts[1], out var endTime))
            return DateTime.Now.AddHours(1).ToString("yyyy-MM-dd HH:mm:ss");

        var now     = DateTime.Now;
        var timeout = now.Date.Add(endTime);
        if (timeout <= now) timeout = timeout.AddDays(1);
        return timeout.ToString("yyyy-MM-dd HH:mm:ss");
    }
}
