# MDM ODR Controller — Technical Design Document

**Document Version:** 1.3.0  
**Service:** Genus.MDM.ODR.Controller  
**Framework:** .NET 8 Worker Service  
**Author:** MDM Platform Team  

---

## 1. Purpose

This document describes the complete technical design of the **MDM ODR Controller**, a Quartz.NET-based background worker that manages Reconnect/Disconnect (RCDC) meter relay commands in the MDM system. It covers:

- Architecture and component responsibilities
- All job status transitions
- Disconnect rule evaluation engine
- Outbox pattern and concurrency model
- Retry and cancellation logic
- Database schema
- Configuration management via `SharedConfig`
- Deployment and operations

---

## 2. Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                    Quartz.NET Scheduler                         │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────────────┐  │
│  │ DisconnectJob│  │ ReconnectJob │  │   RetryPublishJob    │  │
│  │  every 2 min │  │  every 1 min │  │  every 5 min (via    │  │
│  └──────┬───────┘  └──────┬───────┘  │  next_retry_date)    │  │
│         │                 │          └──────────┬───────────┘  │
└─────────┼─────────────────┼─────────────────────┼─────────────┘
          │                 │                     │
          ▼                 ▼                     ▼
┌─────────────────────────────────────────────────────────────────┐
│                     RCDCJobManager                              │
│  PublishDisconnectionJobs()  PublishReconnectJobs()             │
│  RetryFailedDisconnectPublishes()                               │
└──────┬──────────────────────┬──────────────────────────────────┘
       │                      │
       ▼                      ▼
┌──────────────┐    ┌─────────────────────┐
│ Disconnect   │    │  RcDcJobRepository  │
│ Policy       │    │  SyncLogRepository  │
│ Provider     │    │  DisconnectRule     │
│ (8 rules)    │    │  Repository         │
└──────┬───────┘    └──────────┬──────────┘
       │                       │
       ▼                       ▼
┌──────────────────────────────────────────┐
│           PostgreSQL (mdm_app_db)        │
│  mdas.meter_rcdc_jobs                    │
│  mdas.synclogs_odr                       │
│  mta.disconnect_rules                    │
│  master.meters                           │
└──────────────────────────────────────────┘
       │
       ▼
┌──────────────────────────────────────────┐
│         RabbitMQ Message Broker          │
│  Queue: DCQ (Disconnect Callback)        │
│  Queue: RCQ (Reconnect Callback)         │
└──────────────────────────────────────────┘
```

---

## 3. Component Responsibilities

### 3.1 RCDCJobManager
Central orchestrator. Coordinates rule evaluation, outbox creation, RabbitMQ publishing, and all status transitions.

| Method | Responsibility |
|---|---|
| `PublishDisconnectionJobs()` | Fetch planning jobs → evaluate rules → outbox → publish → status 0 or 2 |
| `PublishReconnectJobs()` | Fetch reconnect jobs → cancel open disconnects → publish |
| `RetryFailedDisconnectPublishes()` | Retry status=2 jobs within 3-day window |

### 3.2 DisconnectPolicyProvider
Evaluates all 8 active rules from `mta.disconnect_rules` against a single job. Uses `DateTime.Now` for all time/date comparisons. Maintains in-invocation quota counters so a batch of jobs consumes quota progressively without re-querying the database for every job.

### 3.3 RcDcJobRepository
All direct SQL against `mdas.meter_rcdc_jobs`. Owns all status transitions on that table.

### 3.4 SyncLogRepository
Outbox table (`mdas.synclogs_odr`). Holds the advisory lock, claims job rows atomically, enforces daily limits inside the same transaction, and tracks retry scheduling.

### 3.5 DisconnectRuleRepository
Reads `mta.disconnect_rules` and provides daily usage counts for limit rules.

### 3.6 SharedConfig
Single DI-registered aggregate of all four JSON config sections. Eliminates the need to inject four separate config objects.

---

## 4. Configuration Architecture

### 4.1 Config Files and Sections

| File | JSON Section | Bound To |
|---|---|---|
| `databaseConfig.json` | `DatabaseConfig` | `DatabaseConfig` POCO |
| `messageBrokerConfig.json` | `MessageBrokerConfig` | `MessageBrokerConfig` POCO |
| `ODRJobConfig.json` | `ODRJobConfig` | `ODRJobConfig` POCO |
| `mdasBridgeApiConfig.json` | `MdasBridgeApiConfig` | `MdasBridgeConfig` POCO |

### 4.2 SharedConfig Aggregate

```csharp
// Inject anywhere:
public MyService(SharedConfig cfg)
{
    string conn   = cfg.Database.MDMConnection;
    string host   = cfg.MessageBroker.RabbitMq.HostName;
    int    batch  = cfg.Job.BatchSize;
    string apiUrl = cfg.MdasBridge.ServerUrl;
}
```

### 4.3 Config Resolution Order
1. `.env` file → sets `CONFIG_BASE_PATH`
2. JSON files loaded from `CONFIG_BASE_PATH`
3. Environment variables override JSON values

---

## 5. Job Status State Machine

```
                    ┌─────────────────────────────────────────┐
                    │         mdas.meter_rcdc_jobs             │
                    └─────────────────────────────────────────┘

  [Created by UI/API]
         │
         ▼
    ┌─────────┐
    │ -1      │  PLANNING / bridgetype=PLANNING
    │ Planned │  Waiting for scheduler tick
    └────┬────┘
         │  DisconnectPolicyProvider: all 8 rules pass
         │  SyncLogRepository.CreatePendingAsync()
         │  (advisory lock + FOR UPDATE SKIP LOCKED)
         ▼
    ┌─────────┐
    │  0      │  PENDING / bridgetype=PLANNED
    │ Pending │  Published to RabbitMQ, awaiting response
    └────┬────┘
         │
    ┌────┴──────────────────────────────────┐
    │                                       │
    ▼                                       ▼
