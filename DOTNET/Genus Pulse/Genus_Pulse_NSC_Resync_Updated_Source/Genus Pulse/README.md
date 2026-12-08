# Genus Pulse — Phase 4: Menu Cleanup, Admin Bootstrap & Menu-Driven Role Access

## What Changed (Phase 4)

### Files Deleted
**Backend controllers removed:**
- `ReportsController.cs` — all 4 report endpoints gone
- `MonitoringControllers.cs` — Health, Scheduler, Performance, Audit controllers gone

**Backend Application layers removed:**
- `Application/Reports/` (DTOs + Queries)
- `Application/Health/` (DTOs + Queries)
- `Application/Scheduler/` (Queries)
- `Application/Performance/` (Queries)
- `Application/Audit/` (DTOs + Queries)

**Backend Infrastructure removed:**
- `Infrastructure/HealthChecks/`
- `Infrastructure/Logging/`
- `Infrastructure/RestClients/`
- `AllRepositories.cs` — DashboardRepository, ReportRepository, HealthRepository, AuditRepository, SchedulerRepository, PerformanceRepository all removed

**Frontend pages deleted:**
- `ReportPage.jsx`, `HealthPage.jsx`, `LogPage.jsx`, `SchedulerPage.jsx`, `PerformancePage.jsx`

**Frontend API clients removed:**
- `reportsApi`, `healthApi`, `auditApi`, `schedulerApi`, `performanceApi` from `client.js`

### Files Added / Changed
**Backend:**
- `Domain/Users/User.cs` — added `Permission`, `RolePermission`, `RoleAuditLog` entities; `Role.IsSystem` flag
- `Application/Common/Interfaces/IRepositories.cs` — stripped to kept interfaces only; added permission methods to `IRoleRepository`; added `IUserRepository.DeactivateAsync/ExistsAsync/AssignRoleAsync`
- `Application/Auth/Commands/AuthCommands.cs` — permissions embedded in JWT; `LoginResponse` includes `permissions[]`
- `Application/Auth/DTOs/AuthDtos.cs` — `LoginResponse` + `MeResponse` updated
- `Application/Users/Commands/UserCommands.cs` — `DeleteUserCommand` → `DeactivateUserCommand`
- `Application/Users/Queries/UserQueries.cs` — `UserDto` returns `List<RoleSummary>`
- `Application/Roles/` — new: `RoleCommands.cs`, `RoleQueries.cs`
- `Application/Dashboard/Queries/DashboardQueries.cs` — single `GetDashboardSummaryQuery`
- `Infrastructure/Persistence/DatabaseInitializer.cs` — adds permissions/role_permissions/role_audit_log tables; admin bootstrap; removed monitoring tables
- `Infrastructure/Persistence/Repositories/UserRepository.cs` — implements new interface methods
- `Infrastructure/Persistence/Repositories/RoleRepository.cs` — full permission management
- `Infrastructure/Persistence/Repositories/AllRepositories.cs` — only `DashboardRepository` remains
- `API/Controllers/AuthController.cs` — added `GET /api/auth/me`
- `API/Controllers/UsersController.cs` — permission policies; `PATCH /{id}/deactivate`
- `API/Controllers/RolesController.cs` — new: full CRUD + `PUT /{id}/permissions`
- `API/Controllers/DashboardController.cs` — single `GET /api/dashboard/summary`
- `API/Program.cs` — permission policies; user-secrets; removed unused repos
- `frontend/src/menuRegistry.js` — **new**: single source of truth for menus
- `frontend/src/store/authStore.js` — stores `permissions[]`; `hasPermission()` helper
- `frontend/src/api/client.js` — only kept APIs; added `rolesApi`, `authApi.me`
- `frontend/src/components/Layout.jsx` — sidebar driven by `getAllowedMenus()`
- `frontend/src/App.jsx` — `RequirePermission` guard; `AccessDenied`/`NotFound` routes
- `frontend/src/pages/DashboardPage.jsx` — KPI cards + registry-driven quick-access
- `frontend/src/pages/UsersPage.jsx` — full CRUD with permission checks
- `frontend/src/pages/RolesPage.jsx` — **new**: role CRUD + permission assignment grouped by menu
- `frontend/src/pages/AccessDeniedPage.jsx` — **new**
- `frontend/src/pages/NotFoundPage.jsx` — **new**
- `frontend/src/pages/ChangePasswordPage.jsx` — working form

