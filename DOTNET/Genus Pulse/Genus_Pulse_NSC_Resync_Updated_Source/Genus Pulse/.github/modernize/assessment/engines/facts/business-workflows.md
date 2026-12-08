# Core Business Workflows

Genus Pulse helps authorized operations staff inspect meter lifecycle data, return eligible meters to inventory, and request synchronization retries for NSC and UBS records. It also provides dashboard reporting and role-based access management.

## Domain Entities

| Entity | Service / Bounded Context | Description | Key Relationships |
|---|---|---|---|
| User, Role, Permission | Access Management | An operator identity and the roles and capabilities that govern its access | Users receive roles; roles receive permissions |
| Meter installation | Meter Operations | The application-side installation and synchronization record in `assetpulse` | Has communication attempts; distinct from the source record in `public.meterinstallation` |
| Communication log and retry log | Meter Synchronization | Per-system operation status and retry history for an application-side installation | Communication attempts belong to an installation; retries refer to a communication record |
| Source meter and installation records | Legacy Meter Data | Existing source records used for tracker reporting and inventory operations | Meter status, installation, old-meter, hierarchy, and related records are read or updated by workflows |
| Meter inventory audit | Meter Inventory | Request-level evidence of successful, skipped, or failed inventory changes | Each audit record is associated with a request and meter |
| NSC application and resync audit | NSC Resynchronization | A source NSC record whose WFM synchronization state can be reset, plus its audit entry | `public.newserviceconnection` changes are audited in `assetpulse.nsc_wfm_resync_audit` |
| UBS synchronization state and audit | UBS Repush | Source meter-installation synchronization state and a record of the reset operation | Source values are captured and audit entries are written in the same transaction |
| Dashboard metrics | Reporting | Derived lifecycle and synchronization counts presented to operators | Aggregated from application records and the unified public reporting view |

## Service-to-Domain Mapping

| Service | Domain Context | Owned Entities | External Dependencies |
|---|---|---|---|
| React frontend | Operator experience | Page state and authenticated session state | Genus Pulse API |
| `GenusPulse.API` | HTTP boundary and access control | HTTP request and response contracts | ASP.NET Core authentication, authorization, and middleware |
| `GenusPulse.Application` | Use-case coordination | Commands, queries, DTOs, and application validation | Repository interfaces and shared kernel |
| `GenusPulse.Domain` | Core application concepts | User, role, permission, dashboard, and meter-operation models | Shared kernel |
| `GenusPulse.Infrastructure` | Persistence and initialization | PostgreSQL repositories and database initialization | PostgreSQL through Npgsql and Dapper |
| PostgreSQL `assetpulse` schema | Application data and audit | Users, permissions, operational records, audits, and routines | Application services |
| PostgreSQL `public` schema | Existing source data and reporting | Meter, installation, hierarchy, NSC, and related source records | Existing source-system data and any external downstream consumers |

Genus Pulse is a single deployable application rather than a set of independently communicating microservices. `assetpulse` owns application tables and database routines; source-system tables remain in `public`. The API writes synchronization flags but does not directly call WFM or UBS delivery services. Any downstream processing is outside this repository.

## Primary Workflows

### Workflow 0: Select project and environment at login

1. The login page loads the API's configured project/environment profile labels. Local is preselected only in Development when its local connection is configured; Production requires an explicit selection.
2. The browser sends the selected profile ID with the login credentials. It never submits or receives a connection string.
3. The API validates the ID against its server-side allowlist, authenticates against that profile's application database, and includes the profile ID in the signed JWT.
4. Authenticated requests resolve connections from the token's profile ID. The selection is scoped to the request/user, so one user's environment cannot switch another user's database.
5. Administrators can view the selected profile's Default, Consumer, and MDMS connection statuses on the dashboard. The API returns status and latency only, not hostnames or credentials.

Business rules: unknown or unconfigured profile IDs are rejected; changing profiles requires a new login. The profile-status endpoint is administrator-only.

### Workflow 1: Dashboard and meter tracker

1. An authorized user opens the dashboard or meter tracker. The frontend calls the dashboard and tracker API routes with the current bearer token.
2. The dashboard loads its installation/synchronization summary and dynamic lifecycle counts. The status overview function aggregates the meter tracker reporting view against source meter statuses.
3. The tracker loads available L1-L5 hierarchy values, then submits search, status, date, install-type, and hierarchy filters to the API.
4. The repository applies parameterized filters to `public.v_meter_tracker_unified`, returning paged results. The unified view combines installed, inventory, and applicable old-meter records without moving the source tables.
5. An operator with export permission can request an XLSX using the same filter set. The API builds the workbook and returns it to the browser.

Business rules: result pages are limited to 200 rows; status and hierarchy filters are optional; export requires `metertracker:export` and is capped at 100,000 rows.

### Workflow 2: Review and change meters to inventory

1. An authorized user submits meter numbers for review. The application trims and de-duplicates input and rejects empty, invalid, or over-limit requests.
2. The repository reads meter, installation, old-meter, status, and related source records so the UI can show current status, linked records, and restrictions.
3. When the operator confirms the change, the API dispatches a command. The infrastructure opens a database transaction and calls `assetpulse.sp_change_meters_to_inventory`.
4. The procedure processes each meter against existing `public` source tables. Eligible records are cleaned up and marked Inventory; skipped records remain unchanged and receive an audit entry explaining the outcome.
5. The repository reads the audit outcomes in the same transaction and commits. If processing fails, it rolls back the business transaction, attempts to record failure audit rows separately, and rethrows the original error.

