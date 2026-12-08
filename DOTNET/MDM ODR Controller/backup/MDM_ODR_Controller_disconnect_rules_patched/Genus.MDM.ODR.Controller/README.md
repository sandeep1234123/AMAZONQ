# MDM ODR Controller — RCDC Scheduler

**Version:** 1.0.0  
**Framework:** .NET 8 Worker Service  
**Database:** PostgreSQL (`mdm_app_db` @ `10.15.9.19:5432`)  
**Message Broker:** RabbitMQ (`10.15.9.29:5672`)

---

## Overview

The **MDM ODR Controller** is an enterprise-grade Quartz.NET-scheduled worker service that manages **Reconnect / Disconnect (RCDC)** meter commands for the MDM (Meter Data Management) system.

It reads pending jobs from `mdas.meter_rcdc_jobs`, evaluates all active disconnect policy rules from `mta.disconnect_rules`, and publishes eligible jobs to RabbitMQ. Failed publishes are retried within a 3-day window. Incoming RECONNECT requests automatically cancel any open DISCONNECT jobs for the same meter.

---

## Project Structure

```
Genus.MDM.ODR.Controller/
├── Configs/
│   ├── ODRJobConfig.cs          Quartz schedule + batch settings
│   └── SharedConfig.cs          Aggregate of all 4 JSON config sections
├── Infrastructures/
│   ├── QuartzJobs/
│   │   ├── DisconnectJob.cs     Quartz job → PublishDisconnectionJobs()
│   │   └── ReconnectJob.cs      Quartz job → PublishReconnectJobs()
│   └── RegisterQuartzSchedules.cs
├── Model/
│   ├── DisconnectPolicyResult.cs
│   ├── DisconnectRule.cs
│   ├── PendingRCDCJobModel.cs
│   ├── RcDcJobModel.cs
│   └── SyncLogOdr.cs
├── Repository/
│   ├── DisconnectRuleRepository.cs
│   ├── RcDcJobRepository.cs
│   └── SyncLogRepository.cs
├── ScheduleJob/
│   └── PublishJob.cs            DisconnectPublishJob, ReconnectPublishJob, RetryPublishJob
├── Services/
│   ├── Contracts/
│   │   ├── IDisconnectPolicyProvider.cs
│   │   ├── IDisconnectRuleRepository.cs
│   │   ├── IRcDcJobManager.cs
│   │   ├── IRcDcJobRepository.cs
│   │   └── ISyncLogRepository.cs
│   ├── DisconnectPolicyProvider.cs
│   ├── MdasPublisher.cs
│   └── RcDcJobManager.cs
├── .env                         CONFIG_BASE_PATH override
├── databaseConfig.json          PostgreSQL connection strings
├── messageBrokerConfig.json     RabbitMQ / SQS settings
├── ODRJobConfig.json            Scheduler cron + batch sizes
├── mdasBridgeApiConfig.json     MDAS Bridge API endpoints
└── Program.cs                   Host builder + DI registration

Genus.MDM.Message.Broker.Shared/
├── Contracts/
│   ├── IJobRepository.cs
│   ├── IMdasBridgeService.cs
│   └── IMessageBroker.cs
├── Services/
│   ├── JobRepository.cs
│   ├── MdasBridgeService.cs
│   ├── RabbitMqService.cs
│   └── AmazonSqsService.cs
└── Model/
    ├── MeterJobRequest.cs
    └── MeterJobStatusRequest.cs
```

---

## Configuration Files

All four JSON files are loaded from `CONFIG_BASE_PATH` (set in `.env`) or `AppContext.BaseDirectory` as fallback.

### `.env`
```
CONFIG_BASE_PATH=D:\Versioning\GitLab\MDMS\MDM ODR Controller\Genus.MDM.ODR.Controller
```

### `databaseConfig.json`
```json
{
  "DatabaseConfig": {
    "MDMConnection": "Host=...;Port=5432;Database=mdm_app_db;...",
    "AssetConnection": "...",
    "SPMConnection": "...",
    "ConsumerManagementConnection": "..."
  }
}
```
- `MDMConnection` is the primary connection used by all RCDC repositories.

### `messageBrokerConfig.json`
```json
{
  "MessageBrokerConfig": {
    "QueueType": "RabbitMQ",
    "Discom": "UPPCL",
    "IsProducer": false,
    "IsConsumer": false,
    "RabbitMq": {
      "HostName": "10.15.9.29",
      "Port": 5672,
      "UserName": "triceptor",
      "Password": "Triceptor@123"
    }
  }
}
```