### Endpoints Kept
| Method | Path | Permission |
|--------|------|------------|
| POST | /api/auth/login | public |
| POST | /api/auth/change-password | authenticated |
| GET  | /api/auth/me | authenticated |
| GET  | /api/dashboard/summary | dashboard:read |
| GET  | /api/dashboard/status-overview | dashboard:read |
| GET  | /api/assetpulse/dashboard-overview | metertracker:read |
| GET  | /api/assetpulse/meters | metertracker:read |
| GET  | /api/assetpulse/hierarchy | metertracker:read |
| GET  | /api/assetpulse/export-excel | metertracker:export |
| GET  | /api/reports/consumer-exception/export/excel | reports:read |
| GET  | /api/reports/consumer-exception/export/csv | reports:read |
| POST | /api/nsc-resync/search | nsc:resync:read |
| POST | /api/nsc-resync/repush | nsc:resync:execute |
| GET  | /api/v1/mi/records | metertracker:read |
| GET  | /api/v1/mi/records/{id} | metertracker:read |
| GET  | /api/v1/mi/records/{id}/sync-status | metertracker:read |
| POST | /api/v1/mi/records/{id}/sync-status/retry | metertracker:read |
| GET  | /api/v1/mi/records/{id}/payload | metertracker:read |
| GET  | /api/v1/mi/dashboard | metertracker:read |
| GET  | /api/v1/mi/hierarchy | metertracker:read |
| GET  | /api/users | users:read |
| GET  | /api/users/{id} | users:read |
| POST | /api/users | users:create |
| PUT  | /api/users/{id} | users:update |
| PATCH| /api/users/{id}/deactivate | users:deactivate |
| GET  | /api/roles | roles:read |
| GET  | /api/roles/{id} | roles:read |
| GET  | /api/roles/permissions | roles:read |
| POST | /api/roles | roles:manage |
| PUT  | /api/roles/{id} | roles:manage |
| DELETE | /api/roles/{id} | roles:manage |
| PUT  | /api/roles/{id}/permissions | roles:manage |

### Endpoints Removed (return 404)
- GET /api/reports/mco, /nsc, /initial-master-sync, /attribute-change
- GET /api/health/api-status, /utility-status, /infrastructure
- GET /api/scheduler/status, /history
- GET /api/performance/metrics, /throughput
- GET /api/audit/logs, /errors

---

## Local Run Steps

### 1. Configure secrets before starting the API
The checked-in `appsettings.json` contains profile metadata only. For Development, set the three local connection strings and a new JWT key using .NET user-secrets; production values must come from the deployment secret manager. Do not commit connection strings or JWT signing keys.

> **Security blocker from source review:** the Development initializer still creates/resets fixed bootstrap accounts with literal plaintext passwords, and `LoginCommandHandler` compares the stored password directly with the supplied password. The `Bootstrap:AdminPassword` setting described in earlier instructions is not consumed by this implementation. Do not deploy this authentication/bootstrap implementation to production until it is replaced with salted adaptive password hashing and a one-time, environment-restricted bootstrap flow.

### 2. Start the API
```powershell
Set-Location src\GenusPulse.API
dotnet run
```
In Development, the API runs `DatabaseInitializer` only when the local `DefaultConnection` is configured. Production startup skips runtime schema and user initialization; apply the database scripts and provision users separately.

### 3. Start the frontend
```powershell
Set-Location frontend
npm install
npm run dev
```

### 4. Login
- URL: http://localhost:5173 (or Vite port)
- Select a configured project/environment profile, then enter the credentials provisioned for that profile. The selected profile is bound to the login token and cannot change another user's database routing.

---

## Validation Steps

### Menu visibility per permission
1. Login as admin → all 4 menus visible (Dashboard, Meter Number Tracker, Users, Roles & Permissions)
2. Create a new role with only `dashboard:read`
3. Create a user with that role
4. Login as that user → only Dashboard visible in sidebar

### Route guard redirect
1. Login as limited user
2. Navigate directly to `/users` → redirected to `/access-denied`
3. Navigate directly to `/roles` → redirected to `/access-denied`

### Custom role grants only its menus
1. Create role "MeterOnly" with `metertracker:read`
2. Assign to a user, login → only Meter Number Tracker visible

### Deleted endpoints return 404
```bash
curl http://localhost:5051/api/reports/mco          # 404
curl http://localhost:5051/api/health/api-status    # 404
curl http://localhost:5051/api/scheduler/status     # 404
curl http://localhost:5051/api/performance/metrics  # 404
curl http://localhost:5051/api/audit/logs           # 404
```

