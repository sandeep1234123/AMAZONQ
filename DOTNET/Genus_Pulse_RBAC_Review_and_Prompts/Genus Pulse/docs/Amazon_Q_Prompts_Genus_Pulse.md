# Amazon Q Master Prompt — Genus Pulse Existing-Code RBAC Alignment

## Role and execution contract

Act as a senior full-stack engineer, application-security engineer, and PostgreSQL engineer. Work in the existing repository at `D:\AMAZONQ1\DOTNET\Genus Pulse` (or the opened workspace). Do not scaffold a replacement application and do not discard existing features.

**Primary objective:** bring the existing Genus Pulse / AssetPulse application into alignment with the approved user, role, permission, and menu requirements in `docs/Genus_Pulse_Project_Blueprint.docx` and `docs/RBAC_Implementation_Audit.md`. Keep existing monitoring, reports, MI Sync Console, Meter Number Tracker, and Consumer Number Search features working. Make only the changes needed to identity, role/permission assignment, route/API authorization, and menu visibility, plus the documentation and tests needed to support them.

## Mandatory first steps — inspect before editing

1. Inventory the entire tracked source tree. Exclude generated folders (`node_modules`, `bin`, `obj`, `.vs`, coverage, logs, build output) from the source inventory, but report that they exist.
2. Read the current source and all relevant docs, including:
   - `docs/Genus_Pulse_Project_Blueprint.docx`
   - `docs/Amazon_Q_Prompts_Genus_Pulse.md`
   - `docs/001_genus_pulse_schema.sql`
   - `docs/002_consumer_number_meter_installation_search.sql`
   - `sql/mi_schema.sql`, `sql/mi_seed.sql`
   - all files in `src/AssetPulse.API`, `src/AssetPulse.Application`, `src/AssetPulse.Domain`, `src/AssetPulse.Infrastructure`, `src/AssetPulse.SharedKernel`
   - all files in `frontend/src`
3. Trace the current end-to-end authentication path: login request -> user lookup -> password verification -> JWT claims -> frontend auth store -> route guards -> sidebar menu -> API authorization -> user/role persistence.
4. Produce a concise baseline report and a proposed file-by-file plan before changing files.
5. Do not connect to any production or utility database. Do not run DDL, migrations, or seed changes against a shared database without explicit written approval. Never print secrets or connection strings in reports.

## Existing implementation that must be preserved

The current repository already contains:
- React/Vite frontend with `frontend/src/App.jsx`, `components/Layout.jsx`, Zustand `store/authStore.js`, user page and MI Console components.
- ASP.NET Core 8 API using controllers, MediatR, Dapper/Npgsql, JWT authentication, Serilog, and centralized exception middleware.
- Existing `public.users`, `public.roles`, and `public.user_roles` tables used by the API.
- Existing `assetpulse` schema for monitoring and meter-installation console data.
- Existing reports, health, scheduler, performance, audit/error logs, and meter-installation search functionality.

Do not replace Dapper with EF Core, move the API to a new folder, rename the application, or change existing business endpoints merely to match a proposed greenfield folder structure. If the blueprint and repository differ, document the difference and preserve the deployed schema until a reviewed migration plan exists.

## Functional requirements

### 1. Identity and authentication

- Support login using username or email if the existing database can resolve both safely.
- Return a safe current-user payload containing user id, username, display name, active state, roles, effective permission codes, and `mustChangePassword`. Never return password or password hash.
- Add `GET /api/auth/me` for the authenticated identity and effective permissions.
- Add logout/revocation only if a server-side session/refresh-token mechanism is implemented; do not claim a stateless JWT has been revoked when it has not.
- Force password change when the account is flagged for it. A user requiring a password change must not be able to navigate to normal protected pages or invoke normal business APIs until changed, except the minimum endpoints needed to change the password and fetch safe account information.
- Add rate limiting and/or lockout for repeated login failures, generic invalid-login responses, and audit outcomes without secrets.
- Use ASP.NET Core Identity `PasswordHasher<TUser>` or another established adaptive password hashing implementation. **Do not compare passwords as plaintext.** Before changing password verification, inspect the real existing password format and design a compatible transition:
  - verify existing format only if it is positively identified and approved;
  - on successful legacy login, rehash into the new format and persist the hash;
  - otherwise provide a controlled password reset/rotation plan;
  - never silently lock out every user or migrate ambiguous hashes blindly.