### `ODRJobConfig.json`
```json
{
  "ODRJobConfig": {
    "IsConnectJobActive": true,
    "ConnectJobCronExpression": "0 */1 * ? * *",
    "IsDisconnectJobActive": true,
    "DisconnectJobCronExpression": "0 */2 * ? * *",
    "BatchSize": 2000,
    "RetryBatchSize": 500,
    "MaxRetryAttempts": 5
  }
}
```
| Field | Default | Description |
|---|---|---|
| `IsDisconnectJobActive` | true | Enable/disable disconnect scheduler |
| `DisconnectJobCronExpression` | every 2 min | Quartz cron for disconnect tick |
| `IsConnectJobActive` | true | Enable/disable reconnect scheduler |
| `ConnectJobCronExpression` | every 1 min | Quartz cron for reconnect tick |
| `BatchSize` | 2000 | Max jobs fetched per tick |
| `RetryBatchSize` | 500 | Max retry logs processed per tick |
| `MaxRetryAttempts` | 5 | Dead-letter threshold |

### `mdasBridgeApiConfig.json`
```json
{
  "MdasBridgeApiConfig": {
    "ServerUrl": "http://10.15.9.29:5008",
    "CallBackUrlForMDAS": "http://10.15.9.30:5002/api/v1/CallBack/UpdateJobStatus?jobid=",
    "Authentication": { "IsRequired": true, "UserName": "admin", "Password": "admin_123" }
  }
}
```

### SharedConfig (DI)
All four sections are also available as a single `SharedConfig` singleton:
```csharp
public SharedConfig(SharedConfig cfg)
{
    var conn   = cfg.Database.MDMConnection;
    var broker = cfg.MessageBroker.RabbitMq.HostName;
    var batch  = cfg.Job.BatchSize;
    var api    = cfg.MdasBridge.ServerUrl;
}
```

---

## Job Status Reference

| Status | Name | Description |
|---|---|---|
| `-1` | PLANNING | Job created, waiting for scheduler to pick up |
| `0` | PENDING | Published to RabbitMQ, awaiting response |
| `1` | SUCCESS | RabbitMQ response confirmed success |
| `2` | FAILED/RETRY | RabbitMQ publish failed; retryable for 3 days from `startdate` |
| `3` | CANCELLED | Cancelled by an incoming RECONNECT for the same meter |
| `7` | BLOCKED | Manually blocked by operator |

### BridgeType Reference

| BridgeType | Meaning |
|---|---|
| `PLANNING` | Job is in planning state (status=-1) |
| `PLANNED` | Job has been sent to RabbitMQ (status=0) |
| `SCHEDULED` | Used for scheduled disconnect |
| `CANCELLED` | Cancelled connect |
| `RabbitMQ` | Sent via RabbitMQ |

---

## Disconnect Rules (`mta.disconnect_rules`)

Rules are evaluated in `rule_priority ASC, id ASC` order. All active rules must pass before a job is published.

| ID | Rule Type | Field | Description |
|---|---|---|---|
| 1 | `disconnect window` | `payload_text` = `HHmm-HHmm` | Block if current time is outside window |
| 2 | `weekend` | `payload_text` = `saturday` | Block on Saturday |
| 3 | `weekend` | `payload_text` = `sunday` | Block on Sunday |
| 4 | `holiday` | `payload_date` = date | Block on specific holiday date |
| 5 | `network hierarchy` | `payload_text` = hierarchy prefix | Meter must match via `master.meters.network_hierarchy ILIKE` |
| 6 | `office hierarchy` | `payload_text` = hierarchy prefix | Meter must match via `master.meters.official_hierarchy ILIKE` |
| 7 | `total limit/day` | `payload_value` = 100000 | Max total DISCONNECT jobs per day |
| 8 | `total limit/day/user` | `payload_value` = 100 | Max DISCONNECT jobs per user per day |
| 9 | `total limit/day/client` | `payload_text` = client ID, `payload_value` = 40000 | Max per client per day |

**`is_active` flag behaviour:**
- Setting any rule's `is_active = FALSE` removes it from evaluation — that rule is skipped entirely.
- Setting ALL rules to `is_active = FALSE` → `rules.Count == 0` → **open policy, all jobs allowed**.
- The scheduler reads `is_active` on every tick — changes take effect within 2 minutes with no restart.

**Daily limit counting** includes `jobstatus IN (0, 2)` — jobs already sent AND jobs currently retrying both consume quota.

---

## End-to-End Flow