┌─────────┐                          ┌─────────┐
│  1      │  RabbitMQ response OK    │  2      │  RabbitMQ error
│ Success │                          │ Failed  │  enddate = startdate+3days
└─────────┘                          └────┬────┘
                                          │  RetryPublishJob
                                          │  (within 3-day window)
                                          │
                                    ┌─────┴──────┐
                                    │            │
                                    ▼            ▼
                               ┌─────────┐  ┌─────────┐
                               │  0      │  │  2      │
                               │ Retry   │  │ Retry   │
                               │ Success │  │ Failed  │
                               └─────────┘  └─────────┘
                                                 │  enddate expired OR
                                                 │  max attempts reached
                                                 ▼
                                            [synclog=DEAD]

  [RECONNECT arrives for same meter]
         │
         ▼  CancelDisconnectJobsForMeterAsync()
    ┌─────────┐
    │  3      │  CANCELLED
    │Cancelled│  enddate = NOW()
    └─────────┘

  [Manual block]
    ┌─────────┐
    │  7      │  BLOCKED
    └─────────┘
```

---

## 6. Disconnect Rule Engine

### 6.1 Rule Evaluation Order
Rules are evaluated in `rule_priority ASC, id ASC`. The first failing rule short-circuits evaluation and rejects the job.

### 6.2 Rule Details

#### Rule 1 — Disconnect Window
```
payload_text = "0830-1400"
```
- Parses as `HHmm-HHmm`
- Checks `DateTime.Now.TimeOfDay` is within `[start, end]`
- Supports overnight windows (e.g. `2200-0600`)

#### Rule 2 & 3 — Weekend
```
payload_text = "saturday" | "sunday"
```
- Checks `DateTime.Now.DayOfWeek == ParseDay(payload_text)`

#### Rule 4 — Holiday
```
payload_date = 2026-05-10   (preferred)
payload_text = "2026-05-10" (fallback, formats: yyyy-MM-dd, dd-MM-yyyy, MM-dd-yyyy)
```
- Checks `DateTime.Now.Date == holiday`

#### Rule 5 — Network Hierarchy
```
payload_text = "HAMIRPUR-II_20187/TOWN-2_24372110187TW2/FUXY905378"
```
```sql
SELECT EXISTS (
    SELECT 1 FROM master.meters m
    JOIN mta.disconnect_rules r ON r.is_active = TRUE
    WHERE m.meter_id::text = @MeterId
      AND LOWER(TRIM(r.rule_type)) = 'network hierarchy'
      AND m.network_hierarchy::text ILIKE '%' || r.payload_text || '%'
);
```

#### Rule 6 — Office Hierarchy
```
payload_text = "ZNE24/CIR24372/DIV243721/SDO2437219/"
```
Same pattern as Rule 5 but uses `official_hierarchy` column.

#### Rule 7 — Total Limit/Day
```
payload_value = 100000
```
```sql
SELECT COUNT(*)::integer FROM mdas.meter_rcdc_jobs
WHERE payload = 'DISCONNECT'
  AND jobstatus IN (0, 2)          -- sent + retrying both count
  AND createddate >= CURRENT_DATE
  AND createddate <  CURRENT_DATE + INTERVAL '1 day';
