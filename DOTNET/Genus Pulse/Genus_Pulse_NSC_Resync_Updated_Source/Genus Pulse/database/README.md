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
compatibility, backups, or deployment-specific migration requirements. The API
initializer creates its application tables when a configured project is selected
in the login UI. It also seeds the Administrator and Viewer roles and permissions,
then creates the `admin` account if it does not already exist. The initial
password comes from `BootstrapAdmin:Password`; existing admin passwords are
never reset. A newly created account must change its password after signing in.
For a completely new database, apply `01_schema_and_functions.sql` first; the
interactive initial-user seed is a manual alternative to the API bootstrap.

The current authentication implementation stores and compares passwords as
plaintext. Configure a strong initial password using a secret store and change
it immediately; do not use this authentication flow for production until
password hashing is implemented.

## Project/environment connection profiles

The login page accepts a profile ID from the API's allowlist. The API resolves
that ID to server-side connection-string keys and places the ID in the JWT.
Repositories use the JWT's profile for each request; they do not switch a
process-wide connection. Local is the default only in Development. Production
requires an explicit login selection.

The Consumer Sync Scheduler stores its enabled state, repeat interval or
daily/monthly schedule, time zone, and last-run summary in
`assetpulse.consumer_sync_schedule` in that profile's default database. The API
restores enabled Quartz jobs from these records at startup; enabling a schedule
also queues an initial sync.

`appsettings.json` contains no connection strings or JWT signing key. Configure
the local values in Development user secrets, or configure the mapped keys with
deployment secrets/environment variables. For example:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<local-secret>" --project src/GenusPulse.API
dotnet user-secrets set "ConnectionStrings:ConsumerConnection" "<local-secret>" --project src/GenusPulse.API
dotnet user-secrets set "ConnectionStrings:MDMSConnection" "<local-secret>" --project src/GenusPulse.API
dotnet user-secrets set "Jwt:Key" "<new-random-key-at-least-32-bytes>" --project src/GenusPulse.API
```

For Development, add the initial password to the existing untracked API
`secrets.json` file:

```json
{
  "BootstrapAdmin": {
    "Password": "<strong-initial-password>"
  }
}
```

For production, provide connection values using their configured aliases, such
as `ConnectionStrings__TN32ProdDefault`, `ConnectionStrings__TN32ProdConsumer`,
and `ConnectionStrings__TN32ProdMDMS`, and provide
`BootstrapAdmin__Password` from the deployment secret store. Never put
production secrets in `appsettings.json` or return them from an API.

## Other SQL

- `queries/consumer_number_meter_installation_search.sql` is a standalone
  reference query for the existing `assetmanagement` database.
- `dev/benchmark_seed.sql` inserts synthetic meter rows for volume testing.
  Use it only in a disposable database.
