using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using System.Collections.Concurrent;

namespace GenusPulse.Infrastructure.Persistence;

public class DatabaseInitializer(
    DatabaseProfileCatalog profileCatalog,
    IConfiguration configuration,
    ILogger<DatabaseInitializer> logger)
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _initializationLocks =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> _initializedProfiles =
        new(StringComparer.OrdinalIgnoreCase);

    public async Task InitializeAsync(string profileId)
    {
        var bootstrapPassword = configuration["BootstrapAdmin:Password"];
        var initializationLock = _initializationLocks.GetOrAdd(profileId, _ => new SemaphoreSlim(1, 1));
        await initializationLock.WaitAsync();
        try
        {
            if (_initializedProfiles.ContainsKey(profileId))
                return;

            await using var conn = new NpgsqlConnection(profileCatalog.GetConnectionString(profileId, "Default"));
            await conn.OpenAsync();

            await conn.ExecuteAsync("CREATE SCHEMA IF NOT EXISTS assetpulse;");

            await CreateMissingConsumerAuditAsync(conn);
            await CreateConsumerSyncScheduleTableAsync(conn);
            await CreateUserSchemaExtensionsAsync(conn);
            await CreatePermissionTablesAsync(conn);
            await CreateMiTablesAsync(conn);
            await CreateMiStoredProceduresAsync(conn);
            await SeedRolesAndPermissionsAsync(conn);
            await BootstrapAdministratorAsync(conn, bootstrapPassword);

            _initializedProfiles.TryAdd(profileId, 0);
            logger.LogInformation(
                "GenusPulse schema and initial role data initialized for database profile {ProfileId}.",
                profileId);
        }
        finally
        {
            initializationLock.Release();
        }
    }

    private static async Task CreateMissingConsumerAuditAsync(NpgsqlConnection conn)
    {
        await conn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS assetpulse.audit_missing_data_CP (
                id             BIGSERIAL PRIMARY KEY,
                consumer_number VARCHAR(100) NOT NULL,
                action_type    VARCHAR(30) NOT NULL,
                requested_by   BIGINT,
                result         VARCHAR(20) NOT NULL,
                reason         TEXT,
                occurred_on    TIMESTAMP NOT NULL DEFAULT NOW()
            );

            CREATE INDEX IF NOT EXISTS ix_audit_missing_data_cp_consumer_occurred
                ON assetpulse.audit_missing_data_CP (consumer_number, occurred_on DESC);
        ");
    }

    // ── Create assetpulse users / roles / user_roles tables ──
    private static async Task CreateUserSchemaExtensionsAsync(NpgsqlConnection conn)
    {
        await conn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS assetpulse.roles (
                id           BIGSERIAL    PRIMARY KEY,
                role_name    VARCHAR(100) NOT NULL UNIQUE,
                description  VARCHAR(500) NOT NULL DEFAULT '',
                is_active    BOOLEAN      NOT NULL DEFAULT true,
                is_system    BOOLEAN      NOT NULL DEFAULT false,
                created_date TIMESTAMP,
                updated_date TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS assetpulse.users (
                id                   BIGSERIAL    PRIMARY KEY,
                user_name            VARCHAR(100) NOT NULL UNIQUE,
                login_password       VARCHAR(255) NOT NULL,
                first_name           VARCHAR(100),
                last_name            VARCHAR(100),
                email                VARCHAR(200),
                is_active            BOOLEAN      NOT NULL DEFAULT true,
                is_deleted           BOOLEAN      NOT NULL DEFAULT false,
                must_change_password BOOLEAN      NOT NULL DEFAULT true,
                last_login           TIMESTAMP,
                created_date         TIMESTAMP    NOT NULL DEFAULT NOW(),
                updated_date         TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS assetpulse.user_roles (
                id         BIGSERIAL PRIMARY KEY,
                user_id    BIGINT    NOT NULL REFERENCES assetpulse.users(id),
                role_id    BIGINT    NOT NULL REFERENCES assetpulse.roles(id),
                is_deleted BOOLEAN   NOT NULL DEFAULT false,
                created_at TIMESTAMP NOT NULL DEFAULT NOW(),
                UNIQUE(user_id, role_id)
            );
        ");
    }

    // ── Permission + role_permissions + role_audit_log tables ──
    private static async Task CreatePermissionTablesAsync(NpgsqlConnection conn)
    {
        await conn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS assetpulse.permissions (
                id          BIGSERIAL    PRIMARY KEY,
                key         VARCHAR(100) NOT NULL UNIQUE,
                menu_key    VARCHAR(100) NOT NULL,
                label       VARCHAR(200) NOT NULL,
                description VARCHAR(500) NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS assetpulse.role_permissions (
                id            BIGSERIAL PRIMARY KEY,
                role_id       BIGINT NOT NULL REFERENCES assetpulse.roles(id),
                permission_id BIGINT NOT NULL REFERENCES assetpulse.permissions(id),
                UNIQUE(role_id, permission_id)
            );

            CREATE TABLE IF NOT EXISTS assetpulse.role_audit_log (
                id            BIGSERIAL    PRIMARY KEY,
                actor_user_id BIGINT       NOT NULL,
                action        VARCHAR(100) NOT NULL,
                details       TEXT         NOT NULL DEFAULT '',
                occurred_on   TIMESTAMP    NOT NULL DEFAULT NOW()
            );
        ");
    }

    private static async Task SeedRolesAndPermissionsAsync(NpgsqlConnection conn)
    {
        var permissions = new[]
        {
            ("dashboard:read", "dashboard", "Read", "View dashboard"),
            ("metertracker:read", "metertracker", "Read", "View meter number tracker"),
            ("metertracker:export", "metertracker", "Export", "Export meter tracker data"),
            ("consumersearch:read", "metertracker", "Consumer Search", "Search consumers in tracker"),
            ("users:read", "users", "Read", "View users"),
            ("users:create", "users", "Create", "Create users"),
            ("users:update", "users", "Update", "Update users"),
            ("users:deactivate", "users", "Deactivate", "Deactivate users"),
            ("roles:read", "roles", "Read", "View roles and permissions"),
            ("roles:manage", "roles", "Manage", "Create/edit/delete roles and assign permissions"),
            ("nsc:resync:read", "nscresync", "Read", "Search NSC applications for WFM resync"),
            ("nsc:resync:execute", "nscresync", "Execute", "Reset NSC sync state for WFM resynchronization"),
            ("nsc:ubs:read", "nscubs", "Read", "Search meter installation records for UBS repush"),
            ("nsc:ubs:execute", "nscubs", "Execute", "Reset UBS synchronization fields"),
            ("meterinventory:read", "meterinventory", "Read", "Inspect meter asset and related records"),
            ("meterinventory:execute", "meterinventory", "Execute", "Change selected meter status to Inventory"),
            ("reports:read", "reports", "Read", "View consumer exception reports"),
            ("reports:sync", "reports", "Execute", "Push missing consumers to Consumer Portal"),
            ("reports:schedule", "reports", "Schedule", "Configure automatic consumer sync jobs"),
        };

        foreach (var (key, menuKey, label, description) in permissions)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO assetpulse.permissions (key, menu_key, label, description)
                VALUES (@Key, @MenuKey, @Label, @Description)
                ON CONFLICT (key) DO UPDATE
                SET menu_key = EXCLUDED.menu_key,
                    label = EXCLUDED.label,
                    description = EXCLUDED.description",
                new { Key = key, MenuKey = menuKey, Label = label, Description = description });
        }

        await conn.ExecuteAsync(@"
            INSERT INTO assetpulse.roles (role_name, description, is_active, is_system, created_date)
            VALUES ('Administrator', 'Full read and write access', true, true, NOW())
            ON CONFLICT (role_name) DO UPDATE SET is_system = true;

            INSERT INTO assetpulse.roles (role_name, description, is_active, is_system, created_date)
            VALUES ('Viewer', 'Read-only access', true, false, NOW())
            ON CONFLICT (role_name) DO NOTHING;

            INSERT INTO assetpulse.role_permissions (role_id, permission_id)
            SELECT r.id, p.id
            FROM assetpulse.roles r
            CROSS JOIN assetpulse.permissions p
            WHERE r.role_name = 'Administrator'
            ON CONFLICT (role_id, permission_id) DO NOTHING;

            INSERT INTO assetpulse.role_permissions (role_id, permission_id)
            SELECT r.id, p.id
            FROM assetpulse.roles r
            JOIN assetpulse.permissions p ON p.key LIKE '%:read'
            WHERE r.role_name = 'Viewer'
            ON CONFLICT (role_id, permission_id) DO NOTHING;
        ");
    }

    private static async Task CreateConsumerSyncScheduleTableAsync(NpgsqlConnection conn)
    {
        await conn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS assetpulse.consumer_sync_schedule (
                profile_id VARCHAR(100) PRIMARY KEY,
                enabled BOOLEAN NOT NULL DEFAULT false,
                schedule_type VARCHAR(20) NOT NULL DEFAULT 'Daily',
                schedule_interval INTEGER NOT NULL DEFAULT 1,
                interval_unit VARCHAR(20) NOT NULL DEFAULT 'Minutes',
                monthly_day INTEGER NOT NULL DEFAULT 1,
                run_at_local_time VARCHAR(5) NOT NULL DEFAULT '02:00',
                time_zone_id VARCHAR(100) NOT NULL DEFAULT 'UTC',
                actor_user_id BIGINT NOT NULL,
                last_run_at_utc TIMESTAMPTZ,
                last_run_status VARCHAR(40),
                last_added_count INTEGER NOT NULL DEFAULT 0,
                last_already_present_count INTEGER NOT NULL DEFAULT 0,
                last_failed_count INTEGER NOT NULL DEFAULT 0,
                last_error TEXT,
                updated_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );
            ALTER TABLE assetpulse.consumer_sync_schedule
                ADD COLUMN IF NOT EXISTS schedule_type VARCHAR(20) NOT NULL DEFAULT 'Daily',
                ADD COLUMN IF NOT EXISTS schedule_interval INTEGER NOT NULL DEFAULT 1,
                ADD COLUMN IF NOT EXISTS interval_unit VARCHAR(20) NOT NULL DEFAULT 'Minutes',
                ADD COLUMN IF NOT EXISTS monthly_day INTEGER NOT NULL DEFAULT 1");
    }

    private async Task BootstrapAdministratorAsync(NpgsqlConnection conn, string? password)
    {
        var roleId = await conn.ExecuteScalarAsync<long>(
            "SELECT id FROM assetpulse.roles WHERE role_name = 'Administrator'");
        var userId = await conn.ExecuteScalarAsync<long?>(@"
            SELECT id FROM assetpulse.users
            WHERE user_name = 'admin' AND is_deleted = false");

        if (userId is null)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "BootstrapAdmin:Password must be configured before creating the initial administrator.");
            }

            userId = await conn.ExecuteScalarAsync<long>(@"
                INSERT INTO assetpulse.users
                    (user_name, login_password, first_name, last_name, email,
                     is_active, is_deleted, must_change_password, created_date)
                VALUES ('admin', @Password, 'Admin', 'User', 'admin@assetpulse.local',
                        true, false, true, NOW())
                RETURNING id",
                new { Password = password });
            logger.LogInformation("Bootstrap administrator account created.");
        }
        else
        {
            logger.LogInformation("Bootstrap administrator account already exists; its password was not changed.");
        }

        await conn.ExecuteAsync(@"
            INSERT INTO assetpulse.user_roles (user_id, role_id, is_deleted, created_at)
            VALUES (@UserId, @RoleId, false, NOW())
            ON CONFLICT (user_id, role_id) DO NOTHING",
            new { UserId = userId.Value, RoleId = roleId });
    }

    // ── MI Console tables ──
    private static async Task CreateMiTablesAsync(NpgsqlConnection conn)
    {
        await conn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS assetpulse.meter_installation (
                id                  VARCHAR(50)  PRIMARY KEY,
                meter_no            VARCHAR(50)  NOT NULL,
                install_type        VARCHAR(20)  NOT NULL,
                consumer_name       VARCHAR(200) NOT NULL DEFAULT '',
                consumer_no         VARCHAR(100) NOT NULL DEFAULT '',
                dt_code             VARCHAR(100) NOT NULL DEFAULT '',
                dt_name             VARCHAR(200) NOT NULL DEFAULT '',
                zone                VARCHAR(100) NOT NULL DEFAULT '',
                circle              VARCHAR(100) NOT NULL DEFAULT '',
                division            VARCHAR(100) NOT NULL DEFAULT '',
                sub_division        VARCHAR(100) NOT NULL DEFAULT '',
                substation          VARCHAR(200) NOT NULL DEFAULT '',
                installed_on        TIMESTAMP    NOT NULL,
                lifecycle_stage     VARCHAR(20)  NOT NULL DEFAULT 'inventory',
                overall_sync_status VARCHAR(20)  NOT NULL DEFAULT 'pending',
                last_event          VARCHAR(50)  NOT NULL DEFAULT '',
                superseded_by_id    VARCHAR(50),
                created_by          VARCHAR(100) NOT NULL DEFAULT '',
                approved_by         VARCHAR(100),
                source_channel      VARCHAR(100) NOT NULL DEFAULT '',
                created_on          TIMESTAMP    NOT NULL DEFAULT NOW(),
                last_modified_on    TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS assetpulse.communication_log (
                id                    VARCHAR(50) PRIMARY KEY,
                meter_installation_id VARCHAR(50) NOT NULL,
                target_system         VARCHAR(50) NOT NULL,
                operation             VARCHAR(50) NOT NULL,
                status                VARCHAR(20) NOT NULL DEFAULT 'pending',
                failure_reason        TEXT,
                retry_count           INT         NOT NULL DEFAULT 0,
                retry_limit           INT         NOT NULL DEFAULT 3,
                request_payload       TEXT,
                response_payload      TEXT,
                http_status           INT,
                latency_ms            DOUBLE PRECISION,
                last_attempt          TIMESTAMP,
                created_on            TIMESTAMP   NOT NULL DEFAULT NOW(),
                UNIQUE(meter_installation_id, target_system, operation)
            );

            CREATE TABLE IF NOT EXISTS assetpulse.retry_log (
                id                    VARCHAR(50)  PRIMARY KEY,
                communication_log_id  VARCHAR(50)  NOT NULL,
                meter_installation_id VARCHAR(50)  NOT NULL,
                target_system         VARCHAR(50)  NOT NULL,
                operation             VARCHAR(50)  NOT NULL,
                retried_by            VARCHAR(100) NOT NULL,
                retried_on            TIMESTAMP    NOT NULL DEFAULT NOW(),
                result_status         VARCHAR(20)  NOT NULL DEFAULT 'pending'
            );
        ");

        await conn.ExecuteAsync(@"
            CREATE INDEX IF NOT EXISTS idx_mi_meter_no     ON assetpulse.meter_installation(meter_no);
            CREATE INDEX IF NOT EXISTS idx_mi_consumer_no  ON assetpulse.meter_installation(consumer_no);
            CREATE INDEX IF NOT EXISTS idx_mi_lifecycle    ON assetpulse.meter_installation(lifecycle_stage);
            CREATE INDEX IF NOT EXISTS idx_mi_sync_status  ON assetpulse.meter_installation(overall_sync_status);
            CREATE INDEX IF NOT EXISTS idx_mi_installed_on ON assetpulse.meter_installation(installed_on);
            CREATE INDEX IF NOT EXISTS idx_cl_mi_id        ON assetpulse.communication_log(meter_installation_id);
            CREATE INDEX IF NOT EXISTS idx_cl_status       ON assetpulse.communication_log(status);
            CREATE INDEX IF NOT EXISTS idx_rl_mi_id        ON assetpulse.retry_log(meter_installation_id);
        ");
    }

    // ── Stored procedures ──
    private static async Task CreateMiStoredProceduresAsync(NpgsqlConnection conn)
    {
        await conn.ExecuteAsync(@"
            CREATE OR REPLACE FUNCTION assetpulse.sp_retry_sync(
                p_mi_id VARCHAR, p_target_system VARCHAR, p_operation VARCHAR, p_retried_by VARCHAR
            ) RETURNS VARCHAR LANGUAGE plpgsql AS $func$
            DECLARE
                v_cl_id       VARCHAR;
                v_retry_count INT;
                v_retry_limit INT;
                v_new_id      VARCHAR;
            BEGIN
                SELECT id, retry_count, retry_limit
                INTO v_cl_id, v_retry_count, v_retry_limit
                FROM assetpulse.communication_log
                WHERE meter_installation_id = p_mi_id
                  AND target_system = p_target_system
                  AND operation     = p_operation;

                IF v_cl_id IS NULL THEN RAISE EXCEPTION 'Communication log not found'; END IF;
                IF v_retry_count >= v_retry_limit THEN RAISE EXCEPTION 'Retry limit exhausted'; END IF;

                UPDATE assetpulse.communication_log
                SET status = 'pending', retry_count = retry_count + 1, last_attempt = NOW()
                WHERE id = v_cl_id;

                v_new_id := 'rl_' || gen_random_uuid()::VARCHAR;
                INSERT INTO assetpulse.retry_log
                    (id, communication_log_id, meter_installation_id, target_system, operation, retried_by, retried_on, result_status)
                VALUES (v_new_id, v_cl_id, p_mi_id, p_target_system, p_operation, p_retried_by, NOW(), 'pending');

                UPDATE assetpulse.meter_installation
                SET overall_sync_status = (
                    SELECT CASE
                        WHEN EXISTS (SELECT 1 FROM assetpulse.communication_log WHERE meter_installation_id = p_mi_id AND status = 'failed')  THEN 'failed'
                        WHEN EXISTS (SELECT 1 FROM assetpulse.communication_log WHERE meter_installation_id = p_mi_id AND status = 'pending') THEN 'pending'
                        ELSE 'synced'
                    END
                )
                WHERE id = p_mi_id;

                RETURN v_new_id;
            END;
            $func$;
        ");
    }
}
