# Genus Pulse database scripts

These PostgreSQL scripts consolidate the application database setup. Review the
legacy `public.*` source tables and columns used by the reporting views and
procedures before applying them.

## Apply in order

1. `01_schema_and_functions.sql` creates the `assetpulse` schema, application
   tables, views, functions, and procedures in one transaction.
2. `02_seed_data.sql` upserts static roles and permissions. It does not create
   user accounts or store passwords.
3. `seeds/01_initial_administrator.sql` creates the first Administrator account.
   Run it interactively with `psql`; it prompts for account details and does not
   contain a default username or password.
4. `03_indexes.sql` creates application and reporting indexes. Run it separately
   without a transaction; PostgreSQL requires this for `CREATE INDEX CONCURRENTLY`.

For example, with `psql` and the target database configured:

```powershell
psql -v ON_ERROR_STOP=1 -d your_database -f database/01_schema_and_functions.sql
psql -v ON_ERROR_STOP=1 -d your_database -f database/02_seed_data.sql
psql -v ON_ERROR_STOP=1 -d your_database -f database/seeds/01_initial_administrator.sql
psql -v ON_ERROR_STOP=1 -d your_database -f database/03_indexes.sql
```

The scripts are not a substitute for checking privileges, source-table
compatibility, backups, or deployment-specific migration requirements. Schema,
role, permission, and initial-account provisioning are DBA/deployment tasks;
the login page does not create or alter database objects. Apply all four steps
before enabling the profile in the API.

New API-created and bootstrap passwords are stored as salted PBKDF2-SHA256
hashes. Existing plaintext values in `login_password` are accepted only for
compatibility and are replaced with a hash after a successful login. Until an
account signs in, its legacy value remains plaintext; the interactive SQL seed
also creates a legacy value. Do not treat this gradual migration as complete
for production until remaining legacy accounts have been reset or migrated.

The API exposes only the configured profile names needed by the login screen.
It has no schema-initialization endpoint; runtime schema changes are disabled.

## Project/environment connection profiles

The login page accepts a profile ID from the API's allowlist. The API resolves
that ID to server-side connection-string keys and places the ID in the JWT.
Repositories use the JWT's profile for each request; they do not switch a
process-wide connection. Local is the default only in Development. Production
requires an explicit login selection.

The Consumer Sync Scheduler stores its enabled state, repeat interval or
daily/monthly schedule, time zone, and last-run summary in
`assetpulse.consumer_sync_schedule` in that profile's default database. The API
restores enabled Quartz jobs after the API begins listening; an unavailable
profile is logged and skipped rather than blocking Swagger/API startup. Each
startup connection attempt is capped at five seconds. Enabling a schedule also
queues an initial sync.

`appsettings.json` contains no connection strings or JWT signing key. Configure
the local values in Development user secrets, or configure the mapped keys with
deployment secrets/environment variables. For example:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<local-secret>" --project src/GenusPulse.API
dotnet user-secrets set "ConnectionStrings:ConsumerConnection" "<local-secret>" --project src/GenusPulse.API
dotnet user-secrets set "ConnectionStrings:MDMSConnection" "<local-secret>" --project src/GenusPulse.API
dotnet user-secrets set "Jwt:Key" "<new-random-key-at-least-32-bytes>" --project src/GenusPulse.API
```

For production, provide connection values using their configured aliases, such
as `ConnectionStrings__TN32ProdDefault`, `ConnectionStrings__TN32ProdConsumer`,
and `ConnectionStrings__TN32ProdMDMS`. Never put production secrets in
`appsettings.json` or return them from an API.

For cross-origin browser deployments, configure trusted UI origins with
`Cors__AllowedOrigins__0`, `Cors__AllowedOrigins__1`, and so on. Development
defaults allow the Vite origins on port 3000; other environments have no
cross-origin origins enabled unless explicitly configured. Set build metadata
using `AppVersion__ApplicationVersion`, `AppVersion__BuildNumber`,
`AppVersion__ReleaseDateUtc`, and `AppVersion__Commit`. The API returns this
non-sensitive data at `GET /api/version` and the UI displays it in the footer.

Configure `OpenTelemetry__OtlpEndpoint` (or `OTEL_EXPORTER_OTLP_ENDPOINT`) to
send API traces and metrics to Grafana Alloy or an OpenTelemetry Collector.
Ship Serilog console/file logs to Loki through the collector/agent. Apply the
selected 20-day retention at the storage layer; the API does not enforce it.
The API also exposes `GET /api/system-logs` for authorized users when
`Observability__Loki__BaseUrl` is configured on the server. Keep
`Observability__Loki__ApiToken` and `Observability__Loki__TenantId` in the
deployment secret provider when required; do not put credentials in this file
or browser configuration. `assetpulse.audit_event` stores request metadata and
is searchable through the Audit Log UI; it intentionally does not store raw
request bodies, authorization headers, passwords, or SQL parameters. Run the
audit table indexes in `03_indexes.sql` and the read permissions in
`02_seed_data.sql`. The audit page's default view spans 20 days, but retention
and deletion still need to be enforced by an approved DBA/storage policy.

## Other SQL

- `queries/consumer_number_meter_installation_search.sql` is a standalone
  reference query for the existing `assetmanagement` database.
- `dev/benchmark_seed.sql` inserts synthetic meter rows for volume testing.
  Use it only in a disposable database.
