# Genus Pulse — Enterprise Platform Audit

**Assessment date:** 8 December 2026  
**Assessment type:** Static source and repository review  
**Status:** Recommendations, not a compliance certification or production-readiness approval

> **Implementation follow-up:** The current-state findings below describe the repository when assessed. Subsequent API/UI changes added salted password hashing with gradual legacy rehash, explicit meter-installation permissions, allowlist-based CORS, request correlation/request logging, version metadata, optional OpenTelemetry OTLP traces/metrics, and DBA-only database provisioning. See the follow-up section for exact boundaries and remaining roadmap items.

## 1. Executive summary

Genus Pulse is a React single-page application backed by an ASP.NET Core API and PostgreSQL. The backend is organized as a layered application (API, Application, Domain, Infrastructure, SharedKernel), not as independently deployed microservices. It uses Dapper/Npgsql for data access and includes a Quartz-based consumer-sync scheduler. The repository provides useful feature-specific audit records for selected operations, but does not show a consistent, end-to-end audit, telemetry, release-versioning, or operational-monitoring platform.

The most urgent issue is authentication: the current login implementation compares a supplied password directly with the stored `login_password`. The repository documentation also warns about fixed development bootstrap credentials. Treat password hashing and bootstrap remediation as a release blocker. Other high-priority items are restricting anonymous database-profile initialization, narrowing permissive CORS, enforcing resource-level permissions consistently, moving credentials to managed secret storage and rotating any credentials exposed in configuration examples, and making audit writes atomic with business changes.

Start with security and reliable correlation/audit foundations, then add centralized traces, metrics, and logs, database monitoring, version/build metadata, and deployment controls. Avoid splitting the modular backend into microservices just to satisfy an audit checklist. First enforce module boundaries and isolate a worker only if scheduler scaling or availability requires it.

### Management decisions requested

1. Assign an owner and deadline for the authentication and anonymous-initialization release blockers.
2. Select one supported observability platform (for example, Azure Monitor/Application Insights or an OpenTelemetry-compatible Grafana stack) and set retention/data-residency requirements.
3. Confirm production database topology, PostgreSQL versions, service-level objectives, compliance obligations, and the operations/incident system of record.
4. Approve an API lifecycle policy and a deployment strategy with rollback ownership.

## 2. Scope, evidence, and limitations

Reviewed repository code and documentation for the frontend, API, application/domain/infrastructure layers, authentication and authorization, database scripts, audit and communication tables, scheduler, and build/deployment assets. The findings below are based on source evidence, not a live penetration test or production inspection.

**Evidence boundaries**

- PostgreSQL is evidenced by Npgsql, SQL scripts, and database access patterns. Database server versions, hosts, runtime health, query plans, production data volume, and actual table inventory cannot be established from the repository.
- Eighteen database profile definitions are present in API configuration. This does not establish how many databases are deployed or reachable.
- No production database was contacted, and no production writes or configuration changes were performed.
- No infrastructure/deployment manifests or CI pipeline definitions were found in the repository paths reviewed. External deployment systems may exist.
- The notification bell is present in the UI, but a notification service/engine was not identified in the reviewed application code.
- The repository's HLD is dated and should not be treated as an authoritative description of the latest scheduler or application behavior.
- Compliance alignment below is a design recommendation. It does not certify ISO 27001, SOC 2, GDPR, or OWASP conformance.

## 3. Current architecture and state

### 3.1 Current architecture

```mermaid
flowchart LR
  User[User browser]
  UI[React 18 SPA / Vite]
  API[ASP.NET Core 8 API]
  APP[Application / Domain / Infrastructure layers]
  DB[(PostgreSQL databases)]
  Q[Quartz scheduler\nin-memory job store]
  Files[Console and rolling file logs]
  User --> UI
  UI -->|HTTP API + bearer token| API
  API --> APP
  APP -->|Dapper / Npgsql| DB
  API --> Q
  Q --> APP
  API --> Files
```

The profile ID is selected by the user interface and resolved server-side to configured connection-string keys. The profile is then bound to the JWT and used for request database routing. Connection strings should remain server-side.

### 3.2 Component assessment

