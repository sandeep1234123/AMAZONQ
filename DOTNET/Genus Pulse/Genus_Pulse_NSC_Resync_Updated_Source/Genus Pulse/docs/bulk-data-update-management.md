# Bulk Data Update Management

## Executive summary

The Operations UI now provides a permission-guarded bulk-update workflow for
uploading XLS, XLSX, and CSV files, validating records against selected seed
databases, applying configured updates in batches, exporting reports, and
requesting guarded rollback. Application-owned staging, change, and audit
records are stored in `assetpulse` on the selected API profile's Default
database. Target rows are updated in the configured seed's MDMS database; KNO
updates also update the related Consumer database.

The implementation adds mappings for tariff-category, KNO, and
consumer-number updates. It does not automatically create missing consumer or
meter records. A `generic-field` type is seeded as a placeholder, but an
approved DBA mapping is required before it can process records. Database
scripts have not been applied by this change; deployment and live database
verification remain separate gated activities.

## Current implementation and gaps

| Area | Implemented | Remaining gate or limitation |
|---|---|---|
| UI | Operations menu, update type, seed selection, file upload, validation/execution flow, progress refresh, audit, exports, rollback | Validate with role-specific accounts and representative browser flows |
| File handling | XLS/XLSX/CSV; streaming Excel reader; up to 300,000 data rows; 100 MB request limit | Larger files must be split; verify memory, proxy, and hosting limits under load |
| Mappings | Tariff by consumer/meter; KNO by meter; consumer number by consumer/meter | Generic updates require a reviewed configuration row; no mapping editor UI |
| Validation | Blank values, duplicate match values, missing/ambiguous targets, existing tariff code, unique new values, linked Consumer KNO checks | Validate destination type/length constraints and other business-specific tariff rules before production |
| Execution | Configurable batch sizes; staging; parameterized bulk updates; before-images; batch-level status and audit | Runs synchronously within the API request; a durable background worker is recommended before sustained maximum-volume production use |
| KNO cross-database writes | Independent database transactions with compensation and explicit partial-failure state | PostgreSQL has no distributed transaction here; failure injection tests against isolated databases are required |
| Rollback | Before-image based; updates only when current values still match the batch's written values; records conflicts | Requires operational review and rehearsal; unresolved cross-database partial failures are blocked for manual handling |
| Access control | Permission policies for read/upload/execute/rollback; production writes restricted to Administrators | Configurable approval workflow is not implemented |
| Observability | Batch counters, status, processing time, row audit, error messages, reports | Add retention enforcement, alerting, throughput/latency telemetry, and operational dashboards |

## Recommended architecture

```mermaid
flowchart LR
    U[Operations UI] -->|JWT + profile| API[ASP.NET Core API]
    API -->|Upload and validation| ST[(assetpulse staging)]
    API -->|Batch updates| MDMS[(Seed MDMS public tables)]
    API -->|KNO changes| CON[(Seed Consumer public tables)]
    API -->|Before-images and audit| ST
    API -->|Status, reports, rollback| U
    ST --> OBS[Audit and operational monitoring]
    MDMS --> OBS
    CON --> OBS
```

The active login profile's Default connection hosts `assetpulse` records. Seed
profile IDs are resolved server-side by the API; clients never provide
connection strings. Operational target identifiers come from
`bulk_update_master`, are restricted to `public`, checked against a strict
identifier pattern, and quoted. Workbook values are always parameters and are
never treated as SQL.

## User workflow

1. Select update type, match type, one or more seeds (or select all), and batch
   size.
2. Upload the generated template or a compatible operations workbook.
3. Validate; review totals and failure/duplicate audit entries.
4. Execute only after reviewing validation. Production requires the
   Administrator role.
5. Monitor current/total batch values and final counts; export execution,
   failure, duplicate, or audit reports.
6. If needed, request rollback by batch ID. A row is restored only if its
   current target value still equals the new value written by the batch.

For each selected seed, the input file is validated and applied independently.
Missing matches are recorded as failures; automatic seeding is disabled.

## API specification

All endpoints require an authenticated bearer token. Permission policy is
listed per route. Data operations use the current profile context and
server-side profile catalog.