```

#### Rule 8 — Total Limit/Day/User
```
payload_value = 100
```
Same query grouped by `createdby`.

#### Rule 9 — Total Limit/Day/Client
```
payload_text = "mdm-ui"
payload_value = 40000
```
Same query filtered by `clientid = payload_text`. `payload_value = 0` means unlimited.

### 6.3 In-Invocation Quota Counters
To avoid N database queries for N jobs in one batch, the provider caches usage counts and increments them in memory after each approved job:

```csharp
_totalUsage ??= await _ruleRepository.GetTodayUsageAsync(ct);
if (_totalUsage >= rule.PayloadValue) return Reject(...);
// After approval:
_totalUsage = (_totalUsage ?? 0) + 1;
```

---

## 7. Outbox Pattern & Concurrency

### 7.1 Advisory Lock
```sql
SELECT pg_advisory_xact_lock(hashtext('RCDC-DISCONNECT-DAILY'));
```
Held for the duration of the transaction. Prevents two scheduler instances from simultaneously passing the daily quota check and both inserting rows that together exceed the limit.

### 7.2 Atomic Claim
```sql
WITH locked AS (
    SELECT j.id FROM mdas.meter_rcdc_jobs j
    WHERE j.id IN (SELECT id FROM requested)
      AND j.jobstatus = -1 AND j.bridgetype = 'PLANNING'
    FOR UPDATE OF j SKIP LOCKED
), claimed AS (
    UPDATE mdas.meter_rcdc_jobs j
    SET jobstatus=0, jobid=@JobId, bridgetype='PLANNED', updateddate=NOW()
    FROM locked l WHERE j.id = l.id
    RETURNING j.id
)
SELECT
    (SELECT COUNT(*)::integer FROM requested) AS RequestedCount,
    (SELECT COUNT(*)::integer FROM claimed)   AS ClaimedCount;
```
If `RequestedCount != ClaimedCount`, another instance already claimed some rows — the transaction is aborted.

### 7.3 Daily Limit Enforcement (Inside Transaction)
After claiming rows, `EnforceDailyLimitsAsync()` re-checks all limit rules inside the same transaction. If any limit is exceeded, the transaction rolls back and the claim is undone.

---

## 8. Retry Logic

### 8.1 Retry Eligibility
A job is retryable when:
- `mdas.meter_rcdc_jobs.jobstatus = 2`
- `mdas.meter_rcdc_jobs.enddate > NOW()` (within 3-day window)
- `mdas.synclogs_odr.status = 'RETRY'`
- `mdas.synclogs_odr.next_retry_date <= NOW()`
- `mdas.synclogs_odr.attempt_count < MaxRetryAttempts`

### 8.2 Retry Back-off
Each failed retry sets:
```sql
next_retry_date = NOW() + INTERVAL '5 minutes'
```

### 8.3 Dead-Letter Conditions
A synclog entry is moved to `DEAD` when:
- `attempt_count >= MaxRetryAttempts` (default: 5)
- All underlying jobs have `enddate < NOW()` (3-day window expired)
- All meters in the batch were cancelled (status=3)
- Request payload cannot be deserialised

### 8.4 Cancellation Check on Retry
Before every retry publish, the worker filters out meters whose DISCONNECT jobs have been cancelled (status=3). Only meters with `enddate > NOW()` and `jobstatus = 2` are included in the retry request.

---

## 9. Reconnect Cancellation

When a RECONNECT job arrives for meter `M`:

```sql
UPDATE mdas.meter_rcdc_jobs
SET jobstatus   = 3,
    enddate     = NOW(),
    updateddate = NOW()