| Area | Verified current state | Gap / consequence |
|---|---|---|
| Frontend | React 18/Vite SPA, permission-driven navigation and route checks; package version is `1.0.0`. Auth state/token is persisted in browser storage. | No observed global frontend error telemetry or deployment/build/environment footer. Browser-held bearer tokens increase exposure to script injection. |
| API | ASP.NET Core 8; layered projects; controllers use permission policies in many areas. Swagger describes `v1`; `/api/v1/mi` is versioned while many other routes are not. | No consistent API version contract, deprecation lifecycle, or observed API change/release process. |
| Authentication | JWT bearer authentication; token lifetime is eight hours. Password comparison is plaintext in `AuthCommands.cs`. Logout is client-side; no server-side session/revocation mechanism was found. | Critical credential-storage issue; no demonstrated MFA, refresh/revocation, or session event trail. |
| Authorization | Role/permission policies and frontend permission gating exist. | UI checks are not a security boundary. `MeterInstallationController` has class-level `[Authorize]` but no action-level permission policy; ensure endpoint permissions are explicit and resource-scoped. |
| Database profile API | Profile listing and initialization actions are marked `[AllowAnonymous]` in `DatabaseProfilesController.cs`. | Anonymous initialization can trigger database initialization; restrict initialization to a privileged, deployment-controlled path. |
| CORS | API configuration allows any origin, header, and method. | Unnecessarily broad browser access; use explicit trusted origins and methods, with environment-specific policy. |
| Data layer | PostgreSQL, Dapper, and Npgsql. SQL scripts create app-owned tables/routines in `assetpulse`, while using existing operational/source tables in `public`. Reporting views are also defined in `public`. | Actual server version, schema drift, migration history, and runtime access controls are unknown. |
| Audit | Feature-specific audit tables cover selected role, NSC/UBS, inventory, and consumer-sync operations. | No common event contract; login/logout, session expiry, API access, exports, user changes, and many configuration/workflow events are not comprehensively represented. |
| Logging | Serilog console and rolling daily files; exception middleware logs failures and returns a generic error envelope. | No observed distributed trace/correlation propagation, centralized log/metric backend, standard redaction policy, or documented retention controls. |
| Scheduling | Quartz jobs are configured with an in-memory, nonpersistent, nonclustered job store; schedule settings and last-run state persist in PostgreSQL and are reloaded at startup. | Multiple API replicas can run the same schedule. A process restart can interrupt an in-flight job; no distributed single-run guarantee is evidenced. |
| Notifications | No notification engine identified in the reviewed code. | No delivery status, retry, provider abstraction, or notification audit trail is evidenced. |
| API/UI release metadata | Frontend package version exists; no API semantic version/build metadata or UI deployment footer was found. | Operators cannot reliably connect a reported defect to a deployed build from the UI/API alone. |
| CI/CD and hosting | No Docker/Kubernetes/IaC/pipeline files matched the repository scan. | Blue/green, one-click rollback, deployment history, and secret-injection practices cannot be verified from this repository. |

### 3.3 Database inventory and observability boundary

| Item | Repository evidence | Runtime confirmation required |
|---|---|---|
| Database engine | PostgreSQL via Npgsql and PostgreSQL-specific SQL | Server version, topology, HA/replication, extensions, and maintenance policy |
| Database profiles | 18 configured profile IDs, with Default/Consumer/MDMS aliases represented in configuration | Which profiles are enabled and what databases each deployment actually uses |
| Application schema | `assetpulse` is created for app-owned tables and routines; existing operational/source tables are not moved from `public`. `assetpulse.meter_installation` is distinct from legacy `public.meterinstallation`. Reporting views are defined in `public`. | Full production table/relationship inventory, row counts, data-growth rate, and schema drift |
| Views/routines | Scripts define reporting views and database routines, including `sp_get_dashboard_overview` and inventory-related routines | Installed definitions, invocation frequency, runtime cost, and permissions |
| Triggers/jobs | No application trigger DDL or database-native scheduled-job inventory established by reviewed scripts | Inspect target databases read-only with DBA approval |
| Transactions | Several write flows use transactions for business updates and operation-specific audit rows; other role operations perform mutation and audit as separate calls | Verify all write paths, transaction isolation, rollback behavior, retries, and concurrent execution |
| Monitoring | Index definitions exist in `database/03_indexes.sql` | Slow statements, locks/deadlocks, failed queries, pool saturation, replication lag, storage, and transaction rates |

The SQL scripts should be applied through a reviewed, versioned migration process. `03_indexes.sql` adds indexes to both app-owned `assetpulse` tables and existing `public` source tables. Scripts that alter existing `public` objects need a pre-deployment compatibility review, backup, least-privilege execution role, and rollback plan.

## 4. Gap analysis