### Protected endpoints return 403 without permission
```bash
# Login as user with only dashboard:read, get token
TOKEN="<token>"
curl -H "Authorization: Bearer $TOKEN" http://localhost:5051/api/users        # 403
curl -H "Authorization: Bearer $TOKEN" http://localhost:5051/api/roles        # 403
```

### Bootstrap security warning
- In Development, `DatabaseInitializer` still creates or updates the `admin` and `user` accounts using hard-coded plaintext passwords when a local `DefaultConnection` is configured. Production startup now skips the initializer, but this development bootstrap and plaintext password handling still need replacement.

---

## Permissions Reference

| Key | Menu | Description |
|-----|------|-------------|
| dashboard:read | Dashboard | View dashboard |
| metertracker:read | Meter Number Tracker | View meter tracker |
| metertracker:export | Meter Number Tracker | Export data |
| consumersearch:read | Meter Number Tracker | Search consumers |
| users:read | Users | View users |
| users:create | Users | Create users |
| users:update | Users | Update users |
| users:deactivate | Users | Deactivate users |
| roles:read | Roles & Permissions | View roles |
| roles:manage | Roles & Permissions | Create/edit/delete roles |

## Architecture Notes

- **Menu Registry** (`frontend/src/menuRegistry.js`) is the single source of truth — sidebar, route guards, and dashboard cards all derive from it
- **Permissions in JWT** — each permission key is embedded as a `"permission"` claim; backend policies check `ctx.User.HasClaim("permission", key)` — UI hiding is not the security boundary
- **Admin always has all permissions** — enforced both in policy (`IsInRole("Administrator")`) and in `RoleRepository.SetPermissionsAsync` (no-op for system roles)
- **Audit trail** — every role/permission change is logged to `assetpulse.role_audit_log`
- **Bootstrap** — `DatabaseInitializer` runs only in Development when the local default connection is configured. Its fixed plaintext development credentials remain a security issue; Production skips runtime schema/user initialization. The separate SQL seed intentionally does not insert user accounts.


## NSC Resync to WFM (new feature)

- Frontend route: `/nsc-resync`; sidebar menu is permission-driven.
- Search API: `POST /api/nsc-resync/search` with `{ "applicationIds": ["1201130001587"] }`.
- Repush API: `POST /api/nsc-resync/repush` with the same request shape.
- Search returns `applicationid`, `syncrequired`, `syncremarks`, `syncdate`, and `syncattemptcount` from `public.newserviceconnection`.
- Repush applies the requested update using a parameterized `ANY(@ApplicationIds)` predicate and returns only IDs actually updated. It sets `syncrequired = TRUE`, clears `syncremarks` and `syncdate`, and resets `syncattemptcount = 0`.
- Input is numeric application IDs only; duplicates are removed; maximum 200 IDs per request.
- Permission split: `nsc:resync:read` for search/menu access and `nsc:resync:execute` for repush. Administrator receives both through canonical permission seeding; Viewer receives read-only permission.
- Audit: every updated application ID is inserted into `assetpulse.nsc_wfm_resync_audit` in the same database transaction. `database/01_schema_and_functions.sql` creates the audit table; before deploying the API, grant its database role SELECT/UPDATE on `public.newserviceconnection`, plus INSERT and sequence usage on the audit table.
- Important boundary: source review did not identify a WFM scheduler/worker consuming `syncrequired`. This feature marks the NSC row for resynchronization; actual WFM delivery must be confirmed by the downstream integration owner/worker. The API response deliberately does not claim WFM delivery.
- Confirm the real `applicationid` column type and exact column names in the target database before deployment. The query casts `applicationid` to text for matching and uses a PostgreSQL text-array parameter.

## Meter tracker reporting

- The active dashboard and meter tracker read lifecycle totals from `assetpulse.sp_get_dashboard_overview()` and meter rows from `public.v_meter_tracker_unified`.
- Before deploying the API, validate the legacy source tables and columns required by the scripts, as described in [database/README.md](./database/README.md), then apply `database/01_schema_and_functions.sql`, `database/02_seed_data.sql`, and `database/03_indexes.sql` in that order. The initializer does not seed synthetic meter rows.
- Grant the API database role `SELECT` on both reporting views and `EXECUTE` on `assetpulse.sp_get_dashboard_overview()` after applying the SQL.
- `GET /api/assetpulse/meters` accepts meter/consumer search, status, install type, date, and L1–L5 filters. Results are paged (maximum 200 records per page).
- `GET /api/assetpulse/export-excel` exports the same filters to XLSX, capped at 100,000 rows per request. Access requires `metertracker:export`.
- The Excel export includes official L1–L5 codes and names, Substation → Feeder → DT codes and resolved names, install type, lifecycle status, data source, and sync fields.
- The React tracker hides unpopulated hierarchy levels and shows the network path as Substation → Feeder → DT, linking from L5 or falling back to L4.
- `database/dev/benchmark_seed.sql` uses PostgreSQL `generate_series()` for volume testing. Run it only against a disposable database; it inserts synthetic rows.

