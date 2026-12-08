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

### 1. Set admin password via user-secrets (Development only)
```bash
cd "D:\AMAZONQ1\DOTNET\Genus Pulse\src\AssetPulse.API"
dotnet user-secrets init
dotnet user-secrets set "Bootstrap:AdminPassword" "<your-password>"
```
> The password is never logged, never committed. Minimum 8 characters.

### 2. Start the API
```bash
cd "D:\AMAZONQ1\DOTNET\Genus Pulse\src\AssetPulse.API"
dotnet run
```
On first run the API will:
- Create `assetpulse.permissions`, `assetpulse.role_permissions`, `assetpulse.role_audit_log` tables
- Seed the 10 canonical permissions
- Mark the Administrator role as `is_system = true`
- Grant all permissions to Administrator
- Bootstrap the `admin` user (MustChangePassword = true) if not already present

### 3. Start the frontend
```bash
cd "D:\AMAZONQ1\DOTNET\Genus Pulse\frontend"
npm install
npm run dev
```

### 4. Login
- URL: http://localhost:5173 (or Vite port)
- Username: `admin`
- Password: whatever you set in user-secrets
- You will be redirected to Change Password on first login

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

### Bootstrap skipped when admin exists
- Run API a second time → logs "Admin bootstrap skipped — admin user already exists."

### Bootstrap skipped in Production
- Set `ASPNETCORE_ENVIRONMENT=Production` → logs "Admin bootstrap skipped — environment is Production."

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
- **Bootstrap** — runs once, only in Development/Tnd, only if no admin exists, reads password from `Bootstrap:AdminPassword` config key (user-secrets or env var `Bootstrap__AdminPassword`)