- Keep JWT signing keys and database credentials outside source control. Validate issuer, audience, signature, and lifetime. Use exact frontend CORS origins; remove `AllowAnyOrigin` outside explicitly isolated local development.
- Do not store long-lived bearer tokens in localStorage. If changing token storage, choose a coherent server/client session strategy and include CSRF protection if cookie-based.

### 2. Roles and permissions

Use resource/action permissions as the authorization source of truth. Initial roles in the blueprint are:
- **Admin**: all application permissions.
- **Manager**: explicitly granted operational and reporting permissions; no user/role administration unless explicitly assigned.
- **ReadOnly**: view-only permissions; no mutations.

The existing code currently uses `Administrator`, `Operator`, and `Viewer` in route/menu checks. Do not perform a blind string replacement. Inspect actual active role names and assignments in the approved schema and implement an explicit compatibility mapping or reviewed data migration. Preserve existing users' access intentionally and document the mapping.

Initial permission catalogue (extend only where existing features require it):
- `dashboard:read`
- `mi-console:read`, `mi-console:operate`
- `reports:read`, plus module-specific report permissions if needed
- `health:read`
- `scheduler:read`, `scheduler:manage`
- `performance:read`
- `audit:read`, `errors:read`
- `users:read`, `users:create`, `users:update`, `users:deactivate`
- `roles:read`, `roles:manage`
- `profile:read`, `profile:password-change`
- `metertracker:read`
- `consumersearch:read`
- `metertracker:export`, `consumersearch:export` if export exists.

Requirements:
- A user may have one or multiple roles; compute effective permissions as the union of permissions from active assigned roles.
- Role and permission administration must be persisted and auditable. Prefer tables for permissions and role-permission assignments. If adding them to the existing `public` schema, inspect current schema and write an additive, idempotent migration with rollback notes. Do not change table names/columns that are relied upon by existing systems.
- Use ASP.NET Core authorization policies or a custom permission authorization handler. Enforce each permission on the API; hiding buttons in React is only a UX control.
- Ensure inactive/deleted users and inactive roles do not grant access.
- Prevent accidental removal of the final active Admin or self-deactivation/self-demotion if it would leave no administrator.
- Validate role IDs and permission codes server-side. Never trust role or permission names sent by the browser.

### 3. User administration

Implement the currently placeholder `frontend/src/pages/UsersPage.jsx` as a complete accessible user-management page integrated with the existing API:
- Paginated list with search, loading, error, empty and retry states.
- Columns: username, email, display name, roles, active status, last login, created date.
- Create and edit user flows, active/deactivate action, confirmation dialogs, and validation.
- Assign **multiple roles** when the persistence model supports it.
- Do not ask administrators to choose a permanent password or reveal an existing password. Use a one-time setup/reset flow; if email delivery is not configured, document the approved administrative bootstrap/reset mechanism rather than pretending an email was sent.
- API must validate page/pageSize bounds, required fields, normalized unique username/email, valid role IDs, and self/final-admin restrictions.
- Return DTOs only. Never serialize persistence entities or password-related fields.

### 4. Roles & Permissions page

Implement a role list and permission matrix:
- View roles and permissions only with `roles:read`.
- Create/update roles and assign permissions only with `roles:manage`.
- Mark system roles and protect critical built-in roles from deletion or privilege escalation.
- Show effective permissions clearly.
- Add an audit event for role/permission changes.
- Add the menu item and protected route only when the relevant permission is present.

### 5. Menu and route alignment

Refactor the hard-coded `NAV` role arrays in `frontend/src/components/Layout.jsx` to permission-based visibility, using the authenticated permission list from `/api/auth/me` or login response. Keep a single declarative menu definition so route and menu policy do not drift.

