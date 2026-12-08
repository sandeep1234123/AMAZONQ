# Genus Pulse — Existing-Code Review: Users, Roles, Permissions and Menus

**Review scope:** static review of the uploaded `Genus Pulse.zip` source and the included project blueprint. No database connection was made, no scripts were executed, and no production data was changed.

## Executive summary

The repository is an existing React + ASP.NET Core 8 + PostgreSQL/Dapper application, not an empty starter. It already has authentication, role entities, user CRUD endpoints, a sidebar, and protected routes, but the implementation does **not** meet the blueprint's full user/role/permission requirements. The largest mismatch is that access is based on a single role string, while the blueprint calls for multiple roles, resource/action permissions, a role-permission matrix, and API-side permission enforcement.

A safe implementation must be incremental. The actual live database schema and legacy password format are not included as a verified schema contract; therefore, role-name migration and password conversion must not be guessed.

## Existing structure (source files)

- `frontend/src/App.jsx`: route definitions and a `RequireRole` guard.
- `frontend/src/components/Layout.jsx`: hard-coded sidebar navigation and role arrays.
- `frontend/src/store/authStore.js`: Zustand persisted auth state containing token and a single role.
- `frontend/src/pages/UsersPage.jsx`: placeholder only; user administration is not implemented in the UI.
- `src/AssetPulse.API/Controllers/AuthController.cs`: login and password-change endpoints.
- `src/AssetPulse.API/Controllers/UsersController.cs`: user list/detail/create/update/delete and role-list endpoint.
- `src/AssetPulse.Application/Auth/Commands/AuthCommands.cs`: login, JWT construction, and password change.
- `src/AssetPulse.Application/Users/Commands/UserCommands.cs`, `Queries/UserQueries.cs`: user commands and DTO projection.
- `src/AssetPulse.Domain/Users/User.cs`: user, role, and user-role domain classes; no permission or role-permission model.
- `src/AssetPulse.Infrastructure/Persistence/Repositories/UserRepository.cs`, `RoleRepository.cs`: Dapper access to existing `public.users`, `public.roles`, and `public.user_roles`.
- `src/AssetPulse.Infrastructure/Persistence/DatabaseInitializer.cs`: initializes the separate `assetpulse` monitoring/MI schema and seeds MI demo data.
- `src/AssetPulse.API/Program.cs`: JWT setup, dependency injection, CORS, middleware, and startup database initialization.
- `docs/Genus_Pulse_Project_Blueprint.docx`: target functional/security requirements and suggested schema/API.
- `docs/Amazon_Q_Prompts_Genus_Pulse.md`: previous phased implementation prompts.

## Findings and gaps

| Area | Observed implementation | Requirement gap / risk | Required change |
|---|---|---|---|
| Roles | UI checks `Administrator`, `Operator`, `Viewer`; blueprint names initial roles `Admin`, `Manager`, `ReadOnly` | Names differ; blind replacement could break existing assignments | Inspect actual DB role names/assignments; define explicit compatibility mapping or approved migration |
| Permission model | Domain has `Role` and `UserRole`; no permission entities or role-permission joins found in reviewed source | No resource/action authorization source of truth | Add permission catalogue, role-permission persistence, effective-permission resolver, authorization policies |
| JWT | Login places one role claim in token | Cannot represent multi-role effective permissions consistently | Return safe role/permission summary; use permission policies or server-side permission resolution |
| API access | `UsersController` uses `[Authorize(Roles = "Administrator")]` | Role-string authorization is not the requested permission model; all controllers need review | Apply permission policies per endpoint; preserve deliberate anonymous endpoints only |
| Frontend routes | `RequireRole` only; no Access Denied route; wildcard redirects to `/` | Direct restricted navigation is not a clear denied experience | Add `RequirePermission`, Access Denied and Not Found routes |
| Sidebar | `Layout.jsx` hard-codes role arrays per menu item | Menu and route authorization can drift; sections may show without visible children | One permission-based menu definition shared with route metadata; hide empty sections |
| User UI | `UsersPage.jsx` says “User management coming soon” | No searchable/paginated user administration UI | Implement list, create/edit, deactivate, role assignment, loading/error/empty/confirmation states |
| Multiple roles | DTOs and create/update commands accept a single `RoleId`; update replaces user roles with one role | Blueprint requires one or more roles | Multi-role DTOs and transactional replace/add/remove role assignment |
| Password storage | `LoginCommandHandler` compares `PasswordHash` to supplied password; create/change flows store request password directly | Plaintext storage/comparison is a critical security issue if this reflects the real DB | Confirm legacy format, implement adaptive password hashing with a safe migration/reset plan; never guess legacy hash format |
| Password reset / forced change | `MustChangePassword` exists in domain/response but repository sets it to false; create sets false | Forced first-login flow appears ineffective | Persist and enforce flag, gate business routes/API until password changed |
| Role endpoint | `GET /api/users/roles` has only controller-level `[Authorize]` | Any authenticated user may be able to enumerate roles; policy is not explicit | Require `roles:read` and move to a coherent roles endpoint if compatible |
| CORS | `Program.cs` uses `AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()` | Too broad for production | Configure exact allow-listed frontend origin per environment |
| Bootstrap admin | No verified secure bootstrap flow in reviewed files | Blueprint explicitly prohibits a permanent hard-coded admin password | Add one-time server-side bootstrap/reset mechanism and force password change |
| Audit | Audit-log feature exists, but security-event coverage is not established by the reviewed auth/user code | Role changes, login failures and deactivation may not be auditable | Add explicit security audit events, with secrets excluded |
| DB model | Existing repository documents bigint IDs and legacy `public` tables; blueprint proposes a greenfield UUID `app` schema | Applying the blueprint schema literally may break integration with existing tables | Keep existing Dapper/schema model; add reviewed additive migrations only |
| Database startup | `Program.cs` invokes `DatabaseInitializer.InitializeAsync()` at startup; it creates `assetpulse` tables and seeds demo data | Startup side effects must be understood for each environment | Separate safe schema migration/development seeding from production startup, after deployment review |