## Consumer exception report

- The report shows Consumer Portal, Consumer Master, and missing-consumer counts with the missing-consumer list.
- Report comparison now reads normalized consumer-number keys first and fetches full meter metadata only for missing consumers. This avoids transferring and grouping name, meter, and extension fields for every master consumer.
- The missing-consumer table is paged in the browser (25, 50, or 100 rows per page); selection is retained across pages, and PDF/Excel/CSV exports still include the complete list.
- Pushes are submitted in batches of 50. The page shows processed, added, already-present, and failed counts after each batch. The API preloads portal IDs and email conflicts, inserts each consumer and matching user row in one transaction, and records each audit outcome as it completes.
- The normalized-key indexes on `public.meterinstallation`, `public.initialmastersyncRJ`, and `public.initialmastersync` support report reconciliation and selected-consumer lookup. They are in `database/03_indexes.sql` and are created concurrently after the schema and seed scripts; do not wrap that file in a transaction.
- Download PDF to save the cards and list. Excel downloads include a summary sheet and a missing-consumers sheet; CSV downloads the list.
- `GET /api/reports/consumer-exception/export/excel` and `/export/csv` require `reports:read`.
- Consumer synchronization outcomes are recorded in `assetpulse.audit_missing_data_CP`.
- The API initializer also provisions `assetpulse.audit_missing_data_CP` and its index. The consolidated scripts use idempotent DDL, but review schema differences and take a backup before applying them to an existing database.

## Database routine schema

- Application functions/procedures are defined and called from `assetpulse`, including `assetpulse.sp_change_meters_to_inventory`. The inventory procedure still operates on the existing `public.*` source tables; no source-table schemas are moved or renamed.
- The canonical setup is split into `database/01_schema_and_functions.sql`, `database/02_seed_data.sql`, and `database/03_indexes.sql`; the first file also removes the old `public.sp_change_meters_to_inventory` entry after creating its `assetpulse` version. The benchmark seed remains separate and must only be run against a disposable database.

## Project and environment selection

- The login page lists project/environment profiles from API configuration, marks profiles without a Default connection as unavailable, and sends a profile ID only, never a connection string. The API validates the ID and binds it to the login token; database access is scoped to that user's token, not a process-wide active database.
- Local is selected by default only in Development when its default connection string is configured. Production requires an explicit selection. The administrator dashboard displays connection status for the selected profile's Default, Consumer, and MDMS connections; it does not display hosts or credentials.
- `appsettings.json` contains profile labels and connection-string key names only. In Development, the API loads secrets from `src/GenusPulse.API/secrets.json`; that file is ignored by Git and excluded from build/publish output. For example, local keys are `ConnectionStrings:DefaultConnection`, `ConnectionStrings:ConsumerConnection`, and `ConnectionStrings:MDMSConnection`; production keys follow the aliases in `DatabaseProfiles:Profiles` (for example, `ConnectionStrings:TN32ProdDefault`). Supply `Jwt:Key` through the same file in Development; the API requires at least 32 UTF-8 bytes. Production deployments must use a managed secret provider, not the Development secrets file.
- Rotate the credentials and signing key that were shared in the configuration example. Never add them to `appsettings.json`, source control, or browser-visible configuration.

## Architecture and workflows

- [Architecture diagram](./.github/modernize/assessment/engines/facts/architecture-diagram.md) describes the frontend, API, application, infrastructure, and database boundaries.
- [Business workflows](./.github/modernize/assessment/engines/facts/business-workflows.md) documents dashboard/tracker, inventory, NSC, and UBS flows, decision rules, and transaction/audit behavior.

## Security release blocker (verified in source)

The current code stores passwords as plaintext (`login_password`), compares plaintext during login/password change, and upserts fixed bootstrap credentials when the Development-only `DatabaseInitializer` runs. The previous configuration and message included credentials and a signing key; treat them as exposed, rotate them, and supply replacements only through a secret manager or environment configuration. The active `appsettings.json` has been scrubbed of connection strings and signing keys. Replace plaintext password handling with an adaptive salted password hash before production.