### Disconnect Flow
```
Quartz DisconnectJob (every 2 min)
  ↓
GetPendingDisconnectJobsAsync()     — status=-1, PLANNING, payload=DISCONNECT
  ↓
DisconnectPolicyProvider.EvaluateAsync() per job
  ↓ (all 8 rules pass)
SyncLogRepository.CreatePendingAsync()
  — pg_advisory_xact_lock('RCDC-DISCONNECT-DAILY')
  — FOR UPDATE SKIP LOCKED claim → status=0, PLANNED
  — EnforceDailyLimitsAsync() inside same transaction
  ↓
IMessageBroker.AddMeterJob(DISCONNECT)
  ├─ 200/201 → MarkSentAsync (synclog=SENT)
  └─ error   → MarkPublishFailedAsync (status=2, enddate=startdate+3days)
               SyncLogRepository.MarkFailedAsync (synclog=RETRY)
```

### Reconnect / Cancellation Flow
```
Quartz ReconnectJob (every 1 min)
  ↓
GetPendingReconnectJobsAsync()      — status=-1, PLANNING, payload=RECONNECT
  ↓
CancelDisconnectJobsForMeterAsync() per meter
  — UPDATE status=3, enddate=NOW()
  — WHERE meterid=? AND payload=DISCONNECT AND jobstatus IN (-1,0,2)
  ↓
IMessageBroker.AddMeterJob(RECONNECT)
  └─ 200/201 → MarkPlannedAsync (status=0)
```

### Retry Flow
```
Quartz RetryPublishJob (every 5 min via synclogs_odr.next_retry_date)
  ↓
SyncLogRepository.GetRetryableAsync()    — synclog status=RETRY, next_retry_date<=NOW()
  ↓
GetRetryableDisconnectJobsAsync()         — status=2, enddate>NOW() (3-day window)
  ↓ (window expired → MarkDeadAsync)
  ↓ (max attempts → MarkDeadAsync)
  ↓
DisconnectPolicyProvider.EvaluateAsync()  — full 8-rule check (respects is_active flags)
  — rules.Count==0 (all inactive) → Allowed
  — window rule is_active=false   → rule skipped → Allowed
  ↓ (policy rejected → skip this tick, retry next window)
  ↓
IMessageBroker.AddMeterJob()
  ├─ 200/201 → MarkSentAsync + MarkPlannedAsync (status=0)
  └─ error   → MarkFailedAsync (synclog=RETRY, next_retry+=5min)
```

---

## Database Tables

### `mdas.meter_rcdc_jobs`
| Column | Type | Description |
|---|---|---|
| `id` | bigint PK | Auto-increment |
| `meterid` | varchar | Meter identifier |
| `payload` | varchar | `DISCONNECT` or `RECONNECT` |
| `bridgetype` | varchar | `PLANNING`, `PLANNED`, `SCHEDULED`, `CANCELLED` |
| `jobstatus` | int | -1, 0, 1, 2, 3, 7 |
| `jobid` | varchar | RabbitMQ job ID (e.g. `DC-<guid>`) |
| `startdate` | timestamp | Job start date (used for 3-day window base) |
| `enddate` | timestamp | Set to `startdate+3days` on failure; `NOW()` on cancel |
| `createddate` | timestamp | Row creation time |
| `createdby` | varchar | User who created the job |
| `clientid` | varchar | Client identifier (e.g. `mdm-ui`) |
| `attempcount` | int | Number of publish attempts |
| `updateddate` | timestamp | Last update time |

### `mdas.synclogs_odr`
| Column | Type | Description |
|---|---|---|
| `id` | bigint PK | Auto-increment |
| `job_id` | varchar | RabbitMQ job ID |
| `operation` | varchar | `DISCONNECT` or `RECONNECT` |
| `status` | varchar | `PENDING`, `SENT`, `RETRY`, `DEAD` |
| `meter_count` | int | Number of meters in batch |
| `meter_ids` | jsonb | Array of meter IDs |
| `meter_job_ids` | jsonb | Array of `meter_rcdc_jobs.id` |
| `request_payload` | jsonb | Full `MeterJobRequest` snapshot |
| `rule_snapshot` | jsonb | Active rules at time of publish |
| `created_by` | varchar | User |
| `client_id` | varchar | Client |
| `attempt_count` | int | Retry count |
| `last_attempt_date` | timestamp | Last retry time |
| `next_retry_date` | timestamp | Next eligible retry time |
| `error_message` | text | Last error |
| `sent_date` | timestamp | When successfully sent |

### `mta.disconnect_rules`
| Column | Type | Description |
|---|---|---|
| `id` | bigint PK | |
| `rule_type` | varchar | Rule category (see table above) |
| `payload_text` | varchar | Text value (window, day name, hierarchy, client ID) |
| `payload_date` | date | Date value (holidays) |
| `payload_value` | numeric | Numeric limit |
| `is_active` | boolean | Only active rules are evaluated |
| `rule_priority` | int | Evaluation order (lower = first) |