WHERE meterid   = @MeterId
  AND payload   = 'DISCONNECT'
  AND jobstatus IN (-1, 0, 2)
  AND (enddate IS NULL OR enddate > NOW());
```

This covers:
- Status -1: job not yet sent (planning)
- Status 0: job sent, awaiting response
- Status 2: job failed, currently retrying

**Status 3 is ONLY set by reconnect cancellation, never by a RabbitMQ error.**

---

## 10. SyncLog Status Machine

```
PENDING  →  SENT     (publish 200/201)
PENDING  →  RETRY    (publish error)
RETRY    →  SENT     (retry 200/201)
RETRY    →  RETRY    (retry error, next_retry_date += 5min)
RETRY    →  DEAD     (max attempts OR window expired OR all cancelled)
```

---

## 11. Database Schema Reference

### `mdas.meter_rcdc_jobs`
```sql
CREATE TABLE mdas.meter_rcdc_jobs (
    id          BIGSERIAL PRIMARY KEY,
    meterid     VARCHAR,
    payload     VARCHAR,        -- DISCONNECT | RECONNECT
    bridgetype  VARCHAR,        -- PLANNING | PLANNED | SCHEDULED | CANCELLED
    jobstatus   INTEGER,        -- -1, 0, 1, 2, 3, 7
    jobid       VARCHAR,        -- DC-<guid> or R-<guid>
    startdate   TIMESTAMP,
    enddate     TIMESTAMP,      -- startdate+3days on failure; NOW() on cancel
    createddate TIMESTAMP,
    createdby   VARCHAR,
    clientid    VARCHAR,
    attempcount INTEGER DEFAULT 0,
    updateddate TIMESTAMP
);
```

### `mdas.synclogs_odr`
```sql
CREATE TABLE mdas.synclogs_odr (
    id                BIGSERIAL PRIMARY KEY,
    job_id            VARCHAR,
    operation         VARCHAR,        -- DISCONNECT | RECONNECT
    status            VARCHAR,        -- PENDING | SENT | RETRY | DEAD
    meter_count       INTEGER,
    meter_ids         JSONB,
    meter_job_ids     JSONB,
    request_payload   JSONB,
    rule_snapshot     JSONB,
    created_by        VARCHAR,
    client_id         VARCHAR,
    attempt_count     INTEGER DEFAULT 0,
    last_attempt_date TIMESTAMP,
    next_retry_date   TIMESTAMP,
    error_message     TEXT,
    created_date      TIMESTAMP DEFAULT NOW(),
    updated_date      TIMESTAMP,
    sent_date         TIMESTAMP
);
```

### `mta.disconnect_rules`
```sql
CREATE TABLE mta.disconnect_rules (
    id             BIGSERIAL PRIMARY KEY,
    rule_type      VARCHAR,
    payload_text   VARCHAR,
    payload_date   DATE,
    payload_value  NUMERIC DEFAULT 0,
    is_active      BOOLEAN DEFAULT TRUE,
    created_by     VARCHAR,
    created_date   TIMESTAMP,
    rule_priority  INTEGER DEFAULT 0
);
```

---

## 12. End-to-End Mermaid Flowchart

```mermaid
flowchart TD
    A([Quartz DisconnectJob\nevery 2 min]) --> B[GetPendingDisconnectJobs\nstatus=-1 PLANNING]
    B --> C{Jobs found?}
    C -- No --> Z([End tick])
    C -- Yes --> D[EvaluateAsync per job\n8 rules · DateTime.Now]
    D --> E{Rules pass?}
    E -- No --> F[Log rejection\nJob stays -1]
    E -- Yes --> G[CreatePendingAsync\nadvisory lock\nFOR UPDATE SKIP LOCKED\nstatus=0]
    G --> H[IncrementAttemptCount]
    H --> I[AddMeterJob to RabbitMQ]
    I --> J{200/201?}
    J -- Yes --> K[MarkSentAsync\nsynclog=SENT]
    J -- No --> L[MarkPublishFailedAsync\nstatus=2\nenddate=startdate+3days\nsynclog=RETRY]

    M([Quartz RetryPublishJob]) --> N[GetRetryableAsync\nsynclog RETRY\nnext_retry_date<=NOW]
    N --> O[GetRetryableDisconnectJobs\nstatus=2 enddate>NOW]
    O --> P{Window expired?}
    P -- Yes --> Q[MarkDeadAsync]
    P -- No --> R{Max attempts?}
    R -- Yes --> Q
    R -- No --> S[EvaluateAsync\nfull 8-rule check\nrespects is_active]
    S --> T{Policy pass?}
    T -- No --> U2[Skip this tick]
    T -- Yes --> I

    U([Quartz ReconnectJob\nevery 1 min]) --> V[GetPendingReconnectJobs\nstatus=-1 PLANNING]
    V --> W[CancelDisconnectJobsForMeter\nstatus=3 enddate=NOW\nfor status -1,0,2]
    W --> X[AddMeterJob RECONNECT]
    X --> Y{200/201?}
    Y -- Yes --> AA[MarkPlannedAsync status=0]
    Y -- No --> BB[Log error]
