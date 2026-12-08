using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace AssetPulse.Infrastructure.Persistence;

public class DatabaseInitializer(IConfiguration config, ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync()
    {
        await using var conn = new NpgsqlConnection(config.GetConnectionString("DefaultConnection"));
        await conn.OpenAsync();

        await conn.ExecuteAsync("CREATE SCHEMA IF NOT EXISTS assetpulse;");

        await CreateUserSchemaExtensionsAsync(conn);
        await CreatePermissionTablesAsync(conn);
        await CreateMiTablesAsync(conn);
        await CreateMiStoredProceduresAsync(conn);
        await SeedPermissionsAsync(conn);
        await SeedMiDataAsync(conn);
        await BootstrapUsersAsync(conn);

        logger.LogInformation("AssetPulse schema initialized successfully.");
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

    // ── Seed canonical permissions ──
    private static async Task SeedPermissionsAsync(NpgsqlConnection conn)
    {
        var permissions = new[]
        {
            ("dashboard:read",           "dashboard",     "Read",     "View dashboard"),
            ("metertracker:read",        "metertracker",  "Read",     "View meter number tracker"),
            ("metertracker:export",      "metertracker",  "Export",   "Export meter tracker data"),
            ("consumersearch:read",      "metertracker",  "Consumer Search", "Search consumers in tracker"),
            ("users:read",               "users",         "Read",     "View users"),
            ("users:create",             "users",         "Create",   "Create users"),
            ("users:update",             "users",         "Update",   "Update users"),
            ("users:deactivate",         "users",         "Deactivate","Deactivate users"),
            ("roles:read",               "roles",         "Read",     "View roles and permissions"),
            ("roles:manage",             "roles",         "Manage",   "Create/edit/delete roles and assign permissions"),
        };

        foreach (var (key, menuKey, label, desc) in permissions)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO assetpulse.permissions (key, menu_key, label, description)
                VALUES (@Key, @MenuKey, @Label, @Desc)
                ON CONFLICT (key) DO NOTHING",
                new { Key = key, MenuKey = menuKey, Label = label, Desc = desc });
        }

        // Seed roles: Administrator (read+write) and Viewer (read-only)
        await conn.ExecuteAsync(@"
            INSERT INTO assetpulse.roles (role_name, description, is_active, is_system, created_date)
            VALUES ('Administrator', 'Full read and write access', true, true, NOW())
            ON CONFLICT (role_name) DO UPDATE SET is_system = true;

            INSERT INTO assetpulse.roles (role_name, description, is_active, is_system, created_date)
            VALUES ('Viewer', 'Read-only access', true, false, NOW())
            ON CONFLICT (role_name) DO NOTHING;
        ");

        // Grant ALL permissions to Administrator
        await conn.ExecuteAsync(@"
            INSERT INTO assetpulse.role_permissions (role_id, permission_id)
            SELECT r.id, p.id
            FROM assetpulse.roles r
            CROSS JOIN assetpulse.permissions p
            WHERE r.role_name = 'Administrator'
            ON CONFLICT DO NOTHING;
        ");

        // Grant only READ permissions to Viewer
        await conn.ExecuteAsync(@"
            INSERT INTO assetpulse.role_permissions (role_id, permission_id)
            SELECT r.id, p.id
            FROM assetpulse.roles r
            JOIN assetpulse.permissions p ON p.key LIKE '%:read'
            WHERE r.role_name = 'Viewer'
            ON CONFLICT DO NOTHING;
        ");
    }

    // ── Bootstrap users — always runs, upserts admin + user ──
    private async Task BootstrapUsersAsync(NpgsqlConnection conn)
    {
        await UpsertUserAsync(conn, "admin", "admin@123", "Admin",  "User",  "admin@assetpulse.local", "Administrator");
        await UpsertUserAsync(conn, "user",  "user@123",  "System", "User",  "user@assetpulse.local",  "Viewer");
    }

    private async Task UpsertUserAsync(NpgsqlConnection conn,
        string username, string password, string firstName, string lastName,
        string email, string roleName)
    {
        var roleId = await conn.ExecuteScalarAsync<long>(
            "SELECT id FROM assetpulse.roles WHERE role_name = @RoleName LIMIT 1",
            new { RoleName = roleName });

        var exists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM assetpulse.users WHERE user_name = @Username AND is_deleted = false)",
            new { Username = username });

        long userId;
        if (exists)
        {
            await conn.ExecuteAsync(
                "UPDATE assetpulse.users SET login_password = @Password WHERE user_name = @Username",
                new { Password = password, Username = username });
            userId = await conn.ExecuteScalarAsync<long>(
                "SELECT id FROM assetpulse.users WHERE user_name = @Username",
                new { Username = username });
            logger.LogInformation("Password reset for user: {Username}", username);
        }
        else
        {
            userId = await conn.ExecuteScalarAsync<long>(@"
                INSERT INTO assetpulse.users
                    (user_name, login_password, first_name, last_name, email,
                     is_active, is_deleted, must_change_password, created_date)
                VALUES (@Username, @Password, @FirstName, @LastName, @Email,
                        true, false, false, NOW())
                RETURNING id",
                new { Username = username, Password = password,
                      FirstName = firstName, LastName = lastName, Email = email });
            logger.LogInformation("User created: {Username}", username);
        }

        await conn.ExecuteAsync(@"
            INSERT INTO assetpulse.user_roles (user_id, role_id, is_deleted, created_at)
            VALUES (@UserId, @RoleId, false, NOW())
            ON CONFLICT (user_id, role_id) DO NOTHING",
            new { UserId = userId, RoleId = roleId });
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
            CREATE OR REPLACE FUNCTION assetpulse.sp_get_dashboard()
            RETURNS TABLE (
                total_installations BIGINT, inventory_count BIGINT, installed_count BIGINT,
                replaced_count BIGINT, synced_count BIGINT, pending_count BIGINT, failed_count BIGINT
            ) LANGUAGE plpgsql AS $func$
            BEGIN
                RETURN QUERY
                SELECT
                    COUNT(*)                                                       AS total_installations,
                    COUNT(*) FILTER (WHERE lifecycle_stage = 'inventory')         AS inventory_count,
                    COUNT(*) FILTER (WHERE lifecycle_stage = 'installed')         AS installed_count,
                    COUNT(*) FILTER (WHERE lifecycle_stage = 'replaced')          AS replaced_count,
                    COUNT(*) FILTER (WHERE overall_sync_status = 'synced')        AS synced_count,
                    COUNT(*) FILTER (WHERE overall_sync_status = 'pending')       AS pending_count,
                    COUNT(*) FILTER (WHERE overall_sync_status = 'failed')        AS failed_count
                FROM assetpulse.meter_installation;
            END;
            $func$;
        ");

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

    // ── Seed 500 MI records ──
    private static async Task SeedMiDataAsync(NpgsqlConnection conn)
    {
        var count = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM assetpulse.meter_installation");
        if (count > 0) return;

        var installTypes = new[] { "DT", "HTCT", "WC", "LTCT" };
        var lifecycles   = new[] { "inventory", "installed", "replaced" };
        var zones        = new[] { "Jaipur", "Jodhpur", "Kota", "Ajmer", "Bikaner" };
        var circles      = new[] { "JCC-North", "JCC-South", "JDC-North", "KTC-Central", "AJC-North" };
        var divisions    = new[] { "XEN_CD-7_JCC", "XEN_CD-8_JCC", "XEN_CD-9_JDC", "XEN_CD-10_KTC", "XEN_CD-11_AJC" };
        var subdivisions = new[] { "AEN_G-IV_JHOTWARA", "AEN_G-V_MANSAROVAR", "AEN_G-VI_VAISHALI", "AEN_G-VII_SANGANER", "AEN_G-VIII_TONK" };
        var substations  = new[] { "33/11KV KARDHANI SUBSTATION", "33/11KV MANSAROVAR SUBSTATION", "33/11KV VAISHALI SUBSTATION", "33/11KV SANGANER SUBSTATION", "33/11KV TONK ROAD SUBSTATION", "33/11KV SITAPURA SUBSTATION", "33/11KV MALVIYA NAGAR SUBSTATION", "33/11KV JAGATPURA SUBSTATION" };
        var events       = new[] { "Initial Sync", "NSC", "MCO", "Attribute Change", "Internal Update" };
        var channels     = new[] { "WFM", "CIS", "SAP", "MDM", "Manual" };
        var consumers    = new[] { "TESTSolarmeter1", "Rajesh Kumar", "Sunita Devi", "Mohan Lal", "Priya Sharma", "Vikram Singh", "Anita Gupta", "Suresh Yadav", "Kavita Joshi", "Ramesh Patel" };
        var targets      = new[] { "Asset", "MI", "Consumer", "SPM" };
        var operations   = new[] { "InitialSync", "NSC", "MCO", "AttributeChange", "InternalUpdate" };
        var naMap = new Dictionary<string, HashSet<string>>
        {
            ["Asset"]    = new() { "NSC", "MCO" },
            ["SPM"]      = new() { "InitialSync", "InternalUpdate" },
            ["Consumer"] = new() { "InternalUpdate" },
            ["MI"]       = new()
        };
        var failReasons = new[] { "CIS gateway timeout", "Circle Code missing", "Duplicate meter number", "SPM endpoint unreachable" };

        for (int i = 1; i <= 500; i++)
        {
            var id          = $"mi_{i:D6}";
            var meterNo     = (10000000 + i * 7 + (i % 13) * 100).ToString();
            var installType = installTypes[i % 4];
            var zoneIdx     = i % 5;
            var lifecycle   = lifecycles[i % 3];
            var installedOn = DateTime.UtcNow.AddDays(-(i % 180)).AddHours(-(i % 24));

            await conn.ExecuteAsync(@"
                INSERT INTO assetpulse.meter_installation
                    (id, meter_no, install_type, consumer_name, consumer_no, dt_code, dt_name,
                     zone, circle, division, sub_division, substation,
                     installed_on, lifecycle_stage, overall_sync_status, last_event,
                     created_by, approved_by, source_channel, created_on)
                VALUES
                    (@Id, @MeterNo, @InstallType, @ConsumerName, @ConsumerNo, @DtCode, @DtName,
                     @Zone, @Circle, @Division, @SubDivision, @Substation,
                     @InstalledOn, @Lifecycle, 'pending', @LastEvent,
                     @CreatedBy, @ApprovedBy, @SourceChannel, @InstalledOn)
                ON CONFLICT (id) DO NOTHING",
                new
                {
                    Id           = id,
                    MeterNo      = meterNo,
                    InstallType  = installType,
                    ConsumerName = consumers[i % consumers.Length],
                    ConsumerNo   = i % 5 == 0 ? "" : $"KNO{(100000 + i):D8}",
                    DtCode       = (1000000000 + i * 3).ToString(),
                    DtName       = $"DT-{i:D5}",
                    Zone         = zones[zoneIdx],
                    Circle       = circles[zoneIdx],
                    Division     = divisions[i % 5],
                    SubDivision  = subdivisions[i % 5],
                    Substation   = substations[i % 8],
                    InstalledOn  = installedOn,
                    Lifecycle    = lifecycle,
                    LastEvent    = events[i % 5],
                    CreatedBy    = i % 3 == 0 ? "admin" : "user1",
                    ApprovedBy   = i % 2 == 0 ? "approver1" : (string?)null,
                    SourceChannel = channels[i % 5]
                });

            bool hasFailed = false, hasPending = false;
            foreach (var target in targets)
            {
                foreach (var op in operations)
                {
                    var clId = $"cl_{id}_{target.ToLower()}_{op.ToLower()}";
                    string clStatus;
                    if (naMap[target].Contains(op))
                        clStatus = "not_applicable";
                    else
                    {
                        var roll = Math.Abs(i * 31 + (target + op).GetHashCode()) % 10;
                        clStatus = roll < 6 ? "synced" : roll < 8 ? "pending" : "failed";
                    }
                    if (clStatus == "failed")  hasFailed  = true;
                    if (clStatus == "pending") hasPending = true;

                    await conn.ExecuteAsync(@"
                        INSERT INTO assetpulse.communication_log
                            (id, meter_installation_id, target_system, operation, status,
                             failure_reason, retry_count, retry_limit,
                             request_payload, response_payload, http_status, latency_ms, last_attempt, created_on)
                        VALUES
                            (@Id, @MiId, @Target, @Op, @Status,
                             @FailureReason, @RetryCount, 3,
                             @ReqPayload, @RespPayload, @HttpStatus, @Latency, @LastAttempt, @CreatedOn)
                        ON CONFLICT (meter_installation_id, target_system, operation) DO NOTHING",
                        new
                        {
                            Id            = clId,
                            MiId          = id,
                            Target        = target,
                            Op            = op,
                            Status        = clStatus,
                            FailureReason = clStatus == "failed" ? failReasons[i % failReasons.Length] : null,
                            RetryCount    = clStatus == "failed" ? i % 3 : 0,
                            ReqPayload    = clStatus != "not_applicable" ? $"{{\"meterNo\":\"{meterNo}\",\"target\":\"{target}\",\"op\":\"{op}\"}}" : null,
                            RespPayload   = clStatus == "synced" ? "{\"status\":200,\"accepted_rows\":1}" : clStatus == "failed" ? "{\"status\":500,\"error\":\"Sync failed\"}" : null,
                            HttpStatus    = clStatus == "synced" ? 200 : clStatus == "failed" ? 500 : clStatus == "pending" ? 202 : (int?)null,
                            Latency       = clStatus != "not_applicable" ? (double?)(50 + i % 500) : null,
                            LastAttempt   = clStatus != "not_applicable" ? installedOn.AddMinutes(5) : (DateTime?)null,
                            CreatedOn     = installedOn
                        });
                }
            }

            var overallStatus = hasFailed ? "failed" : hasPending ? "pending" : "synced";
            await conn.ExecuteAsync(
                "UPDATE assetpulse.meter_installation SET overall_sync_status = @Status WHERE id = @Id",
                new { Status = overallStatus, Id = id });
        }
    }
}