| Method and route | Purpose | Permission |
|---|---|---|
| `GET /api/bulk-update/types` | Active update types and match choices | `bulkupdate:read` |
| `GET /api/bulk-update/seeds` | Configured target seed options | `bulkupdate:read` |
| `POST /api/bulk-update/upload` | Multipart upload and staging | `bulkupdate:upload` |
| `POST /api/bulk-update/validate` | Validate staged batch | `bulkupdate:upload` |
| `POST /api/bulk-update/execute` | Execute validated batch | `bulkupdate:execute`; Administrator for production |
| `GET /api/bulk-update/status/{batchId}` | Current counters and progress | `bulkupdate:read` |
| `GET /api/bulk-update/audit` | Filtered, paginated row audit | `bulkupdate:read` |
| `GET /api/bulk-update/template` | Download XLSX template | `bulkupdate:read` |
| `GET /api/bulk-update/report/{batchId}/{reportType}/{format}` | Audit/execution/failure/duplicate export; CSV or XLSX | `bulkupdate:read` |
| `POST /api/bulk-update/rollback` | Conditional rollback by batch ID | `bulkupdate:rollback`; Administrator for production |

Uploads use `multipart/form-data`: `file`, `updateTypeId`, `matchType`,
`targetProfileIds[]`, and `batchSize`. Batch size must be 500, 1000, 2000,
5000, or 10000 (default 1000). The request size cap is 100 MB. Example requests
are in [BulkUpdate.http](../src/GenusPulse.API/BulkUpdate.http).

## Excel template and rules

| Column | Meaning |
|---|---|
| Match Type | Configured match identifier or label, e.g. Meter Number |
| Existing Value | Current KNO, consumer number, or meter number |
| New Value | Replacement value |
| Remarks | Optional operator context |

Configured field aliases also accept the supplied operations workbooks'
recognized header names. The parser ignores sheets without compatible headers.
An unrecognized match type is staged as a row-level validation failure rather
than being silently applied.

| Update type | Match criteria | Target and action |
|---|---|---|
| Tariff Category | Consumer Number | `MDMS.public.meterinstallation.trffctgry` |
| Tariff Category | Meter Number | `MDMS.public.meterinstallation.trffctgry` |
| KNO | Meter Number | `MDMS.public.meterinstallation.consumno` plus `Consumer.public.consumer.kno` |
| Consumer Number | Consumer Number | `MDMS.public.meterinstallation.consumno` |
| Consumer Number | Meter Number | `MDMS.public.meterinstallation.consumno` |

Validation includes duplicate input keys, blank values, missing or ambiguous
matches, known tariff values, unique new-value constraints where configured,
and linked Consumer KNO checks. Target writes repeat critical match checks
inside transactions to reduce validation-to-execution race risk.

## Database design

| Table | Responsibility |
|---|---|
| `assetpulse.bulk_update_type` | Configurable update type labels and active state |
| `assetpulse.bulk_update_master` | Approved match/update table and column mappings, aliases, and validation rules |
| `assetpulse.bulk_update_batch` | File, actor, target profiles, batch size, state, aggregate counters, timing, and last error |
| `assetpulse.bulk_update_row` | Per-seed staged input, source/validation errors, and process state |
| `assetpulse.bulk_update_change` | Target before/after values and rollback/compensation state |
| `assetpulse.bulk_update_audit` | Per-row execution/validation outcome and report data |

Indexes cover batch status and batch/profile/row lookups, audit filtering, and
change lookup. Batch/row/change records are not automatically expired; agree
on retention and archival with the DBA and compliance owner before rollout.

### Transaction and rollback model

Single-database updates save before-images, apply one parameterized bulk update
per batch, and then record success. KNO update uses separate MDMS and Consumer
transactions because they are separate databases. If only one commit succeeds,
the implementation attempts compensation and records either a failed or
partial-failure change state. Partial failures are not represented as fully
successful and block normal rollback until manual review.

Rollback reads stored before-images and applies each restoration only when the
current value still matches the batch's new value. Missing or changed rows are
marked `RollbackConflict`; the batch is reported as `PartiallyRolledBack` when
any conflict remains. Conflict records may be retried after review.

## Processing and performance

Input is staged in chunks of 1,000 rows, independently for each selected seed.
Execution uses a configurable batch size from 500 to 10,000 and updates status
counters for progress. SQL values are parameterized; only validated
configuration identifiers are interpolated.