## Role/menu target matrix

Treat this as a starting point to validate with the product owner. It is not permission to grant Manager access to operational mutations.

| Menu / capability | Permission | Admin | Manager | ReadOnly |
|---|---|---:|---:|---:|
| Dashboard | `dashboard:read` | Allow | Allow | Allow |
| MI Sync Console view | `mi-console:read` | Allow | Allow | Allow |
| MI Sync Console operations | `mi-console:operate` | Allow | Only if approved | Deny by default |
| Integration reports | `reports:read` | Allow | Allow | Allow |
| API Health | `health:read` | Allow | Allow | Allow |
| Scheduler view | `scheduler:read` | Allow | Allow | Allow |
| Scheduler changes | `scheduler:manage` | Allow | Only if approved | Deny |
| Performance | `performance:read` | Allow | Allow | Allow |
| Audit Logs | `audit:read` | Allow | Only if approved | Deny by default |
| Error Logs | `errors:read` | Allow | Allow | Allow |
| User Management | `users:read` | Allow | Deny by default | Deny |
| Create/update/deactivate users | `users:create`, `users:update`, `users:deactivate` | Allow | Deny by default | Deny |
| Roles & Permissions | `roles:read`, `roles:manage` | Allow | Deny by default | Deny |
| Meter Number Tracker | `metertracker:read` | Allow | Allow | Allow if data policy permits |
| Consumer Number Search | `consumersearch:read` | Allow | Allow | Allow if data policy permits |
| Export search results | `metertracker:export`, `consumersearch:export` | Allow | Only if approved | Deny by default |
| My Profile / Change Password | `profile:read`, `profile:password-change` | Allow | Allow | Allow |

## Recommended implementation order

1. **Confirm target access matrix:** approve the role compatibility mapping and Manager permissions.
2. **Inspect database safely:** verify role names, user-role cardinality, password format, constraints, and app environment. Do not use production for development.
3. **Close password risk:** implement adaptive hash verification with a controlled legacy migration or forced reset; make `MustChangePassword` functional.
4. **Add permissions:** create an additive permission schema/migration, seed permission codes and built-in role grants, and compute effective permissions.
5. **Enforce backend policies:** audit all controllers and protect every endpoint by permission.
6. **Update identity response/store:** support multiple roles, permissions, current-user refresh, and safe logout/session behavior.
7. **Unify route and menu rules:** add `RequirePermission`, Access Denied and Not Found pages, and hide empty menu sections.
8. **Implement user and role pages:** list/create/edit/deactivate users, multiple role assignment, permission matrix, validation and confirmations.
9. **Test and validate:** frontend build/tests, .NET build/tests, integration tests for allowed/denied access, multi-role users, password reset, and final-admin protection.
10. **Update docs:** endpoint/permission matrix, role migration, setup/runbook, environment configuration and test results.

## Important constraints

- No source changes should assume actual role names or password encoding without checking the approved database.
- Do not copy credentials from existing config/logs into documentation. If credentials are exposed in tracked files, notify the owner and rotate them through the approved process.
- Keep current reports, monitoring, and MI Console behavior unchanged unless a tested authorization change requires it.
- A successful frontend build is not proof that backend authorization is secure; test direct API calls as well.