Suggested menu mapping:
- Dashboard -> `dashboard:read`
- MI Sync Console -> `mi-console:read`
- MCO/NSC/Initial Master Sync/Attribute Change -> `reports:read` or a documented finer-grained permission
- API Health -> `health:read`
- Scheduler -> `scheduler:read`; management controls require `scheduler:manage`
- Performance -> `performance:read`
- Audit Logs -> `audit:read`
- Error Logs -> `errors:read`
- User Management -> `users:read`
- Roles & Permissions -> `roles:read`
- Meter Number Tracker -> `metertracker:read`
- Consumer Number Search -> `consumersearch:read`
- Profile / Change Password -> `profile:read` / `profile:password-change`

Rules:
- Section headers should appear only when at least one visible child exists.
- Avoid redirect loops. Add an explicit Access Denied page and Not Found page.
- Use the same permission metadata for route guards and menu rendering.
- A user who types a restricted URL directly must receive an access-denied experience; the API must independently return 403 for unauthorized calls.
- ReadOnly can view permitted screens but must not see or invoke mutation actions.

### 6. API authorization and response safety

Audit all controllers, not only `UsersController`. Replace role-name checks with permission policies where appropriate, keeping anonymous login and health probes deliberate. Check all endpoints for missing authorization attributes and unintended anonymous access. `/api/users/roles` must not expose data beyond the role-read permission.

Use structured error responses and correct status codes (400 validation, 401 unauthenticated, 403 forbidden, 404 missing, 409 conflict). Do not expose stack traces in production. Do not log passwords, JWTs, reset tokens, full sensitive payloads, or connection strings.

### 7. Database compatibility and migrations

- Existing user schema is reported in code as `public.users`, `public.roles`, `public.user_roles`; verify actual schema and constraints in a safe non-production environment.
- The current repository uses bigint IDs and Dapper. Do not convert to UUID or introduce EF Core just to match the blueprint's proposed greenfield schema.
- Create versioned SQL migrations that are additive, idempotent where appropriate, transaction-safe, and include rollback notes.
- Avoid altering the legacy `login_password` column until its data format and all dependent applications are understood.
- Do not add an arbitrary password column or assume the existing `roles` table has columns not verified in the database.
- Add indexes only after checking existing indexes and query plans.
- Keep the MI schema and seed data unchanged unless a specific regression or approved requirement needs a change.

### 8. Documentation to update

Update and cross-check:
- `docs/Amazon_Q_Prompts_Genus_Pulse.md` (this master prompt plus focused phase prompts)
- `docs/Genus_Pulse_Project_Blueprint.docx` (or add an explicitly versioned addendum if editing DOCX is not supported)
- `docs/001_genus_pulse_schema.sql`
- `docs/002_consumer_number_meter_installation_search.sql`
- root README / runbook, if present
- `docs/RBAC_Implementation_Audit.md`
- API endpoint/permission matrix and role migration notes.

Document the real existing architecture and distinguish verified facts from assumptions. Never include real credentials, passwords, access tokens, or production connection strings. If any secret appears in tracked files, redact it in the documentation and report the file to the owner; rotate it through the approved process.

### 9. Tests and acceptance criteria

Add/adjust automated tests for:
- login success/failure, inactive user, lockout/rate limit, forced password change;
- safe legacy-password transition or documented reset behavior;
- effective permissions across multiple roles;
- Admin, Manager, ReadOnly permissions;
- user create/read/update/deactivate and multi-role assignment;
- role/permission read and mutation;
- direct URL access and sidebar visibility;
- unauthorized API calls return 401/403;
- final-admin protection;
- no password/hash in responses and no secrets in logs;
- existing dashboard, report, monitoring, and MI Console APIs still work.

Run frontend lint/test/build and `.NET` build/test commands available in the workspace. If a database is required, use only an isolated local/test database. Do not claim a test passed unless you ran it and captured the result.

## Required final report from Amazon Q

1. Baseline architecture and important findings.
2. Requirements-to-code traceability table: requirement, frontend file, backend file, database object, test.
3. Files created/changed and why.
4. Role-name compatibility mapping and migration/rollback plan.
5. API endpoint/permission matrix.
6. Commands run and exact pass/fail results.
7. Security risks that remain, especially legacy password format and existing database compatibility.
8. Local run instructions and manual QA steps.
9. Explicit list of items not completed and why.

Do not claim the whole repository was rewritten if only a subset was changed. Preserve all unrelated features and do not touch production data.