### `master.meters`
| Column | Used For |
|---|---|
| `meter_id` | Join key from `mdas.meter_rcdc_jobs.meterid` |
| `network_hierarchy` | Matched via `ILIKE '%' || rule.payload_text || '%'` |
| `official_hierarchy` | Matched via `ILIKE '%' || rule.payload_text || '%'` |

---

## Concurrency & Safety

- **`pg_advisory_xact_lock(hashtext('RCDC-DISCONNECT-DAILY'))`** — serialises daily quota checks across multiple scheduler instances.
- **`FOR UPDATE SKIP LOCKED`** — prevents two workers from claiming the same job row.
- **`[DisallowConcurrentExecution]`** on all Quartz jobs — prevents overlapping ticks within the same process.
- Daily limit queries count `jobstatus IN (0, 2)` so retrying jobs still consume quota and cannot be double-counted.

---

## Deployment

### Prerequisites
- .NET 8 Runtime
- PostgreSQL 14+
- RabbitMQ 3.x

### Steps
```bash
# 1. Publish
dotnet publish -c Release -o ./publish

# 2. Set config path in .env
echo "CONFIG_BASE_PATH=/opt/mdm/odr/configs" > publish/.env

# 3. Copy JSON configs to CONFIG_BASE_PATH
cp databaseConfig.json messageBrokerConfig.json ODRJobConfig.json mdasBridgeApiConfig.json /opt/mdm/odr/configs/

# 4. Run
dotnet Genus.MDM.ODR.Controller.dll
```

### As a systemd service (Linux)
```ini
[Unit]
Description=MDM ODR Controller RCDC Scheduler
After=network.target

[Service]
WorkingDirectory=/opt/mdm/odr
ExecStart=/usr/bin/dotnet /opt/mdm/odr/Genus.MDM.ODR.Controller.dll
Restart=always
RestartSec=10
Environment=DOTNET_ENVIRONMENT=Production

[Install]
WantedBy=multi-user.target
```

### As a Windows Service
```powershell
sc.exe create "MDM-ODR-Controller" binPath="dotnet D:\Services\odr\Genus.MDM.ODR.Controller.dll" start=auto
sc.exe start "MDM-ODR-Controller"
```

---

## Logging

Logs are written to:
- **Console** — structured output
- **`logs/odr_YYYYMMDD.log`** — rolling daily, 30-day retention

Key log events:
| Event | Level | Message |
|---|---|---|
| Scheduler started | Info | `RCDC Scheduler started. BasePath=...` |
| Job rejected by rule | Info | `Disconnect rejected. RecordId=... Reason=...` |
| Publish success | Info | `Disconnect published. JobId=... MeterCount=...` |
| Publish failure | Error | `Disconnect publish failed → status=2. JobId=...` |
| Reconnect cancels disconnect | Info | `Cancelled N DISCONNECT job(s) for meter M` |
| Retry success | Info | `Disconnect retry successful. JobId=...` |
| Retry window expired | Info | `Retry window expired. JobId=...` |
| Fatal startup error | Fatal | `RCDC Scheduler failed to start.` |

---

## Dependencies

| Package | Version | Purpose |
|---|---|---|
| `Quartz` | 3.13.1 | Job scheduling |
| `Quartz.Extensions.Hosting` | 3.13.1 | Hosted service integration |
| `Dapper` | 2.1.35 | Micro-ORM for PostgreSQL |
| `Npgsql` | 9.0.2 | PostgreSQL driver |
| `Newtonsoft.Json` | 13.0.3 | JSON serialisation |
| `Serilog.AspNetCore` | 8.0.3 | Structured logging |
| `Serilog.Sinks.File` | 6.0.0 | File sink |
| `DotNetEnv` | 3.1.1 | `.env` file loader |
| `Microsoft.Extensions.Hosting` | 8.0.1 | Generic host |

---

## Change History

| Version | Date | Change |
|---|---|---|
| 1.0.0 | Initial | Basic RCDC scheduler |
| 1.1.0 | — | Added 8-rule disconnect policy engine |
| 1.2.0 | — | Outbox pattern with `synclogs_odr`, advisory lock, retry |
| 1.3.0 | — | Status=2 on RabbitMQ failure + 3-day retry window; status=3 on RECONNECT cancellation; fixed window/weekend/holiday to use `DateTime.Now` |
| 1.4.0 | — | `rules.Count==0` returns Allowed (open policy); retry path uses full `EvaluateAsync` instead of manual window check; `is_active=false` correctly skips individual rules |