```

---

## 13. ERP Architecture Diagram

```mermaid
graph TB
    subgraph Scheduler["Quartz.NET Scheduler (DisallowConcurrentExecution)"]
        DJ[DisconnectJob\n2 min]
        RJ[ReconnectJob\n1 min]
        RTJ[RetryPublishJob\n5 min]
    end

    subgraph Manager["RCDCJobManager"]
        PD[PublishDisconnectionJobs]
        PR[PublishReconnectJobs]
        RT[RetryFailedDisconnectPublishes]
    end

    subgraph Rules["Disconnect Rule Evaluator"]
        DPP[DisconnectPolicyProvider\n8 rules · DateTime.Now\nIn-memory quota counters]
    end

    subgraph DB["PostgreSQL mdm_app_db"]
        JT[(meter_rcdc_jobs\n-1,0,1,2,3,7)]
        SL[(synclogs_odr\nPENDING,SENT,RETRY,DEAD)]
        DR[(disconnect_rules\n8 active rules)]
        MM[(master.meters\nhierarchy columns)]
    end

    subgraph Broker["RabbitMQ"]
        DCQ[[DCQ\nDisconnect Queue]]
        RCQ[[RCQ\nReconnect Queue]]
    end

    subgraph Config["SharedConfig"]
        SC[DatabaseConfig\nMessageBrokerConfig\nODRJobConfig\nMdasBridgeConfig]
    end

    subgraph Logging["Serilog"]
        CON[Console]
        FIL[logs/odr_DATE.log\n30-day rolling]
    end

    DJ --> PD
    RJ --> PR
    RTJ --> RT

    PD --> DPP
    DPP --> DR
    DPP --> MM
    PD --> JT
    PD --> SL
    PD --> DCQ

    PR --> JT
    PR --> RCQ

    RT --> SL
    RT --> JT
    RT --> DPP
    RT --> DCQ

    SC -.-> PD
    SC -.-> PR
    SC -.-> RT

    PD --> CON
    PR --> CON
    RT --> CON
    PD --> FIL
    PR --> FIL
    RT --> FIL
