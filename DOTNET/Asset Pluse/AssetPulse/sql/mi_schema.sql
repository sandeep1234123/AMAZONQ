-- ============================================================
-- AssetPulse — Meter Installation Sync Console
-- Schema: assetpulse
-- ============================================================

CREATE SCHEMA IF NOT EXISTS assetpulse;

-- ============================================================
-- METER INSTALLATION
-- ============================================================
CREATE TABLE IF NOT EXISTS assetpulse.meter_installation (
    id                  VARCHAR(50)  PRIMARY KEY,
    meter_no            VARCHAR(50)  NOT NULL,
    install_type        VARCHAR(20)  NOT NULL,   -- DT, HTCT, WC, LTCT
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
    lifecycle_stage     VARCHAR(20)  NOT NULL DEFAULT 'inventory', -- inventory, installed, replaced
    overall_sync_status VARCHAR(20)  NOT NULL DEFAULT 'pending',   -- synced, pending, failed
    last_event          VARCHAR(50)  NOT NULL DEFAULT '',
    superseded_by_id    VARCHAR(50)  REFERENCES assetpulse.meter_installation(id),
    created_by          VARCHAR(100) NOT NULL DEFAULT '',
    approved_by         VARCHAR(100),
    source_channel      VARCHAR(100) NOT NULL DEFAULT '',
    created_on          TIMESTAMP    NOT NULL DEFAULT NOW(),
    last_modified_on    TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_mi_meter_no        ON assetpulse.meter_installation(meter_no);
CREATE INDEX IF NOT EXISTS idx_mi_consumer_no     ON assetpulse.meter_installation(consumer_no);
CREATE INDEX IF NOT EXISTS idx_mi_lifecycle       ON assetpulse.meter_installation(lifecycle_stage);
CREATE INDEX IF NOT EXISTS idx_mi_sync_status     ON assetpulse.meter_installation(overall_sync_status);
CREATE INDEX IF NOT EXISTS idx_mi_installed_on    ON assetpulse.meter_installation(installed_on);
CREATE INDEX IF NOT EXISTS idx_mi_zone            ON assetpulse.meter_installation(zone);
CREATE INDEX IF NOT EXISTS idx_mi_circle          ON assetpulse.meter_installation(circle);
CREATE INDEX IF NOT EXISTS idx_mi_division        ON assetpulse.meter_installation(division);
CREATE INDEX IF NOT EXISTS idx_mi_install_type    ON assetpulse.meter_installation(install_type);

-- ============================================================
-- COMMUNICATION LOG  (payload + sync cell per target/operation)
-- ============================================================
CREATE TABLE IF NOT EXISTS assetpulse.communication_log (
    id                      VARCHAR(50)  PRIMARY KEY,
    meter_installation_id   VARCHAR(50)  NOT NULL REFERENCES assetpulse.meter_installation(id),
    target_system           VARCHAR(50)  NOT NULL,  -- Asset, MI, Consumer, SPM
    operation               VARCHAR(50)  NOT NULL,  -- InitialSync, NSC, MCO, AttributeChange, InternalUpdate
    status                  VARCHAR(20)  NOT NULL DEFAULT 'pending', -- synced, pending, failed, not_applicable
    failure_reason          TEXT,
    retry_count             INT          NOT NULL DEFAULT 0,
    retry_limit             INT          NOT NULL DEFAULT 3,
    request_payload         TEXT,
    response_payload        TEXT,
    http_status             INT,
    latency_ms              DOUBLE PRECISION,
    last_attempt            TIMESTAMP,
    created_on              TIMESTAMP    NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_cl_mi_id       ON assetpulse.communication_log(meter_installation_id);
CREATE INDEX IF NOT EXISTS idx_cl_status      ON assetpulse.communication_log(status);
CREATE INDEX IF NOT EXISTS idx_cl_target      ON assetpulse.communication_log(target_system);
CREATE INDEX IF NOT EXISTS idx_cl_operation   ON assetpulse.communication_log(operation);
CREATE UNIQUE INDEX IF NOT EXISTS idx_cl_unique ON assetpulse.communication_log(meter_installation_id, target_system, operation);

-- ============================================================
-- RETRY LOG
-- ============================================================
CREATE TABLE IF NOT EXISTS assetpulse.retry_log (
    id                      VARCHAR(50)  PRIMARY KEY,
    communication_log_id    VARCHAR(50)  NOT NULL REFERENCES assetpulse.communication_log(id),
    meter_installation_id   VARCHAR(50)  NOT NULL,
    target_system           VARCHAR(50)  NOT NULL,
    operation               VARCHAR(50)  NOT NULL,
    retried_by              VARCHAR(100) NOT NULL,
    retried_on              TIMESTAMP    NOT NULL DEFAULT NOW(),
    result_status           VARCHAR(20)  NOT NULL DEFAULT 'pending'
);

CREATE INDEX IF NOT EXISTS idx_rl_mi_id ON assetpulse.retry_log(meter_installation_id);
CREATE INDEX IF NOT EXISTS idx_rl_cl_id ON assetpulse.retry_log(communication_log_id);

-- ============================================================
-- STORED PROCEDURES
-- ============================================================

-- sp_SearchMeter
CREATE OR REPLACE FUNCTION assetpulse.sp_search_meter(
    p_meter_no      VARCHAR,
    p_consumer_no   VARCHAR,
    p_search        VARCHAR,
    p_install_types VARCHAR[],
    p_date_from     TIMESTAMP,
    p_date_to       TIMESTAMP,
    p_sync_status   VARCHAR,
    p_zone          VARCHAR,
    p_circle        VARCHAR,
    p_division      VARCHAR,
    p_sub_division  VARCHAR,
    p_substation    VARCHAR,
    p_lifecycle     VARCHAR,
    p_page          INT,
    p_page_size     INT
) RETURNS TABLE (
    id VARCHAR, meter_no VARCHAR, install_type VARCHAR, consumer_name VARCHAR,
    consumer_no VARCHAR, dt_code VARCHAR, dt_name VARCHAR,
    zone VARCHAR, circle VARCHAR, division VARCHAR, sub_division VARCHAR, substation VARCHAR,
    installed_on TIMESTAMP, lifecycle_stage VARCHAR, overall_sync_status VARCHAR,
    last_event VARCHAR, created_by VARCHAR, approved_by VARCHAR,
    source_channel VARCHAR, created_on TIMESTAMP, total_count BIGINT
) LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    WITH filtered AS (
        SELECT mi.*
        FROM assetpulse.meter_installation mi
        WHERE (p_meter_no   IS NULL OR mi.meter_no   ILIKE '%' || p_meter_no   || '%')
          AND (p_consumer_no IS NULL OR mi.consumer_no ILIKE '%' || p_consumer_no || '%')
          AND (p_search IS NULL OR (
                mi.dt_name      ILIKE '%' || p_search || '%' OR
                mi.dt_code      ILIKE '%' || p_search || '%' OR
                mi.consumer_name ILIKE '%' || p_search || '%'
              ))
          AND (p_install_types IS NULL OR mi.install_type = ANY(p_install_types))
          AND (p_date_from IS NULL OR mi.installed_on >= p_date_from)
          AND (p_date_to   IS NULL OR mi.installed_on <= p_date_to)
          AND (p_sync_status IS NULL OR p_sync_status = 'all' OR mi.overall_sync_status = p_sync_status)
          AND (p_zone        IS NULL OR mi.zone        = p_zone)
          AND (p_circle      IS NULL OR mi.circle      = p_circle)
          AND (p_division    IS NULL OR mi.division    = p_division)
          AND (p_sub_division IS NULL OR mi.sub_division = p_sub_division)
          AND (p_substation  IS NULL OR mi.substation  = p_substation)
          AND (p_lifecycle   IS NULL OR mi.lifecycle_stage = p_lifecycle)
    )
    SELECT
        f.id, f.meter_no, f.install_type, f.consumer_name,
        f.consumer_no, f.dt_code, f.dt_name,
        f.zone, f.circle, f.division, f.sub_division, f.substation,
        f.installed_on, f.lifecycle_stage, f.overall_sync_status,
        f.last_event, f.created_by, f.approved_by,
        f.source_channel, f.created_on,
        COUNT(*) OVER() AS total_count
    FROM filtered f
    ORDER BY f.installed_on DESC
    LIMIT p_page_size OFFSET (p_page - 1) * p_page_size;
END;
$$;

-- sp_GetDashboard
CREATE OR REPLACE FUNCTION assetpulse.sp_get_dashboard()
RETURNS TABLE (
    total_installations BIGINT,
    inventory_count     BIGINT,
    installed_count     BIGINT,
    replaced_count      BIGINT,
    synced_count        BIGINT,
    pending_count       BIGINT,
    failed_count        BIGINT
) LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT
        COUNT(*)                                                        AS total_installations,
        COUNT(*) FILTER (WHERE lifecycle_stage = 'inventory')          AS inventory_count,
        COUNT(*) FILTER (WHERE lifecycle_stage = 'installed')          AS installed_count,
        COUNT(*) FILTER (WHERE lifecycle_stage = 'replaced')           AS replaced_count,
        COUNT(*) FILTER (WHERE overall_sync_status = 'synced')         AS synced_count,
        COUNT(*) FILTER (WHERE overall_sync_status = 'pending')        AS pending_count,
        COUNT(*) FILTER (WHERE overall_sync_status = 'failed')         AS failed_count
    FROM assetpulse.meter_installation;
END;
$$;

-- sp_GetPayload
CREATE OR REPLACE FUNCTION assetpulse.sp_get_payload(p_mi_id VARCHAR)
RETURNS TABLE (
    target_system    VARCHAR,
    operation        VARCHAR,
    status           VARCHAR,
    request_payload  TEXT,
    response_payload TEXT,
    http_status      INT,
    latency_ms       DOUBLE PRECISION,
    last_attempt     TIMESTAMP,
    failure_reason   TEXT,
    retry_count      INT,
    retry_limit      INT
) LANGUAGE plpgsql AS $$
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
$$;

-- sp_GetRetryStatus
CREATE OR REPLACE FUNCTION assetpulse.sp_get_retry_status(p_mi_id VARCHAR)
RETURNS TABLE (
    id             VARCHAR,
    target_system  VARCHAR,
    operation      VARCHAR,
    status         VARCHAR,
    failure_reason TEXT,
    retry_count    INT,
    retry_limit    INT,
    last_attempt   TIMESTAMP
) LANGUAGE plpgsql AS $$
BEGIN
    RETURN QUERY
    SELECT cl.id, cl.target_system, cl.operation, cl.status,
           cl.failure_reason, cl.retry_count, cl.retry_limit, cl.last_attempt
    FROM assetpulse.communication_log cl
    WHERE cl.meter_installation_id = p_mi_id
    ORDER BY cl.target_system, cl.operation;
END;
$$;

-- sp_RetrySync
CREATE OR REPLACE FUNCTION assetpulse.sp_retry_sync(
    p_mi_id         VARCHAR,
    p_target_system VARCHAR,
    p_operation     VARCHAR,
    p_retried_by    VARCHAR
) RETURNS VARCHAR LANGUAGE plpgsql AS $$
DECLARE
    v_cl_id      VARCHAR;
    v_retry_count INT;
    v_retry_limit INT;
    v_new_retry_id VARCHAR;
BEGIN
    SELECT id, retry_count, retry_limit
    INTO v_cl_id, v_retry_count, v_retry_limit
    FROM assetpulse.communication_log
    WHERE meter_installation_id = p_mi_id
      AND target_system = p_target_system
      AND operation = p_operation;

    IF v_cl_id IS NULL THEN
        RAISE EXCEPTION 'Communication log not found for mi_id=%, target=%, op=%', p_mi_id, p_target_system, p_operation;
    END IF;

    IF v_retry_count >= v_retry_limit THEN
        RAISE EXCEPTION 'Retry limit exhausted for cl_id=%', v_cl_id;
    END IF;

    UPDATE assetpulse.communication_log
    SET status = 'pending', retry_count = retry_count + 1, last_attempt = NOW()
    WHERE id = v_cl_id;

    v_new_retry_id := 'rl_' || gen_random_uuid()::VARCHAR;
    INSERT INTO assetpulse.retry_log (id, communication_log_id, meter_installation_id, target_system, operation, retried_by, retried_on, result_status)
    VALUES (v_new_retry_id, v_cl_id, p_mi_id, p_target_system, p_operation, p_retried_by, NOW(), 'pending');

    -- Recompute overall_sync_status
    UPDATE assetpulse.meter_installation mi
    SET overall_sync_status = (
        SELECT CASE
            WHEN EXISTS (SELECT 1 FROM assetpulse.communication_log WHERE meter_installation_id = p_mi_id AND status = 'failed')  THEN 'failed'
            WHEN EXISTS (SELECT 1 FROM assetpulse.communication_log WHERE meter_installation_id = p_mi_id AND status = 'pending') THEN 'pending'
            ELSE 'synced'
        END
    )
    WHERE mi.id = p_mi_id;

    RETURN v_new_retry_id;
END;
$$;
