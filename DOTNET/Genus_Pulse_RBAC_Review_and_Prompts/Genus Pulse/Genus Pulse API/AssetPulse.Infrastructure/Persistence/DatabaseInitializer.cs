using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace GenusPulse.Infrastructure.Persistence;

public class DatabaseInitializer(IConfiguration config, ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync()
    {
        await using var conn = new NpgsqlConnection(config.GetConnectionString("DefaultConnection"));
        await conn.OpenAsync();

        // Create assetpulse schema for MI Console tables only
        // public.users, public.roles, public.user_roles already exist in the real DB
        await conn.ExecuteAsync("CREATE SCHEMA IF NOT EXISTS assetpulse;");

        await CreateMonitoringTablesAsync(conn);
        await CreateMiTablesAsync(conn);
        await CreateMiStoredProceduresAsync(conn);
        await SeedMiDataAsync(conn);
        await SeedDefaultUsersAsync(conn);

        logger.LogInformation("GenusPulse schema initialized successfully.");
    }

    // ── Monitoring tables (audit, health, scheduler, metrics) ──
    private static async Task CreateMonitoringTablesAsync(NpgsqlConnection conn)
    {
        await conn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS assetpulse.audit_log (
                id              BIGSERIAL PRIMARY KEY,
                correlation_id  VARCHAR(100),
                api_name        VARCHAR(200),
                module          VARCHAR(100),
                action          VARCHAR(100),
                request_json    TEXT,
                response_json   TEXT,
                status          VARCHAR(50),
                created_by      VARCHAR(100),
                created_date    TIMESTAMP NOT NULL DEFAULT NOW()
            );

            CREATE TABLE IF NOT EXISTS assetpulse.error_log (
                id              BIGSERIAL PRIMARY KEY,
                correlation_id  VARCHAR(100),
                module          VARCHAR(100),
                api_name        VARCHAR(200),
                exception       TEXT,
                stack_trace     TEXT,
                severity        VARCHAR(50) DEFAULT 'Error',
                occurred_on     TIMESTAMP NOT NULL DEFAULT NOW()
            );

            CREATE TABLE IF NOT EXISTS assetpulse.api_health_status (
                id              BIGSERIAL PRIMARY KEY,
                api_name        VARCHAR(200),
                health_status   VARCHAR(50),
                response_time   DOUBLE PRECISION,
                cpu_usage       DOUBLE PRECISION,
                memory_usage    DOUBLE PRECISION,
                database_status VARCHAR(50),
                redis_status    VARCHAR(50),
                rabbitmq_status VARCHAR(50),
                kafka_status    VARCHAR(50),
                last_checked    TIMESTAMP NOT NULL DEFAULT NOW()
            );

            CREATE TABLE IF NOT EXISTS assetpulse.utility_status (
                id                   BIGSERIAL PRIMARY KEY,
                utility_name         VARCHAR(200),
                api_name             VARCHAR(200),
                health_status        VARCHAR(50),
                response_time        DOUBLE PRECISION,
                availability         DOUBLE PRECISION,
                last_successful_call TIMESTAMP,
                last_failed_call     TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS assetpulse.scheduler_execution_status (
                id                BIGSERIAL PRIMARY KEY,
                scheduler_name    VARCHAR(200),
                start_time        TIMESTAMP,
                end_time          TIMESTAMP,
                duration          DOUBLE PRECISION,
                status            VARCHAR(50),
                records_processed BIGINT DEFAULT 0,
                records_failed    BIGINT DEFAULT 0,
                next_execution    TIMESTAMP,
                last_execution    TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS assetpulse.api_execution_metrics (
                id                     BIGSERIAL PRIMARY KEY,
                api_name               VARCHAR(200),
                request_count          BIGINT DEFAULT 0,
                success_count          BIGINT DEFAULT 0,
                failure_count          BIGINT DEFAULT 0,
                retry_count            BIGINT DEFAULT 0,
                average_execution_time DOUBLE PRECISION,
                maximum_execution_time DOUBLE PRECISION,
                minimum_execution_time DOUBLE PRECISION,
                recorded_date          DATE NOT NULL DEFAULT CURRENT_DATE
            );
        ");
    }

    // ── MI Console tables ────────────────────────────────────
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

    // ── Stored procedures ────────────────────────────────────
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
            CREATE OR REPLACE FUNCTION assetpulse.sp_get_payload(p_mi_id VARCHAR)
            RETURNS TABLE (
                target_system VARCHAR, operation VARCHAR, status VARCHAR,
                request_payload TEXT, response_payload TEXT,
                http_status INT, latency_ms DOUBLE PRECISION, last_attempt TIMESTAMP,
                failure_reason TEXT, retry_count INT, retry_limit INT
            ) LANGUAGE plpgsql AS $func$
            BEGIN
                RETURN QUERY
                SELECT cl.target_system, cl.operation, cl.status,
                       cl.request_payload, cl.response_payload,
                       cl.http_status, cl.latency_ms, cl.last_attempt,
                       cl.failure_reason, cl.retry_count, cl.retry_limit
                FROM assetpulse.communication_log cl
                WHERE cl.meter_installation_id = p_mi_id
                ORDER BY cl.target_system, cl.operation;
            END;
            $func$;
        ");

        await conn.ExecuteAsync(@"
            CREATE OR REPLACE FUNCTION assetpulse.sp_get_retry_status(p_mi_id VARCHAR)
            RETURNS TABLE (
                id VARCHAR, target_system VARCHAR, operation VARCHAR, status VARCHAR,
                failure_reason TEXT, retry_count INT, retry_limit INT, last_attempt TIMESTAMP
            ) LANGUAGE plpgsql AS $func$
            BEGIN
                RETURN QUERY
                SELECT cl.id, cl.target_system, cl.operation, cl.status,
                       cl.failure_reason, cl.retry_count, cl.retry_limit, cl.last_attempt
                FROM assetpulse.communication_log cl
                WHERE cl.meter_installation_id = p_mi_id
                ORDER BY cl.target_system, cl.operation;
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

                IF v_cl_id IS NULL THEN
                    RAISE EXCEPTION 'Communication log not found';
                END IF;
                IF v_retry_count >= v_retry_limit THEN
                    RAISE EXCEPTION 'Retry limit exhausted';
                END IF;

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

    // ── Seed default admin user ──────────────────────────────
    private static async Task SeedDefaultUsersAsync(NpgsqlConnection conn)
    {
        // Ensure Administrator role exists
        await conn.ExecuteAsync(@"
            INSERT INTO public.roles (role_code, role_name, is_active)
            VALUES ('ADMIN', 'Administrator', true)
            ON CONFLICT DO NOTHING");

        var adminExists = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM public.users WHERE user_name = 'admin'");
        if (adminExists > 0) return;

        var userId = await conn.ExecuteScalarAsync<long>(@"
            INSERT INTO public.users
                (user_name, login_password, first_name, last_name, email, is_active, is_deleted, created_date)
            VALUES
                ('admin', 'san@123', 'Admin', 'User', 'admin@genuspulse.in', true, false, NOW())
            RETURNING id");

        var roleId = await conn.ExecuteScalarAsync<long>(
            "SELECT id FROM public.roles WHERE role_code = 'ADMIN' LIMIT 1");

        if (roleId > 0)
            await conn.ExecuteAsync(@"
                INSERT INTO public.user_roles (user_id, role_id, is_deleted, created_at)
                VALUES (@UserId, @RoleId, false, NOW())
                ON CONFLICT DO NOTHING",
                new { UserId = userId, RoleId = roleId });
    }

    // ── Seed 500 MI records ──────────────────────────────────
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
        var consumers    = new[] { "TESTSolarmeter1", "Rajesh Kumar", "Sunita Devi", "Mohan Lal", "Priya Sharma", "Vikram Singh", "Anita Gupta", "Suresh Yadav", "Kavita Joshi", "Ramesh Patel", "Deepak Verma", "Neha Agarwal", "Amit Tiwari", "Pooja Mishra", "Sanjay Dubey" };
        var targets      = new[] { "Asset", "MI", "Consumer", "SPM" };
        var operations   = new[] { "InitialSync", "NSC", "MCO", "AttributeChange", "InternalUpdate" };
        var naMap = new Dictionary<string, HashSet<string>>
        {
            ["Asset"]    = new() { "NSC", "MCO" },
            ["SPM"]      = new() { "InitialSync", "InternalUpdate" },
            ["Consumer"] = new() { "InternalUpdate" },
            ["MI"]       = new()
        };
        var failReasons = new[] { "CIS gateway timeout", "Circle Code missing for row 1", "Duplicate meter number", "SPM endpoint unreachable" };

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
                    CreatedBy    = i % 3 == 0 ? "admin" : i % 3 == 1 ? "user1" : "user2",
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
                    {
                        clStatus = "not_applicable";
                    }
                    else
                    {
                        var absRoll = Math.Abs(i * 31 + (target + op).GetHashCode()) % 10;
                        clStatus = absRoll < 6 ? "synced" : absRoll < 8 ? "pending" : "failed";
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
                            ReqPayload    = clStatus != "not_applicable" ? $"{{\"data\":{{\"type\":\"mi_sync\",\"attributes\":{{\"meterNo\":\"{meterNo}\",\"targetSystem\":\"{target}\",\"operation\":\"{op}\"}}}}}}" : null,
                            RespPayload   = clStatus == "synced"  ? $"{{\"status\":200,\"accepted_rows\":1,\"rejected_rows\":0,\"timestamp\":\"{installedOn:O}\"}}" :
                                            clStatus == "failed"  ? "{\"status\":500,\"accepted_rows\":0,\"rejected_rows\":1,\"error\":\"Sync failed\"}" :
                                            clStatus == "pending" ? "{\"status\":202,\"message\":\"Queued\"}" : null,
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
