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

    //public async Task<int> PublishDisconnectionJobs(CancellationToken cancellationToken)
    //{
    //    if (!_odrJobConfig.IsDisconnectJobActive)
    //    {
    //        _logger.LogInformation("Disconnect scheduler is disabled.");
    //        return 0;
    //    }

    //    try
    //    {


    //        _logger.LogInformation("Disconnect scheduler started at {Time}", DateTime.Now);
    //        //Disconnect Rules
    //        // ── Load rules ONCE for the entire batch ────────────────────────
    //        var activeRules = await _policy.GetActiveRulesAsync(cancellationToken);

    //        _logger.LogInformation(
    //            "Disconnect policy: {Count} active rule(s) [{Types}]",
    //            activeRules.Count,
    //            activeRules.Count == 0 ? "OPEN POLICY" : string.Join(", ", activeRules.Select(r => r.RuleType)));

    //        var dcWindow = activeRules.FirstOrDefault(r =>
    //            string.Equals(r.RuleType?.Trim(), "disconnect window",
    //                StringComparison.OrdinalIgnoreCase))?.PayloadText;


    //        var weekdayRules = activeRules.Where(r => r.RuleType?.Trim() == "weekday").ToList();

    //        var dayLimit = activeRules.FirstOrDefault(r =>
    //            string.Equals(r.RuleType?.Trim(), "daily limit",
    //                StringComparison.OrdinalIgnoreCase))?.PayloadValue;


    //        // Check for holidays and weekdays before proceeding with job retrieval
    //        // Check for disconnect window
    //        // Fetch & Check for DC Limit per day

    //        if (dcWindow == null)
    //        {
    //            _logger.LogWarning("No disconnect window rule found. All jobs will be rejected.");
    //            return 0;
    //        }
    //        if(!IsWithinWindow(dcWindow))
    //        {
    //            _logger.LogInformation("Current time is outside the disconnect window ({Window}). No jobs will be processed.", dcWindow);
    //            return 0;
    //        };
    //        if(weekdayRules.Count > 0)
    //        {
    //            var today = DateTime.Now.DayOfWeek;
    //            if (!weekdayRules.Any(r => r.PayloadText?.Trim().Equals(today.ToString(), StringComparison.OrdinalIgnoreCase) == true))
    //            {
    //                _logger.LogInformation("Today ({Day}) is not an allowed weekday for disconnects. No jobs will be processed.", today);
    //                return 0;
    //            }
    //        }

    //        //BatchSize = 2001: Maximum number of records to fetch for a regular batch.
    //        //RetryBatchSize = 501: Maximum number of records to fetch for retry processing.
    //        //MaxRetryAttempts = 4: Maximum retry attempts per applicable record.
    //        //total limit / day = 5000: Maximum cumulative number of meters permitted for disconnect processing in a calendar day.
    //        /*
    //         * 
    //            Formula:
    //            RemainingDailyLimit = 5000 - DailyProcessedCount
    //            AllowedMeters = MIN(
    //                EligibleMeters,
    //                RemainingDailyLimit,
    //                BatchSize
    //            )
    //            For retry processing, apply RetryBatchSize instead of BatchSize.
    //            Once the counter reaches 5,000, the disconnect job must not process any additional meters until the daily limit resets.

    //         */
    //        // Fetch DC fired today, say 2001, eligible =900 out 2001 then add 900 to counter, next 1900 out 2001 limit elibele meter added counter 900+1900 = total must not reach to disconnect rules 7 points limit /day =5000 reachable until
    //        //mdas.limit_users_logs
    //        //counter 5000
    //        //startdate   12 - 10 - 2026
    //        //updateDate  12 - 10 - 2026

    //        var dcFiredToday = 10; // await _repo.GetDisconnectCountForTodayAsync(cancellationToken);
    //        if(dayLimit.HasValue && dcFiredToday >= dayLimit.Value)
    //        {
    //            _logger.LogInformation("Daily disconnect limit reached ({Limit}). No jobs will be processed.", dayLimit.Value);
    //            return 0;
    //        }

    //        var remainingLimit = dayLimit.HasValue ? dayLimit.Value - dcFiredToday : int.MaxValue;
    //        var batchSize = Convert.ToInt32(Math.Min(_odrJobConfig.BatchSize, remainingLimit));
    //        // Fetch  pending DC jobs 

    //        var jobs = await _repo.GetPendingDisconnectJobsAsync(
    //            batchSize, cancellationToken);

    //        if (jobs.Count == 0)
    //        {
    //            _logger.LogInformation("No pending disconnect jobs found.");
    //            return 0;
    //        }

    //        _logger.LogInformation("Pending disconnect jobs: {Count}", jobs.Count);

    //        var blockedClients = activeRules.Where(r => r.RuleType?.Trim() == "blocked client").ToList();
    //        var blockedUsers = activeRules.Where(r => r.RuleType?.Trim() == "blocked user").ToList();
    //        var blockedOfficeHierarchies = activeRules.Where(r => r.RuleType?.Trim() == "office hierarchy").ToList();
    //        var blockedNetworkHierarchies = activeRules.Where(r => r.RuleType?.Trim() == "network hierarchy").ToList();
    //        // Eligible meters are those that pass all policy checks (hierarchy, client, user, daily limit).
    //        // List of DC jobs that are eligible for publishing to RabbitMQ.
    //        // List of DC jobs not eligible due to hierarchy, client, user, or daily limit restrictions.
    //        List<PendingRCDCJobModel> eligibleJobs = new List<PendingRCDCJobModel>();
    //       // List<PendingRCDCJobModel> ineligibleJobs = new List<PendingRCDCJobModel>();
    //        List<PendingRCDCJobModel> ineligibleJobsDueToBlockedClients = new List<PendingRCDCJobModel>();
    //        List<PendingRCDCJobModel> ineligibleJobsDueToBlockedUsers = new List<PendingRCDCJobModel>();
    //        List<PendingRCDCJobModel> ineligibleJobsDueToBlockedOfficeHierarchies = new List<PendingRCDCJobModel>();
    //        List<PendingRCDCJobModel> ineligibleJobsDueToBlockedNetworkHierarchies = new List<PendingRCDCJobModel>();

    //        foreach (var job in jobs)
    //        {
    //            _logger.LogInformation("Pending Job: RecordId={Id}, Meter={Meter}, CreatedBy={CreatedBy}, ClientId={ClientId}",
    //                job.id, job.meterid, job.createdby, job.clientid);
    //            // Check if hierarchy is blocked for the meter
    //            // Check if client is blocked for the meter
    //            // Check if user is blocked for the meter
    //            if (blockedClients.Any(c => c.PayloadText == job.clientid))
    //            {
    //                ineligibleJobsDueToBlockedClients.Add(job);
    //                continue;
    //            }
    //            if(blockedUsers.Any(u => u.PayloadText == job.createdby))
    //            {
    //                ineligibleJobsDueToBlockedUsers.Add(job);
    //                continue;
    //            }
    //            foreach(var hierarchy in blockedOfficeHierarchies)
    //            {
    //                if (job.officehierarchy != null && job.officehierarchy.StartsWith(hierarchy.PayloadText))
    //                {
    //                    ineligibleJobsDueToBlockedOfficeHierarchies.Add(job);
    //                    continue;
    //                }
    //            }
    //            foreach(var hierarchy in blockedNetworkHierarchies)
    //            {
    //                if (job.networkhierarchy != null && job.networkhierarchy.StartsWith(hierarchy.PayloadText))
    //                {
    //                    ineligibleJobsDueToBlockedNetworkHierarchies.Add(job);
    //                    continue;
    //                }
    //            }

    //            // Add to eligible list if all checks pass, with jobid, createddate, rabbitmq (planned), attemptcount=1
    //            eligibleJobs.Add(job);

    //            // TODO : Check if daily limit is exceeded for the user/client


    //        }

    //        // update ineligible jobs to status=3 (rejected) with reason for rejection
    //        await _sync.MarkRejectedAsync( ineligibleJobsDueToBlockedClients.Select(j => j.id).ToArray(), "Blocked client", cancellationToken);
    //        await _sync.MarkRejectedAsync( ineligibleJobsDueToBlockedUsers.Select(j => j.id).ToArray(), "Blocked user", cancellationToken);
    //        await _sync.MarkRejectedAsync( ineligibleJobsDueToBlockedOfficeHierarchies.Select(j => j.id).ToArray(), "Blocked office hierarchy", cancellationToken);
    //        await _sync.MarkRejectedAsync( ineligibleJobsDueToBlockedNetworkHierarchies.Select(j => j.id).ToArray(), "Blocked network hierarchy", cancellationToken);

    //        if(eligibleJobs.Count == 0)
    //        {
    //            _logger.LogInformation("No eligible disconnect jobs found after policy checks.");
    //            return 0;
    //        }


    //        // eligibleJobs > 0
    //        // Add to RabbitMQ queue for processing
    //        // On SUccess, Update the bridge type as (planned) , attemptcount=attemptcount+1, jobid, createddate, rabbitmq (planned)
    //        // update daily limit counters for the client/user


    //        // Step 1: Bulk hierarchy filter — ONE DB call for ALL meters ──
    //        // Meter matches hierarchy payload → in scope → eligible.
    //        // Meter does NOT match → out of scope → blocked.
    //        // is_active=false on hierarchy rule → no restriction (all meters pass).


    //        var meterIds = eligibleJobs
    //            .Select(x => x.meterid!)
    //            .Distinct()
    //            .ToArray();

    //        var jobRecordIds = eligibleJobs
    //            .Select(x => x.id)
    //            .ToArray();

    //        var jobId = $"DC-{Guid.NewGuid()}-N";

    //        var timeoutDate = GetTimeOutDate( dcWindow);

    //        var request = new MeterJobRequest
    //        {
    //            meters      = meterIds,
    //            commandcode = "LOAD_SWITCH_OPERATION",
    //            payload     = "DISCONNECT",
    //            jobid       = jobId,
    //            callbackurl = "DC-L3-Ctrl",
    //            priority    = 0,
    //            timeoutdate = timeoutDate,
    //            clientid    = "dc-ctrl"
    //        };

    //        // ── Publish to RabbitMQ ─────────────────────────────────────────
    //        var response = await _messageBroker.AddMeterJob(request, isSaveEnabled: false);

    //        if (response.StatusCode is 200 or 201)
    //        {
    //            // Success: status=0 already set by outbox claim; mark synclog SENT.
    //            await _sync.MarkSentAsync(jobRecordIds,jobId, cancellationToken);

    //            _logger.LogInformation(
    //                "Disconnect published. JobId={JobId}, MeterCount={Count}",
    //                jobId, meterIds.Length);

    //            return meterIds.Length;
    //        }

    //        // ── RabbitMQ error: status=2 + enddate=startdate+3days ──────────
    //        // Do NOT set status=3 here. Status 3 is only for reconnect cancellation.


    //        _logger.LogError(
    //            $"Publish failed. StatusCode={response.StatusCode}, Message={response.Message}");

    //        return 0;
    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError(ex, "PublishDisconnectionJobs failed.");
    //        return -1;
    //    }
    //}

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
    public async Task<int> PublishReconnectJobs(
    CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_odrJobConfig.IsConnectJobActive)
            {
                _logger.LogInformation(
                    "Reconnect scheduler is disabled. No jobs will be published.");

                return 0;
            }

            _logger.LogInformation("Publish Reconnect Jobs started.");

            var jobs = await _repo.GetPendingReconnectJobsAsync(
                _odrJobConfig.BatchSize,
                cancellationToken);

            if (jobs == null || jobs.Count == 0)
            {
                _logger.LogInformation(
                    "No pending RECONNECT jobs found.");

                return 0;
            }

            // Reject invalid records from this publishing batch.
            // Do not mark records with missing meter IDs as planned.
            var validJobs = jobs
                .Where(x => !string.IsNullOrWhiteSpace(x.meterid))
                .ToList();

            if (validJobs.Count == 0)
            {
                _logger.LogWarning(
                    "Reconnect batch contains {JobCount} jobs, " +
                    "but none have a valid meter ID.",
                    jobs.Count);

                return 0;
            }

            // Deduplicate meters while retaining all valid job IDs.
            var meterIds = validJobs
                .Select(x => x.meterid!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var ids = validJobs
                .Select(x => x.id)
                .Distinct()
                .ToArray();

            var jobId = $"RC-{Guid.NewGuid():N}";

            var request = new MeterJobRequest
            {
                meters = meterIds,
                commandcode = "LOAD_SWITCH_OPERATION",
                payload = "RECONNECT",
                jobid = jobId,
                callbackurl = "RC-L3-Ctrl",
                priority = 0,
                clientid = "rc-ctrl"
            };

            _logger.LogInformation(
                "Publishing RECONNECT. JobId={JobId}, " +
                "JobCount={JobCount}, UniqueMeters={MeterCount}",
                jobId, ids.Length, meterIds.Length);

            var response = await _messageBroker.AddMeterJob(
                request,
                isSaveEnabled: false);

            if (response == null ||
                response.StatusCode is not (200 or 201))
            {
                _logger.LogError(
                    "RECONNECT publish failed. JobId={JobId}, " +
                    "StatusCode={StatusCode}, Message={Message}",
                    jobId,
                    response?.StatusCode,
                    response?.Message);

                // Do not cancel DISCONNECT jobs or mark jobs planned
                // when broker acceptance has not been confirmed.
                return 0;
            }

            _logger.LogInformation(
                "RECONNECT accepted by broker. JobId={JobId}, " +
                "StatusCode={StatusCode}, MeterCount={MeterCount}",
                jobId, response.StatusCode, meterIds.Length);

            // Step 1: Persist the successful publishing status.
            // If this fails, a later scheduler run could publish duplicates.
            try
            {
                await _repo.MarkPlannedAsync(
                    ids, jobId, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    ex,
                    "Broker accepted RECONNECT, but MarkPlannedAsync failed. " +
                    "JobId={JobId}, JobCount={JobCount}. " +
                    "Reconciliation is required to prevent duplicate publishing.",
                    jobId, ids.Length);
            }

            // Step 2: Cancel pending/retrying DISCONNECT jobs for the same
            // meters only after the broker has accepted the RECONNECT.
            foreach (var meterId in meterIds)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var cancelled =
                        await _repo.CancelDisconnectJobsForMeterAsync(
                            meterId, cancellationToken);

                    if (cancelled > 0)
                    {
                        _logger.LogInformation(
                            "Cancelled {CancelledCount} pending/retrying " +
                            "DISCONNECT job(s) for meter {MeterId} " +
                            "because RECONNECT was accepted. JobId={JobId}",
                            cancelled, meterId, jobId);
                    }
                    else
                    {
                        _logger.LogDebug(
                            "No pending/retrying DISCONNECT jobs found " +
                            "for meter {MeterId}. JobId={JobId}",
                            meterId, jobId);
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    // The RECONNECT was already accepted. Log the failure
                    // and continue with the remaining meters.
                    _logger.LogError(
                        ex,
                        "Failed to cancel pending DISCONNECT jobs for " +
                        "meter {MeterId} after RECONNECT acceptance. " +
                        "JobId={JobId}. Reconciliation is required.",
                        meterId, jobId);
                }
            }

            _logger.LogInformation(
                "Publish Reconnect Jobs completed. JobId={JobId}, " +
                "PublishedMeters={MeterCount}, SourceJobs={JobCount}",
                jobId, meterIds.Length, ids.Length);

            // Return the number of unique meters accepted by the broker,
            // not the number of source database records.
            return meterIds.Length;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning(
                "Publish Reconnect Jobs was cancelled.");

            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex, "PublishReconnectJobs failed.");

            return -1;
        }
    }

    //public async Task<int> PublishReconnectJobs(CancellationToken cancellationToken)
    //{
    //    try
    //    {
    //        if (!_odrJobConfig.IsConnectJobActive)
    //        {
    //            _logger.LogInformation("Reconnect scheduler is disabled.");
    //            return 0;
    //        }

    //        _logger.LogInformation("Publish Reconnect Jobs started.");

    //        var jobs = await _repo.GetPendingReconnectJobsAsync(
    //            _odrJobConfig.BatchSize, cancellationToken);

    //        if (jobs.Count == 0) return 0;

    //        // ── Cancel any open DISCONNECT jobs for the same meters ─────────
    //        // A CONNECT/RECONNECT for a meter sets any pending/retrying DISCONNECT
    //        // for that meter to status=3 (cancelled) with enddate=NOW().
    //        //foreach (var job in jobs)
    //        //{
    //        //    cancellationToken.ThrowIfCancellationRequested();

    //        //    if (string.IsNullOrWhiteSpace(job.meterid)) continue;

    //        //    var cancelled = await _repo.CancelDisconnectJobsForMeterAsync(
    //        //        job.meterid!, cancellationToken);

    //        //    if (cancelled > 0)
    //        //        _logger.LogInformation(
    //        //            "Cancelled {Count} DISCONNECT job(s) for meter {Meter} due to RECONNECT.",
    //        //            cancelled, job.meterid);
    //        //}

    //        var meterIds = jobs
    //            .Select(x => x.meterid!)
    //            .Where(x => !string.IsNullOrWhiteSpace(x))
    //            .Distinct()
    //            .ToArray();

    //        var ids = jobs
    //            .Select(x => x.id)
    //            .ToArray();

    //        if (meterIds.Length == 0) return 0;

    //        var jobId = $"RC-{Guid.NewGuid():O}";

    //        var request = new MeterJobRequest
    //        {
    //            meters      = meterIds,
    //            commandcode = "LOAD_SWITCH_OPERATION",
    //            payload     = "RECONNECT",
    //            jobid       = jobId,
    //            callbackurl = "RC-L3-Ctrl",
    //            priority    = 0,
    //            clientid    = "rc-ctrl"
    //        };

    //        var response = await _messageBroker.AddMeterJob(request, isSaveEnabled: false);

    //        if (response.StatusCode is 200 or 201)
    //        {
    //            await _repo.MarkPlannedAsync(ids, jobId, cancellationToken);
    //            return meterIds.Length;
    //        }

    //        _logger.LogError(
    //            "Reconnect publish failed. StatusCode={StatusCode}, Message={Message}",
    //            response.StatusCode, response.Message);

    //        return 0;
    //    }
    //    catch (OperationCanceledException) { throw; }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError(ex, "PublishReconnectJobs failed.");
    //        return -1;
    //    }
    //}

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