| Priority | Gap | Evidence / impact | Recommended outcome |
|---|---|---|---|
| High | Plaintext password storage/comparison | `AuthCommands.cs` compares credentials directly; compromise exposes reusable passwords. | Salted adaptive password hashing, safe migration/reset process, and tests for registration/login/change-password. |
| High | Anonymous database initialization | `[AllowAnonymous]` database profile initialization route can cause DB setup actions. | Remove public access; require privileged authorization and preferably perform provisioning only via deployment/DBA workflow. |
| High | Secrets lifecycle | Database credentials and signing keys must not live in source or browser configuration; credentials were supplied in the conversation. | Rotate exposed credentials, use a managed secret store, restrict DB roles, and scan Git history/artifacts for accidental inclusion. |
| High | Inconsistent authorization | Some controllers/endpoints rely only on authentication; frontend menu/route guards are not enforcement. | Inventory every route; require explicit permission policies and object-level checks; deny by default. |
| High | Broad CORS | `AllowAnyOrigin/Headers/Methods` expands browser origin access. | Explicit allowlist, minimal methods/headers, and integration tests for expected origins. |
| High | Audit completeness and integrity | Feature-specific schemas differ; role mutations and role audit calls are separate operations. | Shared audit contract; write business audit in the same DB transaction or reliable transactional outbox. |
| High | Scheduler multi-instance safety | Quartz in-memory/nonclustered store does not coordinate replicas. | Quartz persistent clustered store or distributed lease/idempotency mechanism; define duplicate/retry semantics. |
| Medium | No unified observability | File/console logs without end-to-end trace context or observed metrics backend. | OpenTelemetry instrumentation and one centrally operated backend with alert ownership. |
| Medium | Sensitive payload exposure | `communication_log` contains request/response payload text; payload endpoint is available. | Redact/minimize payloads, apply access controls, retention limits, and access audit. |
| Medium | Unversioned API surface | Only some routes have `/v1`; Swagger alone is not a compatibility contract. | Formal semantic API versioning and deprecation policy; generated OpenAPI per supported version. |
| Medium | Build/deployment traceability | No build number/release date/environment in UI/API; no pipeline evidence found. | CI-generated build metadata, deployment record, UI footer, and health/build endpoint. |
| Medium | DB operational visibility | Source contains index scripts but no demonstrated DB telemetry. | PostgreSQL exporter/managed DB metrics, query-statistics review, alerts, and dashboards. |
| Medium | No complete session lifecycle | Eight-hour stateless JWT; logout only clears client state. | Shorter access tokens, revocation/refresh strategy, login/session audit events, and failed-login controls. |
| Low | Notification capability unclear | No implementation identified; static UI bell is not evidence of delivery. | Confirm product requirement; if needed, build asynchronous notification service with outbox and delivery audit. |

## 5. Audit logging design

### 5.1 Event coverage matrix

Use business/security audit events for meaningful actions, not as a substitute for diagnostic request logs. Every event should include the common envelope below, with unavailable fields explicitly null rather than fabricated.

| Event name | Module | Capture point | Old/new value requirement |
|---|---|---|---|
| `auth.login.succeeded` / `auth.login.failed` | Authentication | Login handler after outcome | No password or token; include safe failure category |
| `auth.logout` / `auth.session.expired` | Authentication | Logout/revocation/session lifecycle | Session identifier or token JTI hash only |
| `auth.role.changed` / `auth.permission.changed` | Access control | Role/permission command, in same transaction | Permission keys and role identifiers; avoid unrelated user data |
| `user.created` / `user.updated` / `user.deactivated` | User administration | User command | Allowlisted changed fields; never password/hash/token |
| `masterdata.created` / `masterdata.updated` / `masterdata.deleted` | Master data | Domain command/repository boundary | Before/after JSON for approved fields, or field-level diff |
| `configuration.updated` | Configuration | Validated config management command | Redacted before/after; never secrets |
| `record.created` / `record.updated` / `record.deleted` | Business modules | Business write transaction | Entity type/key and relevant diff |
| `file.uploaded` / `file.downloaded` / `export.generated` | File/export | Upload/download/export handler | File/export ID, classification, size; not file contents |
| `workflow.state.changed` / `workflow.approved` / `workflow.rejected` | Workflow | State transition command | Previous/new state, actor, reason where required |
| `integration.requested` / `integration.completed` / `integration.failed` | Integration | Integration/outbox boundary | Target, operation, status, duration, redacted payload reference |
| `scheduler.run.started` / `scheduler.run.completed` / `scheduler.run.failed` | Scheduler | Job lifecycle | Job/profile IDs, trigger, counts, duration, outcome, exception category |
| `system.exception` | Platform | Exception middleware/background worker | Correlation IDs, sanitized error classification; detailed stack in restricted diagnostic logs |

### 5.2 Common event envelope

Recommended fields:

| Field | Type / rule |
|---|---|
| `event_id` | UUID generated once; immutable |
| `occurred_at` | UTC timestamp from server clock |
| `event_name`, `module_name`, `schema_version` | Stable, documented event vocabulary and version |
| `actor_user_id`, `actor_role_ids` | Nullable for system/anonymous events; capture effective role context |
| `source_ip`, `user_agent`, `device_id` | Capture only where lawful and useful; normalize/truncate; avoid fingerprinting beyond policy |
| `request_id`, `correlation_id`, `trace_id` | Propagate across browser/API/job/integration; W3C trace context for trace IDs |
| `entity_type`, `entity_id`, `action` | Business object affected |
| `old_value`, `new_value` | JSONB allowlisted diff; redact secrets and sensitive personal data |
| `status`, `failure_code`, `exception_ref` | Success/failure and safe failure details; full stack trace belongs in restricted logs |
| `duration_ms`, `environment`, `service_version` | Operational context to connect action to deployment |