Business rules: requests must contain 1-1,000 unique meter numbers. A meter is skipped if its master record is missing, if it is SM-to-SM, or if it is missing from `public.meterinstallation` while present in `public.oldmeterdetails`; the latter case reports the latest `public.meterstatus` value. Successful changes and their audit records are committed together.

### Workflow 3: Request NSC WFM resynchronization

1. An authorized user searches source NSC applications by application ID.
2. The application trims and de-duplicates IDs, validates the request, and reads matching rows from `public.newserviceconnection`.
3. On repush, the repository starts a transaction, marks matching records as requiring synchronization, clears previous result fields, and inserts one `assetpulse.nsc_wfm_resync_audit` row for each updated application.
4. The transaction commits and the API returns the updated IDs and counts. The operation only marks records for downstream processing; it does not claim that WFM delivery has completed.

Business rules: at least one ID is required; at most 200 IDs are accepted; each ID is limited to 30 characters. Source updates and audit inserts share a transaction.

### Workflow 4: Reset UBS synchronization state

1. An authorized user selects consumer-number or meter-number search and submits identifiers.
2. The application trims and de-duplicates input, validates it, and searches `public.meterinstallation` using the selected identifier type.
3. On repush, the repository locks matching records, captures their prior synchronization values, resets remarks and date, sets the required flag, and writes audit rows.
4. Source updates and audit rows commit together; the API returns the request ID and update totals.

Business rules: at least one identifier is required; at most 200 values are accepted; values are limited to 50 characters. Only the chosen consumer or meter key is used for matching.

## Cross-Service Data Flows

The browser communicates only with the Genus Pulse API. The API and its repositories read and write the shared PostgreSQL database: application-owned objects live in `assetpulse`, while the legacy source data remains in `public`. Meter tracker results are composed by database views across meter, installation, hierarchy, and old-meter data; dashboard counts are computed from those reporting results.

NSC and UBS repush operations update synchronization state and write application-owned audit records transactionally. The NSC API response explicitly describes WFM delivery as asynchronous; no WFM or UBS worker, message broker, or direct service client was identified in this codebase. Availability or behavior of downstream processing therefore cannot be inferred from a successful API response.

## Business Workflow Sequence

The sequence below follows the meter inventory operation from review through commit or failure. The stored procedure and source tables participate within the same PostgreSQL database.

<!-- mermaid-checked: every participant uses `participant Id as "Label"`, no \n in aliases/messages/notes, every alt/opt/loop closed by end, no `:` inside any alias -->
```mermaid
sequenceDiagram
    participant Operator as "Authorized operator"
    participant Browser as "React inventory page"
    participant Api as "ASP.NET Core API"
    participant Handler as "Inventory command handler"
    participant Db as "PostgreSQL"
    participant Proc as "GenusPulse inventory procedure"

    Operator->>Browser: Enter meter numbers for review
    Browser->>Api: Search and review meters
    Api->>Handler: Validate and dispatch search
    Handler->>Db: Read source meter and related records
    Db-->>Handler: Return current status and restrictions
    Handler-->>Api: Return meter review results
    Api-->>Browser: Display eligible and restricted meters
    Operator->>Browser: Confirm eligible meter changes
    Browser->>Api: Submit inventory change request
    Api->>Handler: Validate unique meter list and actor
    Handler->>Db: Begin transaction and call procedure
    Db->>Proc: Process each requested meter
    loop Each meter
        alt Meter is eligible
            Proc->>Db: Update source records and insert success audit
        else Meter fails an eligibility rule
            Proc->>Db: Leave source unchanged and insert skipped audit
        end
    end
    alt Database operation succeeds
        Handler->>Db: Read audit outcomes and commit
        Handler-->>Api: Return processed and skipped results
        Api-->>Browser: Show completed operation
    else Database operation fails
        Handler->>Db: Roll back business transaction
        Handler->>Db: Attempt separate failure audit
        Handler-->>Api: Rethrow operation error
        Api-->>Browser: Return normalized error response
    end
```

## Business Rules & Decision Logic

- **Input normalization:** Meter and NSC/UBS identifiers are trimmed and de-duplicated; empty submissions and values containing control characters are rejected.
- **Request limits:** Inventory accepts at most 1,000 meters; NSC and UBS operations accept at most 200 identifiers. Inventory identifiers are limited to 50 characters, NSC IDs to 30 characters, and UBS values to 50 characters. Inventory inspection uses a 120-second database command timeout.
- **Inventory eligibility:** The meter must exist in the source meter master; SM-to-SM meters are excluded. If installation data is absent but old-meter details exist, the procedure skips the change and reports the latest meter status when available.
- **Inventory state change:** Successful processing removes related source records according to the procedure, sets the meter lifecycle status and remarks to Inventory, updates allocation work type, and writes before/after audit details.
- **Synchronization state change:** NSC repush sets `syncrequired`, clears prior remarks/date, and resets attempt count. UBS repush sets its required flag and clears prior remarks/date.
- **Authorization:** Protected API routes require a valid JWT; routes with an explicit authorization policy also require the corresponding permission (administrator role policies can satisfy the permission check). Verify policy coverage per endpoint: `MeterInstallationController` currently has class-level `[Authorize]` without an explicit `metertracker:read` policy. Frontend route guards and controls complement, but do not replace, API authorization.
- **Transactions and audit:** Inventory source changes and outcome audit rows are handled in a database transaction. NSC and UBS updates and their audit rows are committed transactionally. Inventory failure audit attempts occur after rollback; failure to write those records does not replace the original operation error.
- **Downstream delivery:** A successful resync request means synchronization state was reset or marked for processing; it does not prove WFM or UBS delivery.