Current execution is synchronous in the API request and progress is polled by
the UI concurrently. This is acceptable only after measured timeout and
throughput testing in the actual hosting path. For reliable long-running
300,000-row production workloads, the next architecture step is a durable job
worker that claims persisted batches, exposes `Queued`/`Executing` states, and
recovers safely after process restart. Do not claim production-scale readiness
until tested with representative data and cross-database failure injection.

## Audit, security, and operational monitoring

The bulk audit contains batch ID, profile/database, source file, update type,
row/match value, old/new values, actor, timestamp, status, remarks, and error.
Do not add raw authentication tokens, passwords, unrestricted request bodies,
or connection strings. Restrict audit access to authorized roles and protect
the database and exported reports as sensitive operational data.

Recommended operational KPIs:

- uploaded rows and bytes by update type/profile;
- validation pass/fail/duplicate ratio;
- rows and batches per minute; time per batch and whole execution;
- pending duration, API request duration, timeout/error count;
- target database connection failures, pool saturation, locks/deadlocks, and
  transaction rollback/compensation count;
- rollback conflicts and partial failures requiring manual review;
- audit-table growth, index size, and oldest retained batch.

Use the platform's OpenTelemetry/Serilog pipeline for API traces and errors.
Correlate requests and logs with the existing correlation ID; add batch ID and
profile ID as structured properties. Alert on any `PartialFailure`, repeated
database connection failures, stuck `Executing` batches, and growing rollback
conflict counts. Apply retention through an approved database/archive policy,
not ad hoc application deletion.

Security gates include JWT authorization, permission policies, production
Administrator restriction, strict server-side profile resolution, safe file
extensions, request-size cap, configured SQL identifiers, and parameterized
values. Before expanding configured mappings, review the target table/column,
data classification, match uniqueness, approval, validation, and rollback
behavior.

## Rollout plan, effort, and risks

| Priority | Work | Estimate |
|---|---|---:|
| High | DBA review, backup, apply schema/seed/index scripts in non-production, verify privileges and target mappings | 1-2 days |
| High | API/UI role tests; representative uploads, validation, execution, export, and rollback rehearsal | 2-4 days |
| High | Load and timeout tests at 10k, 100k, and 300k rows; cross-database failure injection | 3-5 days |
| High | Add durable worker/recovery if API timeout or process-restart tests fail | 4-8 days |
| Medium | Add destination type/length/domain-specific validation and configurable approval workflow | 3-6 days |
| Medium | Add retention/archive job, operational dashboards, alerts, and runbooks | 3-5 days |
| Low | Add authorized mapping-management UI and release notes/change history | 3-5 days |

Effort estimates are engineering days and exclude waiting for access, DBA
approvals, test data, and deployment windows.

| Risk | Rating | Mitigation |
|---|---|---|
| Long synchronous request times out or is interrupted | High | Load-test end-to-end; move execution to a durable worker before broad production use |
| Cross-database commit/compensation is not atomic | High | Failure-injection rehearsal, reconciliation report, manual review workflow |
| Incorrect mapping or source workbook header | High | DBA-reviewed configuration, downloadable template, preview validation and dry-run |
| Rollback overwrites unrelated newer data | High | Compare current and recorded new values; retain conflicts without overwrite |
| Sensitive exports or audit records are exposed | High | Role restrictions, secure transport/storage, export handling policy, retention controls |
| Duplicate update IDs target multiple records unexpectedly | Medium | Uniqueness validation and per-mapping match cardinality policy |
| Staging/audit growth affects database performance | Medium | Capacity monitoring, partition/archive policy, measured indexing |

## Deployment and rollback plan

1. Review mappings and permissions with the DBA and operations owner.
2. Back up the target Default database and apply SQL scripts in documented
   order in a non-production environment.
3. Deploy the API/UI build with feature permissions initially limited to a
   small administrator group.
4. Test template, source workbooks, all validation paths, batch execution,
   exports, conditional rollback, failure compensation, and restart behavior.
5. Run representative volume tests and verify API gateway/proxy limits.
6. Enable production execution only for Administrators after sign-off; require
   a second-person operational review even though application-level approval
   workflow is not yet available.
7. Roll back application deployment through the normal release process. Data
   changes must use the batch rollback flow only after reviewing current-value
   conflicts; database schema rollback is a DBA-led migration, not an
   application action.