Do not store raw authorization headers, passwords, JWTs, signing keys, full SQL parameters, or unfiltered request/response bodies in audit events. Use a sanitized payload summary or secure, access-controlled reference when investigation requires a payload.

### 5.3 Proposed PostgreSQL schema

Illustrative design, not an applied migration:

```sql
CREATE TABLE assetpulse.audit_event (
    occurred_at       timestamptz NOT NULL,
    event_id          uuid        NOT NULL,
    event_name        text        NOT NULL,
    schema_version    smallint    NOT NULL DEFAULT 1,
    module_name       text        NOT NULL,
    actor_user_id     text,
    actor_roles       jsonb       NOT NULL DEFAULT '[]'::jsonb,
    source_ip         inet,
    user_agent        text,
    request_id        text,
    correlation_id    text,
    trace_id          text,
    entity_type       text,
    entity_id         text,
    action            text        NOT NULL,
    old_value         jsonb,
    new_value         jsonb,
    outcome           text        NOT NULL,
    failure_code      text,
    exception_ref     text,
    duration_ms       bigint,
    environment       text        NOT NULL,
    service_version   text,
    PRIMARY KEY (occurred_at, event_id)
) PARTITION BY RANGE (occurred_at);

-- Create bounded monthly partitions and indexes via reviewed migrations.
-- Use (occurred_at, event_id) as the partition-compatible primary key.
```

Index for common searches by `(actor_user_id, occurred_at DESC)`, `(event_name, occurred_at DESC)`, `(entity_type, entity_id, occurred_at DESC)`, and `correlation_id`. Add JSONB indexes only for demonstrated queries. Apply monthly partitioning, least-privilege insert/read roles, append-only controls, and tamper-evident archival where required. Restrict changes/deletes through database roles and record privileged audit access.

**Atomicity:** write the audit event in the same transaction as the business mutation. Where the destination is an external audit/SIEM system, write a transactional outbox row with the business change and publish asynchronously with idempotent event IDs. Monitor outbox lag and dead-letter/replay operations.

**Retention and archive:** establish retention by data class, jurisdiction, contractual obligations, and legal hold. A practical starting proposal for approval is 90 days searchable in the primary audit store, followed by encrypted, access-controlled archive for the policy-defined period; this is not a legal recommendation. Use lifecycle deletion only after legal/privacy review. Record archive retrieval and destruction. Avoid retaining network/device identifiers longer than the approved purpose requires.

**Search:** filter by time, actor, action/event, module, entity, status, request/correlation/trace IDs, and profile/environment. Provide role-limited UI access, export controls, pagination, immutable event IDs, and audited access to audit records.

## 6. Error logging and observability

### 6.1 Recommended event levels and fields

| Level | Standard |
|---|---|
| `DEBUG` | Development diagnostics only; never log secrets or unrestricted payloads. Disabled or sampled in production. |
| `INFO` | Lifecycle and successful business/operational milestones; avoid logging every high-volume success unless sampled. |
| `WARN` | Recoverable failure, retry, degraded dependency, validation abuse signal, or approaching threshold. |
| `ERROR` | Request/job/integration failed and needs investigation; include exception and trace linkage. |
| `CRITICAL` | Service-wide outage, data-integrity/security incident, or loss of critical processing; page the on-call owner. |

Structured records should carry timestamp, level, service/module, environment, service version, host/instance, request ID, correlation ID, trace ID, user ID where authorized, route template, HTTP status, duration, dependency name, safe error code, and exception stack for restricted diagnostics. Include SQL operation name/fingerprint and duration—not raw SQL parameters or secrets. Treat payload data as sensitive; use allowlists and centralized redaction.

### 6.2 Recommended implementation

1. Instrument ASP.NET Core, HttpClient, Npgsql, and Quartz with OpenTelemetry traces/metrics; propagate W3C `traceparent` and a validated request/correlation ID.
2. Add frontend error boundaries and browser telemetry with URL/query/token redaction. Avoid sending access tokens or user-entered sensitive values.
3. Keep business audit separate from logs. Send structured logs, traces, and metrics to a selected backend using an OpenTelemetry Collector or managed SDK/exporter.
4. Standardize exception mapping and request logging. Log route templates, not raw URLs with personal query parameters. Include safe response status and duration.
5. Add sampling and cardinality controls for traces/metrics; never use user IDs, raw URLs, or entity IDs as metric labels.
6. Add alerts with an owner, severity, runbook, and tested escalation path.