```

---

## 14. Test Matrix

| # | Category | Scenario | Expected Result |
|---|---|---|---|
| 1 | Window | Job at 15:00, window=0830-1400 | Rejected |
| 2 | Window | Job at 10:00, window=0830-1400 | Allowed |
| 3 | Window | Overnight window 2200-0600, time=23:00 | Allowed |
| 4 | Weekend | Today=Saturday, rule=saturday | Rejected |
| 5 | Weekend | Today=Saturday, rule=sunday only | Allowed |
| 6 | Holiday | Today=2026-05-10, rule date=2026-05-10 | Rejected |
| 7 | Holiday | Today=2026-05-11, rule date=2026-05-10 | Allowed |
| 8 | Net Hierarchy | Meter in HAMIRPUR-II_20187/... | Allowed |
| 9 | Net Hierarchy | Meter not in any hierarchy | Rejected |
| 10 | Office Hierarchy | Meter in ZNE24/CIR24372/... | Allowed |
| 11 | Total/Day | 100000 jobs today (status 0+2) | Rejected |
| 12 | Total/Day | 99999 jobs today | Allowed |
| 13 | Per-User | User has 100 jobs today | Rejected |
| 14 | Per-Client | mdm-ui has 40000 jobs today | Rejected |
| 15 | Per-Client | payload_value=0 | Unlimited — allowed |
| 16 | Publish OK | Broker returns 200 | status=0, synclog=SENT |
| 17 | Publish Fail | Broker returns 500 | status=2, enddate=+3days, synclog=RETRY |
| 18 | Publish Fail | Broker returns 500 | status NOT 3 |
| 19 | Reconnect | RECONNECT for meter M, M has status=0 DISCONNECT | DISCONNECT → status=3, enddate=NOW() |
| 20 | Reconnect | RECONNECT for meter M, no open DISCONNECT | 0 rows cancelled |
| 21 | Reconnect | RECONNECT for meter M, M has status=2 DISCONNECT | DISCONNECT → status=3 |
| 22 | Retry | status=2, enddate=tomorrow | Retry attempted |
| 23 | Retry | status=2, enddate=yesterday | synclog→DEAD |
| 24 | Retry | attempt_count >= MaxRetryAttempts | synclog→DEAD |
| 25 | Retry | Retry at 15:00, window rule is_active=true, window=0830-1400 | Skipped (policy rejected) |
| 26 | Retry | Retry at 15:00, window rule is_active=false | Allowed (open policy) |
| 27 | Retry | Retry success | status=0, synclog=SENT |
| 28 | Race | Two workers claim same batch | Advisory lock: only one succeeds |
| 29 | Race | Two workers both at 99999/100000 | Advisory lock: only one inserts |
| 30 | Quota | Batch of 5 jobs, limit=3 | First 3 allowed, 4th rejected |
| 31 | No Rules | All mta.disconnect_rules is_active=false | All jobs allowed (open policy) |

---

## 15. Operational Runbook

### Check service health
```bash
journalctl -u MDM-ODR-Controller -f --since "1 hour ago"
tail -f logs/odr_$(date +%Y%m%d).log
```

### Activate / deactivate rules at runtime
```sql
-- Disable a single rule type (e.g. time window) — other rules still apply:
UPDATE mta.disconnect_rules SET is_active = FALSE WHERE rule_type = 'disconnect window';

-- Re-enable it:
UPDATE mta.disconnect_rules SET is_active = TRUE  WHERE rule_type = 'disconnect window';

-- Disable ALL rules — open policy, every job is allowed:
UPDATE mta.disconnect_rules SET is_active = FALSE;

-- Re-enable ALL rules:
UPDATE mta.disconnect_rules SET is_active = TRUE;

-- Verify current state:
SELECT id, rule_type, payload_text, payload_value, is_active, rule_priority
FROM mta.disconnect_rules
ORDER BY rule_priority, id;
```

### Disable the entire scheduler (no jobs processed at all)
```sql
-- ODRJobConfig.json: "IsDisconnectJobActive": false
-- Takes effect within 2 minutes (reloadOnChange: true)
```

### Manually cancel a stuck job
```sql
UPDATE mdas.meter_rcdc_jobs
SET jobstatus=7, updateddate=NOW()
WHERE id = <job_id>;
```

### Reset a failed job for immediate retry
```sql
UPDATE mdas.meter_rcdc_jobs
SET jobstatus=-1, bridgetype='PLANNING', enddate=NULL, updateddate=NOW()
WHERE id = <job_id>;

UPDATE mdas.synclogs_odr
SET status='RETRY', next_retry_date=NOW(), updated_date=NOW()
WHERE job_id = '<job_id>';
```

### Check daily quota usage
```sql
SELECT
    createdby,
    clientid,
    COUNT(*) AS total,
    SUM(CASE WHEN jobstatus=0 THEN 1 ELSE 0 END) AS sent,
    SUM(CASE WHEN jobstatus=2 THEN 1 ELSE 0 END) AS retrying
FROM mdas.meter_rcdc_jobs
WHERE payload='DISCONNECT'
  AND jobstatus IN (0,2)
  AND createddate >= CURRENT_DATE
GROUP BY createdby, clientid
ORDER BY total DESC;
```