### 6.3 Platform options

| Option | Suitable when | Notes |
|---|---|---|
| OpenTelemetry + Azure Monitor/Application Insights | Azure hosting or Microsoft-centric operations | Low-friction integration; confirm data residency, retention, cost, and access model. |
| OpenTelemetry + Grafana (Prometheus/Mimir, Loki, Tempo) | Platform team operates a self-managed or managed Grafana stack | Flexible dashboards; requires ownership of storage, upgrades, access, and alert operations. |
| ELK/OpenSearch | Search-heavy log operations or existing Elastic estate | Strong log search; manage ingestion cost, mappings, retention, and sensitive-field controls. |
| Splunk | Existing enterprise SIEM/operations platform | Integrate security events and operational telemetry with clear cost and data classification. |

Choose one primary platform rather than duplicating all telemetry into every option. Export security-critical audit events to the organization’s controlled SIEM according to policy.

### 6.4 Support dashboards

- **Service overview:** availability from synthetic health probes; request rate; 4xx/5xx; p50/p95/p99 latency; saturation; deployment marker.
- **API routes:** success/failure and latency by route template/method; dependency failure; top sanitized exception codes.
- **Correlation/RCA:** search by request/correlation/trace ID across browser, API, DB dependency, scheduler, and integration.
- **Authentication/security:** login success/failure trends, lockouts, authorization denials, admin actions, token validation errors, unusual IP/device patterns (policy permitting).
- **Scheduler/integration:** run outcome, age of last success, queue/outbox lag, run duration, retry count, duplicate prevention, per-profile failures.
- **Audit:** critical changes by actor/module, failed privileged actions, audit-write/outbox failures, archive lag, and audit-store access.

## 7. Database monitoring design

### 7.1 Signals and KPIs

| Signal | KPI / alert suggestion |
|---|---|
| Query performance | Top statements by total time/calls; p95 duration by normalized query; query timeout rate; rows scanned vs returned |
| Slow queries | Count and rate above agreed duration thresholds; sample plan review for recurring offenders |
| Locking | Deadlocks, lock wait duration, blocked-session count and oldest blocker age |
| Connections | Active/idle/max connections, pool utilization/wait time, connection errors and connection churn |
| Transactions | Commit/rollback rate, long-running transactions, transaction duration, serialization/deadlock retry rate |
| Availability | Connection probe, failover/replica status, replication lag, backup age and restore-test result |
| Growth | Table/index/TOAST size, WAL growth, database growth rate, partition growth, archive storage |
| Failures | SQLSTATE/error counts by operation; migration failure; permission denial; timeout/cancellation |
| Data integrity | Scheduled reconciliation counts and failed constraints/validation checks |

Use PostgreSQL-native statistics (including `pg_stat_statements` where approved), provider metrics, and a least-privilege monitoring identity. Query plans should be sampled and reviewed under DBA controls; never collect full parameterized queries with sensitive values. Establish thresholds from a measured baseline rather than inventing static service limits.

### 7.2 Database dashboard

Show per database/profile: availability, connections and pool wait, query p50/p95, top normalized statements by total time, deadlocks, lock waits, transaction rollback rate, replication lag, storage/data growth, backup age, and errors. Add drill-down by application module and deployment version. Maintain a database owner, on-call contact, and incident/runbook link.

## 8. API governance and versioning

### 8.0 Route-family inventory

The following route families were identified from controller attributes. This is a source inventory, not evidence that every route is externally consumed; confirm the deployed OpenAPI document and consumer list before changing contracts.

| Route family | Representative operations | Versioning status |
|---|---|---|
| `/api/auth` | Login, change password, current user | Unversioned |
| `/api/dashboard` | Summary, status overview | Unversioned |
| `/api/database-profiles` | List profiles, initialize a profile | Unversioned; initialization currently marked anonymous |
| `/api/reports/consumer-sync-schedule` | Read/update schedule | Unversioned |
| `/api/reports/consumer-exception` | Report, export Excel/CSV, sync | Unversioned |
| `/api/assetpulse` | Dashboard, meters, hierarchy, Excel export | Unversioned |
| `/api/meter-inventory` | Search, Excel export, change to inventory | Unversioned |
| `/api/nsc-resync` and `/api/nsc-ubs` | Search and repush | Unversioned |
| `/api/v1/mi` | Meter-installation records, sync status/retry, payload, dashboard, hierarchy | Versioned route prefix (`v1`) |
| `/api/system` | Health and database-connection status | Unversioned |
| `/api/roles` and `/api/users` | Role/permission and user administration | Unversioned |

### 8.1 Version policy

- Adopt semantic API versions `v1.0.0`, `v1.1.0`, etc. for documented releases. Treat the URL/API contract version (for example `/api/v1`) separately from patch/build metadata.
- Breaking changes require a new major API version. Additive backward-compatible fields/endpoints may be minor releases; fixes and documentation-only changes are patch releases.
- Publish OpenAPI per supported API version and test generated clients/contract compatibility in CI.
- Maintain a deprecation register with owner, migration guide, notice date, sunset date, usage telemetry, and removal approval. Give consumers a published transition window.
- Keep release notes and API change records with each deployment. Do not rely on Swagger's display label as the complete versioning mechanism.
- Inventory all existing routes first; migrate unversioned endpoints compatibly rather than renaming them without a transition plan.

### 8.2 UI/API version display

Generate a build manifest during CI from a Git tag/commit and pipeline run:

```json
{
  "applicationVersion": "1.2.0",
  "buildNumber": "pipeline-run",
  "releaseDateUtc": "2026-12-08T00:00:00Z",
  "environment": "UAT",
  "commit": "short-sha"
}
```

Expose only non-sensitive metadata via a read-only `/api/version` endpoint and frontend static metadata; inject environment at deployment, not at compile-time in a way that leaks secrets. Display **Application Version**, **Build Number**, **Release Date**, and **Environment** in the UI footer/about panel. Add deployment ID and version to logs, traces, health response, and audit context.

### 8.3 Deployment and rollback

Implement a protected CI/CD path with build, unit/contract tests, dependency/security scans, artifact signing/provenance, approval gates, migrations, deployment, smoke tests, and release record. Support blue/green or canary only after verifying session/token behavior, DB compatibility, and external side effects. Use expand/contract database changes to allow rollback across mixed versions. Rollback must restore the prior application artifact and use a separately reviewed, safe DB rollback/forward-fix procedure; never promise automatic data rollback for irreversible changes.

## 9. Operational dashboard design

| Dashboard area | Recommended measures |
|---|---|
| Application health | Probe-based uptime; error rate; request rate; p50/p95/p99 response time; CPU/memory/thread-pool saturation; active deployment |
| API monitoring | Success/failure by route; 401/403/429/5xx; latency; dependency success and latency; top error codes |
| Database monitoring | Query performance, pool wait, connections, deadlocks, locks, slow-query rate, replication lag, storage and backup age |
| User/auth monitoring | Active authenticated sessions only if session tracking is implemented; failed logins, lockouts, token expiries, authorization denials |
| Audit monitoring | Critical changes, privileged actions, failed audit writes, event ingestion lag, retention/archive status |
| Scheduler/support | Last successful run, overdue jobs, retries, per-profile failures, outbox age; incidents open/resolved/RCA pending/repeat |

The repository does not evidence an incident/ticketing integration or durable active-session registry. “Open issues,” “resolved issues,” “RCA pending,” and “active users” require integration with an approved support system/session design; do not infer them from log counts.

## 10. Security and compliance recommendations

### Immediate controls

1. Replace plaintext password handling with salted adaptive hashing (Argon2id or a current approved PBKDF2 configuration), migrate/reset existing credentials safely, and remove fixed bootstrap credentials.
2. Rotate credentials disclosed in configuration examples. Move secrets to a managed store; keep distinct least-privilege DB identities per environment and database purpose. Add secret scanning to CI and repository history review.
3. Remove anonymous access to database initialization and validate every database profile server-side. Do not expose connection-string values.
4. Restrict CORS and add explicit permission policies at every API action; verify object-level authorization for requested records and exports.
5. Use TLS end-to-end; verify DB TLS and certificate validation in deployment configuration. Encrypt database disks/backups and restrict key access.
6. Add login throttling/lockout controls, secure password reset/change, shorter-lived access tokens, and a revocation/refresh strategy. Consider MFA for privileged users.
7. Review payload logging and payload retrieval. Redact, minimize, classify, encrypt, access-control, and expire payloads. Audit privileged reads/exports.
8. Use secure headers, CSRF controls where cookie authentication is introduced, strict content security policy, dependency scanning, and routine patching.

### Compliance mapping (directional)

| Framework | Relevant design alignment |
|---|---|
| OWASP ASVS / API Security Top 10 | Verify authentication, authorization, input validation, security logging, secrets, API resource controls, and secure configuration through a threat model and test evidence. |
| ISO/IEC 27001 | Map controls to the organization’s ISMS: access control, asset/data classification, logging/monitoring, supplier/deployment controls, incident response, and retention. |
| SOC 2 | Evidence logical access control, change management, monitoring, incident handling, backup/availability, and periodic access review; scope and audit period are organization-specific. |
| GDPR | Establish lawful purpose, minimization, retention/deletion, data-subject handling, processor/location controls, and privacy impact review for IP/device/audit identifiers. |

These are alignment areas, not a finding of compliance. Obtain security, privacy, legal, and DBA review before setting retention or collecting device/IP identifiers.

## 11. Recommended architecture

```mermaid
flowchart LR
  Browser[React SPA\nError boundary + minimal telemetry]
  Edge[Trusted ingress / TLS]
  API[ASP.NET Core modular API]
  Worker[Scheduler/worker\npersistent clustered store or lease]
  DB[(PostgreSQL\nbusiness data)]
  Outbox[(Transactional outbox)]
  Audit[(Partitioned append-only audit store)]
  OTel[OpenTelemetry Collector]
  Obs[Chosen observability backend\nlogs / traces / metrics / alerts]
  SIEM[Enterprise SIEM]
  CI[CI/CD\nsigned versioned artifacts]
  Browser --> Edge --> API
  API --> DB
  API --> Outbox
  Worker --> Outbox
  Worker --> DB
  API --> Audit
  Worker --> Audit
  API --> OTel
  Worker --> OTel
  Browser -. sanitized telemetry .-> OTel
  OTel --> Obs
  Audit --> SIEM
  CI -. deploy metadata .-> API
```

Keep the application modular unless measured deployment/availability needs justify independently scaling a worker or service. For scheduling, either use Quartz's supported persistent clustered store with carefully tested locking/misfire behavior, or implement an explicit distributed lease and idempotent execution; do not rely on per-process memory for singleton execution.

## 12. Implementation roadmap and effort

Estimates are **planning ranges**, not measured commitments. They assume one experienced engineer, existing repository access, and timely security/DB/operations review. Parallel work and production rollout may change elapsed time. “Person-days” exclude procurement and external vendor lead time.

| Phase / priority | Scope and exit evidence | Estimate |
|---|---|---:|
| 0 — High, immediate | Rotate exposed credentials; remove plaintext/fixed bootstrap password path; secure anonymous initialization; tighten CORS and action authorization. Security tests and reviewed secrets configuration. | 8–15 person-days |
| 1 — High | Define event taxonomy and schema; implement login/role/user/business/scheduler audit events; make audit transactional/outbox-backed; redaction and audit access controls. Verify event completeness with scenario tests. | 12–20 person-days |
| 2 — High | Add OTel traces/metrics/log correlation to API, Npgsql, Quartz, and UI; choose backend; dashboards and alert/runbook ownership. Demonstrate one trace across request, DB dependency, and scheduled job. | 10–18 person-days |
| 3 — High | Establish DB baseline/monitoring, backup/restore test, slow query/lock alerts, pool metrics, schema migration discipline, and scheduler multi-instance protection. | 8–15 person-days |
| 4 — Medium | Version API contracts, generated OpenAPI, compatibility/deprecation checks, build metadata endpoint/footer, release notes, deployment audit records. | 8–14 person-days |
| 5 — Medium | CI/CD gates, secret/dependency scanning, artifact provenance, approval workflow, staging smoke tests, canary/blue-green and rollback rehearsal. | 12–25 person-days |
| 6 — Medium/Low | Operational executive dashboard, incident/ticket integration, notification engine only if required, retention/archive automation and compliance evidence pack. | 10–20 person-days |

**Indicative total:** 68–127 person-days. This is a rough sum with overlap possible; it is not a committed schedule. Prioritize Phase 0 before production use.

## 13. Risk assessment

| Risk | Likelihood / impact | Mitigation |
|---|---|---|
| Credential theft/reuse from plaintext password storage or exposed secrets | High / Critical | Phase 0; rotate credentials; salted hashing; secret manager; restrict DB identities. |
| Unauthorized database initialization or cross-profile access | Medium / Critical | Remove anonymous provisioning; profile allowlist; authorization and security tests; audit profile selection. |
| Privileged actions lack complete/tamper-resistant evidence | High / High | Unified audit taxonomy, atomic writes/outbox, restricted append-only store, archive/access audit. |
| Duplicate or missed scheduled executions in multi-replica deployment | Medium / High | Persistent clustering or distributed lease; idempotency; run history/alerts; failure/restart tests. |
| Sensitive data leakage through logs or communication payloads | Medium / High | Redaction, field allowlist, restricted payload access, retention, audit reads. |
| Production incident cannot be correlated to a build/request | High / Medium | Trace/request IDs, build metadata, release markers, centralized search. |
| API change breaks consumers without warning | Medium / High | Version policy, contract tests, deprecation windows, release notes and usage telemetry. |
| Database migration causes outage or irreversible data change | Medium / Critical | Versioned migrations, backup/restore verification, expand-contract, staged rehearsal and rollback/forward-fix plan. |
| Compliance claims exceed evidence | Medium / High | Map controls to scope and evidence; independent security/privacy/legal review; do not claim certification from this assessment. |

## 14. Operational best practices and acceptance gates

- Every production release has an immutable artifact, Git commit/tag, build number, environment, approver, migration ID, release notes, and rollback owner.
- Every user-facing or scheduled operation can be followed using request/correlation/trace IDs without logging secrets or unrestricted payloads.
- Business mutations and their audit records are atomic or reliably outboxed; audit failures are observable and cannot silently turn a failed audit into an apparent successful operation.
- Every endpoint has a documented authentication and permission requirement; test both permitted and denied paths.
- Every scheduled job is idempotent, has a persistent run outcome, timeout/cancellation policy, retry limits, and duplicate-run prevention.
- Database and application retention, backup, archive, and restore policies are approved and exercised.
- Dashboards use measured service objectives and alerts with named owners/runbooks; no invented thresholds or unowned pages.
- Perform a threat model and security test before production rollout; keep OWASP/ISO/SOC 2/GDPR mapping evidence current with owners and review dates.

## 15. Source references

- [API startup, auth, CORS, logging, and Quartz registration](../src/GenusPulse.API/Program.cs)
- [Exception middleware](../src/GenusPulse.API/Middleware/ExceptionMiddleware.cs)
- [Database profile controller](../src/GenusPulse.API/Controllers/DatabaseProfilesController.cs)
- [Authentication commands](../src/GenusPulse.Application/Auth/Commands/AuthCommands.cs)
- [Role commands and audit calls](../src/GenusPulse.Application/Roles/Commands/RoleCommands.cs)
- [Meter Installation API authorization](../src/GenusPulse.API/Controllers/MeterInstallationController.cs)
- [Frontend auth store](../frontend/src/store/authStore.js)
- [Quartz schedule manager](../src/GenusPulse.API/Scheduling/ConsumerSyncScheduleManager.cs)
- [Quartz consumer sync job](../src/GenusPulse.API/Scheduling/ConsumerSyncScheduleJob.cs)
- [Database schema and routines](../database/01_schema_and_functions.sql)
- [Database indexes](../database/03_indexes.sql)
- [Database setup and secret guidance](../database/README.md)
- [Existing high-level design document](./HLD/GenusPulse_HLD.md)

## 16. Implementation follow-up

The following changes were made after the static assessment:

- New API-created users, bootstrap users, and password changes store salted PBKDF2-SHA256 hashes. A successful login verifies and rehashes a legacy plaintext value in `login_password`; users who have not logged in and accounts provisioned by the interactive SQL seed remain on the legacy representation.
- Meter-installation read actions require `metertracker:read`; retry requires the new `metertracker:execute` permission. The permission is seeded for administrators, not viewers.
- CORS no longer permits arbitrary origins, headers, and methods. Development defaults match the Vite server on port 3000; other environments need configured `Cors:AllowedOrigins` for cross-origin browser access.
- API requests now receive a validated `X-Correlation-ID`, which is returned in the response and included with request IDs in structured request logs. Request logs use route templates and omit request bodies/query strings.
- `GET /api/version` returns deployment metadata and the UI footer displays version, build, release date, and environment.
- The anonymous database initialization endpoint and login-triggered DDL were removed. The login UI still lists configured profile names; DBAs/deployment scripts provision `assetpulse` objects and the initial Administrator.
- OpenTelemetry instrumentation now captures ASP.NET Core/HTTP client traces and runtime/ASP.NET Core metrics. Set `OpenTelemetry__OtlpEndpoint` (or `OTEL_EXPORTER_OTLP_ENDPOINT`) to send OTLP data to Grafana Alloy/Collector. Existing Serilog console/file logs still require an agent such as Grafana Alloy to ship them to Loki.
- The database scripts now define `assetpulse.audit_event` and indexes; authenticated API requests are recorded with identity, role, IP/device, status, endpoint, request/correlation IDs, duration, and server. Request/response bodies and secrets are deliberately excluded. `audit:read` is Administrator-only by default; a separate Audit Log UI supports time/search filters and pagination.
- A separate System Logs UI queries Loki through the protected API using `Observability__Loki__BaseUrl` (and optional server-side token/tenant settings). When no URL is configured it reports that state explicitly. Loki log collection/shipping, dashboards, and storage retention remain deployment responsibilities.

These changes do not complete the full roadmap. Legacy password migration/reset, atomic business-level before/after audit events and an outbox, Grafana Alloy/Prometheus/Loki deployment and dashboards, database health/metrics dashboards, API deprecation/compatibility tooling, and CI/CD/rollback automation remain. The user selected DBA/deployment-only schema provisioning, Grafana/Prometheus/Loki with OpenTelemetry, and 20-day audit retention. No production CORS origins were provided, so non-development cross-origin requests remain denied until trusted origins are configured. Configure 20-day audit/log retention in the deployed storage systems; it is not enforced by the API.
