-- Genus Pulse consolidated schema, tables, views, functions, and procedures.
-- PostgreSQL. Run against the configured application database after verifying
-- that the required legacy public.* source tables and columns exist.
-- Static reference-data INSERT statements are in database/02_seed_data.sql.
-- All indexes are in database/03_indexes.sql and must be run separately.
-- Review DROP/ALTER statements and grants with the DBA before production use.

BEGIN;

CREATE SCHEMA IF NOT EXISTS assetpulse;

-- ---------------------------------------------------------------------------
-- Core authorization tables
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS assetpulse.roles
(
    id           BIGSERIAL PRIMARY KEY,
    role_name    VARCHAR(100) NOT NULL UNIQUE,
    description  VARCHAR(500) NOT NULL DEFAULT '',
    is_active    BOOLEAN NOT NULL DEFAULT TRUE,
    is_system    BOOLEAN NOT NULL DEFAULT FALSE,
    created_date TIMESTAMP,
    updated_date TIMESTAMP
);

CREATE TABLE IF NOT EXISTS assetpulse.users
(
    id                   BIGSERIAL PRIMARY KEY,
    user_name            VARCHAR(100) NOT NULL UNIQUE,
    login_password       VARCHAR(255) NOT NULL,
    first_name           VARCHAR(100),
    last_name            VARCHAR(100),
    email                VARCHAR(200),
    is_active            BOOLEAN NOT NULL DEFAULT TRUE,
    is_deleted           BOOLEAN NOT NULL DEFAULT FALSE,
    must_change_password BOOLEAN NOT NULL DEFAULT TRUE,
    last_login           TIMESTAMP,
    created_date         TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_date         TIMESTAMP
);

CREATE TABLE IF NOT EXISTS assetpulse.user_roles
(
    id         BIGSERIAL PRIMARY KEY,
    user_id    BIGINT NOT NULL REFERENCES assetpulse.users(id),
    role_id    BIGINT NOT NULL REFERENCES assetpulse.roles(id),
    is_deleted BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    UNIQUE (user_id, role_id)
);

CREATE TABLE IF NOT EXISTS assetpulse.permissions
(
    id          BIGSERIAL PRIMARY KEY,
    key         VARCHAR(100) NOT NULL UNIQUE,
    menu_key    VARCHAR(100) NOT NULL,
    label       VARCHAR(200) NOT NULL,
    description VARCHAR(500) NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS assetpulse.role_permissions
(
    id            BIGSERIAL PRIMARY KEY,
    role_id       BIGINT NOT NULL REFERENCES assetpulse.roles(id),
    permission_id BIGINT NOT NULL REFERENCES assetpulse.permissions(id),
    UNIQUE (role_id, permission_id)
);

CREATE TABLE IF NOT EXISTS assetpulse.role_audit_log
(
    id            BIGSERIAL PRIMARY KEY,
    actor_user_id BIGINT NOT NULL,
    action        VARCHAR(100) NOT NULL,
    details       TEXT NOT NULL DEFAULT '',
    occurred_on   TIMESTAMP NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS assetpulse.audit_event
(
    id                  BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    profile_id          VARCHAR(100) NOT NULL,
    event_name          VARCHAR(120) NOT NULL,
    module_name         VARCHAR(100) NOT NULL,
    user_id             BIGINT,
    user_name           VARCHAR(200),
    user_role           VARCHAR(100),
    ip_address          VARCHAR(45),
    device_information  TEXT,
    occurred_at_utc     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    request_id          VARCHAR(200),
    correlation_id      VARCHAR(128),
    old_value           JSONB,
    new_value           JSONB,
    success             BOOLEAN NOT NULL,
    response_status     INTEGER NOT NULL,
    exception_type      VARCHAR(300),
    exception_message   TEXT,
    endpoint            TEXT NOT NULL,
    http_method         VARCHAR(12) NOT NULL,
    execution_time_ms   BIGINT NOT NULL DEFAULT 0,
    server_name         VARCHAR(255) NOT NULL
);

-- ---------------------------------------------------------------------------
-- Meter-installation monitoring tables
-- Note: assetpulse.meter_installation is the application console table. It is
-- distinct from the existing legacy table public.meterinstallation.
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS assetpulse.meter_installation
(
    id                  VARCHAR(50) PRIMARY KEY,
    meter_no            VARCHAR(50) NOT NULL,
    install_type        VARCHAR(20) NOT NULL,
    consumer_name       VARCHAR(200) NOT NULL DEFAULT '',
    consumer_no         VARCHAR(100) NOT NULL DEFAULT '',
    dt_code             VARCHAR(100) NOT NULL DEFAULT '',
    dt_name             VARCHAR(200) NOT NULL DEFAULT '',
    zone                VARCHAR(100) NOT NULL DEFAULT '',
    circle              VARCHAR(100) NOT NULL DEFAULT '',
    division            VARCHAR(100) NOT NULL DEFAULT '',
    sub_division        VARCHAR(100) NOT NULL DEFAULT '',
    substation          VARCHAR(200) NOT NULL DEFAULT '',
    installed_on        TIMESTAMP NOT NULL,
    lifecycle_stage     VARCHAR(20) NOT NULL DEFAULT 'inventory',
    overall_sync_status VARCHAR(20) NOT NULL DEFAULT 'pending',
    last_event          VARCHAR(50) NOT NULL DEFAULT '',
    superseded_by_id    VARCHAR(50),
    created_by          VARCHAR(100) NOT NULL DEFAULT '',
    approved_by         VARCHAR(100),
    source_channel      VARCHAR(100) NOT NULL DEFAULT '',
    created_on          TIMESTAMP NOT NULL DEFAULT NOW(),
    last_modified_on    TIMESTAMP
);

CREATE TABLE IF NOT EXISTS assetpulse.communication_log
(
    id                    VARCHAR(50) PRIMARY KEY,
    meter_installation_id VARCHAR(50) NOT NULL,
    target_system         VARCHAR(50) NOT NULL,
    operation             VARCHAR(50) NOT NULL,
    status                VARCHAR(20) NOT NULL DEFAULT 'pending',
    failure_reason        TEXT,
    retry_count           INT NOT NULL DEFAULT 0,
    retry_limit           INT NOT NULL DEFAULT 3,
    request_payload       TEXT,
    response_payload      TEXT,
    http_status           INT,
    latency_ms            DOUBLE PRECISION,
    last_attempt          TIMESTAMP,
    created_on            TIMESTAMP NOT NULL DEFAULT NOW(),
    UNIQUE (meter_installation_id, target_system, operation)
);

CREATE TABLE IF NOT EXISTS assetpulse.retry_log
(
    id                    VARCHAR(50) PRIMARY KEY,
    communication_log_id  VARCHAR(50) NOT NULL,
    meter_installation_id VARCHAR(50) NOT NULL,
    target_system         VARCHAR(50) NOT NULL,
    operation             VARCHAR(50) NOT NULL,
    retried_by            VARCHAR(100) NOT NULL,
    retried_on            TIMESTAMP NOT NULL DEFAULT NOW(),
    result_status         VARCHAR(20) NOT NULL DEFAULT 'pending'
);










-- ---------------------------------------------------------------------------
-- Auditing tables
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS assetpulse.nsc_wfm_resync_audit
(
    id            BIGSERIAL PRIMARY KEY,
    applicationid TEXT NOT NULL,
    requested_by  TEXT NOT NULL,
    requested_on  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);



CREATE TABLE IF NOT EXISTS assetpulse.nsc_ubs_repush_audit
(
    id                   BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    request_id           UUID NOT NULL,
    meter_installation_id TEXT,
    consumno             TEXT,
    mtrno                TEXT,
    search_type          VARCHAR(20) NOT NULL,
    action_type          VARCHAR(30) NOT NULL DEFAULT 'UBS_REPUSH',
    old_ubssyncremarks   TEXT,
    old_ubssyncrequired  BOOLEAN,
    old_ubssyncdate      TIMESTAMPTZ,
    new_ubssyncremarks   TEXT,
    new_ubssyncrequired  BOOLEAN,
    new_ubssyncdate      TIMESTAMPTZ,
    status               VARCHAR(20) NOT NULL,
    requested_by         TEXT NOT NULL,
    requested_on         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    error_message        TEXT,
    CONSTRAINT ck_nsc_ubs_search_type
        CHECK (search_type IN ('CONSUMER', 'METER')),
    CONSTRAINT ck_nsc_ubs_status
        CHECK (status IN ('SUCCESS', 'FAILED'))
);





CREATE TABLE IF NOT EXISTS assetpulse.meter_inventory_audit
(
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    request_id      UUID NOT NULL,
    meter_no        TEXT NOT NULL,
    old_meter_no    TEXT,
    action_type     VARCHAR(50) NOT NULL,
    status          VARCHAR(20) NOT NULL,
    is_sm_to_sm     BOOLEAN NOT NULL DEFAULT FALSE,
    requested_by    TEXT NOT NULL,
    requested_on    TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    deleted_records JSONB NOT NULL DEFAULT '{}'::jsonb,
    before_state    JSONB NOT NULL DEFAULT '{}'::jsonb,
    after_state     JSONB NOT NULL DEFAULT '{}'::jsonb,
    error_message   TEXT,
    CONSTRAINT ck_meter_inventory_audit_status
        CHECK (status IN ('SUCCESS', 'SKIPPED', 'FAILED'))
);




-- ---------------------------------------------------------------------------
-- Functions created by DatabaseInitializer
-- ---------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION assetpulse.sp_retry_sync
(
    p_mi_id          VARCHAR,
    p_target_system  VARCHAR,
    p_operation      VARCHAR,
    p_retried_by     VARCHAR
)
RETURNS VARCHAR
LANGUAGE plpgsql
AS $func$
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
      AND operation = p_operation;

    IF v_cl_id IS NULL THEN
        RAISE EXCEPTION 'Communication log not found';
    END IF;
    IF v_retry_count >= v_retry_limit THEN
        RAISE EXCEPTION 'Retry limit exhausted';
    END IF;

    UPDATE assetpulse.communication_log
    SET status = 'pending',
        retry_count = retry_count + 1,
        last_attempt = NOW()
    WHERE id = v_cl_id;

    v_new_id := 'rl_' || gen_random_uuid()::VARCHAR;
    INSERT INTO assetpulse.retry_log
    (
        id,
        communication_log_id,
        meter_installation_id,
        target_system,
        operation,
        retried_by,
        retried_on,
        result_status
    )
    VALUES
    (
        v_new_id,
        v_cl_id,
        p_mi_id,
        p_target_system,
        p_operation,
        p_retried_by,
        NOW(),
        'pending'
    );

    UPDATE assetpulse.meter_installation
    SET overall_sync_status =
        (
            SELECT CASE
                WHEN EXISTS
                (
                    SELECT 1 FROM assetpulse.communication_log
                    WHERE meter_installation_id = p_mi_id
                      AND status = 'failed'
                ) THEN 'failed'
                WHEN EXISTS
                (
                    SELECT 1 FROM assetpulse.communication_log
                    WHERE meter_installation_id = p_mi_id
                      AND status = 'pending'
                ) THEN 'pending'
                ELSE 'synced'
            END
        )
    WHERE id = p_mi_id;

    RETURN v_new_id;
END;
$func$;

-- ---------------------------------------------------------------------------
-- Meter inventory procedure
-- The routine is owned by assetpulse and operates on source tables in public.*.
-- ---------------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE assetpulse.sp_change_meters_to_inventory
(
    IN p_meter_numbers VARCHAR[],
    IN p_requested_by TEXT,
    IN p_request_id UUID DEFAULT gen_random_uuid()
)
LANGUAGE plpgsql
AS $procedure$
DECLARE
    v_meter TEXT;
    v_old_meter TEXT;
    v_uan TEXT;
    v_is_sm_to_sm BOOLEAN;
    v_has_installation BOOLEAN;
    v_has_old_details BOOLEAN;
    v_latest_meter_status TEXT;
    v_reason TEXT;
    v_deleted JSONB;
    v_before JSONB;
    v_after JSONB;
    v_count BIGINT;
    v_success INTEGER := 0;
    v_skipped INTEGER := 0;
BEGIN
    IF p_meter_numbers IS NULL
       OR cardinality(p_meter_numbers) = 0 THEN
        RAISE EXCEPTION 'Meter numbers are required';
    END IF;

    IF cardinality(p_meter_numbers) > 1000 THEN
        RAISE EXCEPTION 'Maximum 1000 meters allowed';
    END IF;

    IF p_requested_by IS NULL OR trim(p_requested_by) = '' THEN
        RAISE EXCEPTION 'Requested user is required';
    END IF;

    CREATE TEMP TABLE IF NOT EXISTS tmp_meter_inventory_result
    (
        meter_no TEXT,
        status TEXT,
        reason TEXT
    ) ON COMMIT PRESERVE ROWS;
    TRUNCATE TABLE tmp_meter_inventory_result;

    FOREACH v_meter IN ARRAY p_meter_numbers
    LOOP
        v_meter := trim(v_meter);
        IF v_meter IS NULL OR v_meter = '' THEN
            CONTINUE;
        END IF;

        v_old_meter := NULL;
        v_uan := NULL;
        v_is_sm_to_sm := FALSE;
        v_has_installation := FALSE;
        v_has_old_details := FALSE;
        v_latest_meter_status := NULL;
        v_reason := NULL;
        v_before := '{}'::jsonb;
        v_after := '{}'::jsonb;
        v_deleted := '{}'::jsonb;

        SELECT od.mtrno
        INTO v_old_meter
        FROM public.oldmeterdetails od
        WHERE od.newmtrno = v_meter
        ORDER BY od.mtrno
        LIMIT 1;
        v_has_old_details := FOUND;

        SELECT
            mi.uan,
            COALESCE((mi.extension::jsonb ->> 'isSMToSM')::boolean, FALSE)
        INTO v_uan, v_is_sm_to_sm
        FROM public.meterinstallation mi
        WHERE mi.mtrno = v_meter
        LIMIT 1;
        v_has_installation := FOUND;

        IF NOT v_has_installation AND v_has_old_details THEN
            SELECT ms.mtrstatus::TEXT
            INTO v_latest_meter_status
            FROM public.meterstatus ms
            WHERE ms.mtrno = v_meter
            ORDER BY ms.createddate DESC NULLS LAST
            LIMIT 1;

            v_reason :=
                'Already details found in oldmeterdetails table'
                || ' (newmtrno = ' || v_meter || ')'
                || '; meterinstallation record not found'
                || '; latest meterstatus = '
                || COALESCE(v_latest_meter_status, 'NOT AVAILABLE');

            RAISE NOTICE
                'SKIPPED | Meter No: % | Latest Meter Status: % | Reason: %',
                v_meter,
                COALESCE(v_latest_meter_status, 'NOT AVAILABLE'),
                v_reason;

            INSERT INTO tmp_meter_inventory_result (meter_no, status, reason)
            VALUES (v_meter, 'SKIPPED', v_reason);

            v_before := jsonb_build_object(
                'meter_no', v_meter,
                'old_meter_no', v_old_meter,
                'meterinstallation_found', FALSE,
                'oldmeterdetails_found', TRUE,
                'latest_meterstatus', v_latest_meter_status
            );
            v_after := jsonb_build_object(
                'action', 'NO_CHANGE',
                'reason', v_reason,
                'latest_meterstatus', v_latest_meter_status
            );

            INSERT INTO assetpulse.meter_inventory_audit
            (
                request_id, meter_no, old_meter_no, action_type, status,
                is_sm_to_sm, requested_by, deleted_records,
                before_state, after_state
            )
            VALUES
            (
                p_request_id, v_meter, v_old_meter, 'CHANGE_TO_INVENTORY',
                'SKIPPED', FALSE, p_requested_by, '{}'::jsonb,
                v_before, v_after
            );

            v_skipped := v_skipped + 1;
            CONTINUE;
        END IF;

        PERFORM 1
        FROM public.meter
        WHERE mtrno = v_meter
        FOR UPDATE;

        IF NOT FOUND THEN
            v_reason := 'Meter not found in meter table';
            INSERT INTO tmp_meter_inventory_result (meter_no, status, reason)
            VALUES (v_meter, 'SKIPPED', v_reason);
            RAISE NOTICE 'SKIPPED | Meter No: % | Reason: %', v_meter, v_reason;

            INSERT INTO assetpulse.meter_inventory_audit
            (
                request_id, meter_no, action_type, status,
                requested_by, error_message
            )
            VALUES
            (
                p_request_id, v_meter, 'CHANGE_TO_INVENTORY',
                'SKIPPED', p_requested_by, v_reason
            );

            v_skipped := v_skipped + 1;
            CONTINUE;
        END IF;

        IF COALESCE(v_is_sm_to_sm, FALSE) THEN
            v_reason := 'SM-to-SM meter';
            INSERT INTO tmp_meter_inventory_result (meter_no, status, reason)
            VALUES (v_meter, 'SKIPPED', v_reason);
            RAISE NOTICE 'SKIPPED | Meter No: % | Reason: %', v_meter, v_reason;

            INSERT INTO assetpulse.meter_inventory_audit
            (
                request_id, meter_no, action_type, status,
                is_sm_to_sm, requested_by, error_message
            )
            VALUES
            (
                p_request_id, v_meter, 'CHANGE_TO_INVENTORY',
                'SKIPPED', TRUE, p_requested_by, v_reason
            );

            v_skipped := v_skipped + 1;
            CONTINUE;
        END IF;

        SELECT jsonb_build_object(
            'meter_status', mt.mtrstatus,
            'meter_condition_id', mt.meter_condition_id,
            'remarks', mt.rmks,
            'consumer_no', mi.consumno,
            'uan', mi.uan
        )
        INTO v_before
        FROM public.meter mt
        LEFT JOIN public.meterinstallation mi ON mi.mtrno = mt.mtrno
        WHERE mt.mtrno = v_meter
        LIMIT 1;

        DELETE FROM public.meterimage
        WHERE mtrno = v_meter OR mtrno = v_old_meter;
        GET DIAGNOSTICS v_count = ROW_COUNT;
        v_deleted := v_deleted || jsonb_build_object('meterimage', v_count);

        DELETE FROM public.metersealdetails
        WHERE mtrno = v_meter OR mtrno = v_old_meter;
        GET DIAGNOSTICS v_count = ROW_COUNT;
        v_deleted := v_deleted || jsonb_build_object('metersealdetails', v_count);

        DELETE FROM public.meterreading
        WHERE mtrno = v_meter OR mtrno = v_old_meter;
        GET DIAGNOSTICS v_count = ROW_COUNT;
        v_deleted := v_deleted || jsonb_build_object('meterreading', v_count);

        DELETE FROM public.oldmeterdetails
        WHERE newmtrno = v_meter;
        GET DIAGNOSTICS v_count = ROW_COUNT;
        v_deleted := v_deleted || jsonb_build_object('oldmeterdetails', v_count);

        DELETE FROM public.meterinstallation
        WHERE mtrno = v_meter;
        GET DIAGNOSTICS v_count = ROW_COUNT;
        v_deleted := v_deleted || jsonb_build_object('meterinstallation', v_count);

        IF v_uan IS NOT NULL
           AND NOT EXISTS
           (
               SELECT 1
               FROM public.meterinstallation
               WHERE uan = v_uan
           )
        THEN
            DELETE FROM public.service_connection
            WHERE uan = v_uan;
            GET DIAGNOSTICS v_count = ROW_COUNT;
            v_deleted := v_deleted ||
                jsonb_build_object('service_connection', v_count);
        END IF;

        DELETE FROM public.initialmaster
        WHERE newmeterserialno = v_meter;
        GET DIAGNOSTICS v_count = ROW_COUNT;
        v_deleted := v_deleted || jsonb_build_object('initialmaster', v_count);

        -- LKR deletion remains disabled by request; report zero affected rows.
        v_deleted := v_deleted || jsonb_build_object('lkr_accountid', 0);

        DELETE FROM public.attributechange
        WHERE accountid IN
        (
            SELECT ims.accountid
            FROM public.initialmastersync ims
            WHERE ims.metersrno = v_meter
        );
        GET DIAGNOSTICS v_count = ROW_COUNT;
        v_deleted := v_deleted || jsonb_build_object('attributechange', v_count);

        DELETE FROM public.initialmastersync
        WHERE metersrno = v_meter;
        GET DIAGNOSTICS v_count = ROW_COUNT;
        v_deleted := v_deleted || jsonb_build_object('initialmastersync', v_count);

        DELETE FROM public.meterstatus
        WHERE mtrno = v_meter AND mtrstatus <> 'Inventory';
        GET DIAGNOSTICS v_count = ROW_COUNT;
        v_deleted := v_deleted || jsonb_build_object('meterstatus', v_count);

        UPDATE public.meter
        SET mtrstatus = 'Inventory',
            rmks = 'Inventory',
            meter_condition_id = 1
        WHERE mtrno = v_meter;

        UPDATE public.allocatedmeters
        SET wrktype = 'Meter Installer'
        WHERE mtrno = v_meter;

        SELECT jsonb_build_object(
            'meter_status', mtrstatus,
            'meter_condition_id', meter_condition_id,
            'remarks', rmks
        )
        INTO v_after
        FROM public.meter
        WHERE mtrno = v_meter;

        INSERT INTO assetpulse.meter_inventory_audit
        (
            request_id, meter_no, old_meter_no, action_type, status,
            is_sm_to_sm, requested_by, deleted_records,
            before_state, after_state
        )
        VALUES
        (
            p_request_id, v_meter, v_old_meter, 'CHANGE_TO_INVENTORY',
            'SUCCESS', FALSE, p_requested_by, v_deleted,
            COALESCE(v_before, '{}'::jsonb), COALESCE(v_after, '{}'::jsonb)
        );

        INSERT INTO tmp_meter_inventory_result (meter_no, status, reason)
        VALUES (v_meter, 'SUCCESS', NULL);
        v_success := v_success + 1;

        RAISE NOTICE
            'SUCCESS | Meter No: % | Status changed to Inventory',
            v_meter;
    END LOOP;

    RAISE NOTICE
        'Request ID: % | Success: % | Skipped: %',
        p_request_id, v_success, v_skipped;
END;
$procedure$;

COMMENT ON PROCEDURE assetpulse.sp_change_meters_to_inventory(VARCHAR[], TEXT, UUID)
IS 'Moves selected meters to Inventory. Skips meters missing from meterinstallation but present in oldmeterdetails and audits skipped and successful results.';

DROP PROCEDURE IF EXISTS public.sp_change_meters_to_inventory
(VARCHAR[], TEXT, UUID);

-- ---------------------------------------------------------------------------
-- Static role/permission data is maintained in database/02_seed_data.sql.

-- Meter tracker reporting
-- Prerequisites: public.meter, public.meterinstallation,
-- public.oldmeterdetails, public.meterstatus, hierarchydetails, hierarchy,
-- substation, feedermaster, and dtmaster must already exist with the columns
-- referenced below. This section does not create or alter source-system tables.
-- ---------------------------------------------------------------------------
DROP VIEW IF EXISTS public.v_meter_tracker_unified;
DROP VIEW IF EXISTS public.v_meter_installation_report;
ALTER TABLE public.meterinstallation 
    ADD COLUMN IF NOT EXISTS ubssyncremarks character varying,
    ADD COLUMN IF NOT EXISTS ubssyncrequired boolean,
    ADD COLUMN IF NOT EXISTS ubssyncdate timestamp without time zone;

ALTER TABLE public.oldmeterdetails 
    ADD COLUMN IF NOT EXISTS ubssyncremarks character varying,
	ADD COLUMN IF NOT EXISTS syncremarks character varying,
    ADD COLUMN IF NOT EXISTS ubssyncrequired boolean,
	ADD COLUMN IF NOT EXISTS syncdate timestamp without time zone,   
    ADD COLUMN IF NOT EXISTS ubssyncdate timestamp without time zone;
DO $view$
DECLARE
    hierarchy_columns TEXT;
BEGIN
    SELECT string_agg(
        CASE
            WHEN EXISTS (
                SELECT 1
                FROM public.hierarchydetails hd
                WHERE hd.level = levels.level
            )
            THEN format(
                'h.l%s::text AS l%s, h.l%s_name::text AS l%s_name',
                levels.level, levels.level, levels.level, levels.level)
            ELSE format(
                'NULL::text AS l%s, NULL::text AS l%s_name',
                levels.level, levels.level)
        END,
        ', ' ORDER BY levels.level
    )
    INTO hierarchy_columns
    FROM generate_series(1, 5) AS levels(level);

    EXECUTE format($sql$
        CREATE OR REPLACE VIEW public.v_meter_installation_report AS
        SELECT
            mi.id,
            mi.mtrno AS meter_no,
            mi.instltype AS install_type,
            mi.consumername AS consumer_name,
            mi.consumno AS consumer_no,
            mi.instldate AS installed_on,
            COALESCE(m.mtrstatus::text, 'Installed') AS lifecycle_stage,
            mi.createddate AS created_on,
            mi.createdby AS created_by,
            mi.updated_at AS last_modified_on,
            mi.meter_source,
            mi.nop AS nature_of_premises,
            mi.ubssyncremarks AS nsc_ubs_response,
            mi.ubssyncrequired AS nsc_ubs_required,
            mi.ubssyncdate AS nsc_ubs_sync_date,
            mi.lastattemptsyncdatetime AS nsc_ubs_last_sync_date,
            mi.syncattemptcount AS nsc_ubs_attempt_count,
            mi.ofclhrchy,
            %s,
            NULLIF(split_part(mi.nwdvccode, '/', 1), '') AS substationcode,
            s.substationname,
            NULLIF(split_part(mi.nwdvccode, '/', 2), '') AS feedercode,
            f.feedername,
            NULLIF(split_part(mi.nwdvccode, '/', 3), '') AS dtcode,
            d.dtname,
            mi.ct_ratio,
            mi.pt_ratio,
            mi.external_ct_ratio,
            mi.external_pt_ratio
        FROM public.meterinstallation mi
        LEFT JOIN public.meter m ON m.mtrno = mi.mtrno
        LEFT JOIN public.hierarchy h ON h.id = mi.ofclhrchy
        LEFT JOIN public.substation s
            ON s.substationcode = NULLIF(split_part(mi.nwdvccode, '/', 1), '')
        LEFT JOIN public.feedermaster f
            ON f.feedercode = NULLIF(split_part(mi.nwdvccode, '/', 2), '')
        LEFT JOIN public.dtmaster d
            ON d.dtcode = NULLIF(split_part(mi.nwdvccode, '/', 3), '')
    $sql$, hierarchy_columns);
END;
$view$;

DROP FUNCTION IF EXISTS assetpulse.sp_get_dashboard();

CREATE OR REPLACE VIEW public.v_meter_tracker_unified AS
SELECT
    i.id::text AS id,
    i.meter_no::text,
    i.consumer_no::text,
    i.consumer_name::text,
    i.install_type::text,
    BTRIM(i.lifecycle_stage::text) AS mtrstatus,
    'INSTALLED'::text AS data_source,
    i.installed_on::timestamptz AS action_date,
    i.ofclhrchy::text AS ofclhrchy,
    i.substationcode::text,
    i.substationname::text,
    i.feedercode::text,
    i.feedername::text,
    i.dtcode::text,
    i.dtname::text,
    i.nsc_ubs_sync_date::timestamptz AS sync_date,
    i.nsc_ubs_response::text AS sync_remarks,
    i.created_on::timestamptz AS createddate,
    i.l1, i.l1_name, i.l2, i.l2_name, i.l3, i.l3_name, i.l4, i.l4_name, i.l5, i.l5_name
FROM public.v_meter_installation_report i
WHERE LOWER(BTRIM(COALESCE(i.lifecycle_stage, 'Installed'))) = 'installed'

UNION ALL

SELECT
    m.id::text,
    m.mtrno::text,
    NULL::text,
    NULL::text,
    NULL::text,
    BTRIM(m.mtrstatus::text),
    'INVENTORY'::text,
    m.rcvddate::timestamptz,
    NULL::text,
    NULL::text, NULL::text, NULL::text, NULL::text, NULL::text, NULL::text,
    m.syncdate::timestamptz,
    m.rmks::text,
    m.createddate::timestamptz,
    NULL::text, NULL::text, NULL::text, NULL::text, NULL::text,
    NULL::text, NULL::text, NULL::text, NULL::text, NULL::text
FROM public.meter m
WHERE LOWER(BTRIM(m.mtrstatus::text)) = 'inventory'

UNION ALL

SELECT
    o.id::text,
    o.mtrno::text,
    o.consumno::text,
    o.consumername::text,
    o.instltype::text,
    BTRIM(COALESCE(m.mtrstatus::text, o.oldmeterstatus::text, 'Replaced')),
    'OLD_METER_DETAILS'::text,
    o.replcdate::timestamptz,
    o.ofclhrchy::text,
    NULLIF(split_part(o.nwdvccode, '/', 1), ''),
    s.substationname::text,
    NULLIF(split_part(o.nwdvccode, '/', 2), ''),
    f.feedername::text,
    NULLIF(split_part(o.nwdvccode, '/', 3), ''),
    d.dtname::text,
    o.syncdate::timestamptz,
    o.syncremarks::text,
    o.createddate::timestamptz,
    h.l1::text, h.l1_name::text, h.l2::text, h.l2_name::text,
    h.l3::text, h.l3_name::text, h.l4::text, h.l4_name::text,
    h.l5::text, h.l5_name::text
FROM public.oldmeterdetails o
LEFT JOIN public.meter m ON m.mtrno = o.mtrno
LEFT JOIN public.hierarchy h ON h.id = o.ofclhrchy
LEFT JOIN public.substation s
    ON s.substationcode = NULLIF(split_part(o.nwdvccode, '/', 1), '')
LEFT JOIN public.feedermaster f
    ON f.feedercode = NULLIF(split_part(o.nwdvccode, '/', 2), '')
LEFT JOIN public.dtmaster d
    ON d.dtcode = NULLIF(split_part(o.nwdvccode, '/', 3), '')
WHERE LOWER(BTRIM(COALESCE(m.mtrstatus::text, o.oldmeterstatus::text, 'Replaced'))) NOT IN ('inventory', 'installed');

CREATE OR REPLACE FUNCTION assetpulse.sp_get_dashboard_overview()
RETURNS TABLE
(
    display_order INT,
    status_name VARCHAR,
    total_count BIGINT
)
LANGUAGE sql
STABLE
AS $function$
    WITH master_statuses AS
    (
        SELECT DISTINCT ON (LOWER(BTRIM(ms.mtrstatus::text)))
            BTRIM(ms.mtrstatus::text) AS status_name
        FROM public.meterstatus ms
        WHERE ms.mtrstatus IS NOT NULL
          AND BTRIM(ms.mtrstatus::text) <> ''
        ORDER BY LOWER(BTRIM(ms.mtrstatus::text)), BTRIM(ms.mtrstatus::text)
    ),
    ordered_statuses AS
    (
        SELECT
            status_name,
            ROW_NUMBER() OVER
            (
                ORDER BY
                    CASE LOWER(status_name)
                        WHEN 'inventory' THEN 1
                        WHEN 'installed' THEN 2
                        ELSE 3
                    END,
                    status_name
            )::INT AS display_order
        FROM master_statuses
    ),
    actual_counts AS
    (
        SELECT LOWER(BTRIM(u.mtrstatus::text)) AS status_key, COUNT(*) AS total_count
        FROM public.v_meter_tracker_unified u
        GROUP BY LOWER(BTRIM(u.mtrstatus::text))
    )
    SELECT
        o.display_order,
        o.status_name::VARCHAR,
        COALESCE(c.total_count, 0)::BIGINT
    FROM ordered_statuses o
    LEFT JOIN actual_counts c
        ON c.status_key = LOWER(BTRIM(o.status_name))
    ORDER BY o.display_order;
$function$;

-- Static role/permission data is maintained in database/02_seed_data.sql.

CREATE TABLE IF NOT EXISTS assetpulse.consumer_exception_sync_audit (
    id BIGSERIAL PRIMARY KEY,
    consumer_number VARCHAR(100) NOT NULL,
    action_type VARCHAR(20) NOT NULL,
    requested_by BIGINT,
    result VARCHAR(20) NOT NULL,
    reason TEXT,
    occurred_on TIMESTAMP NOT NULL DEFAULT NOW()
);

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
    ADD COLUMN IF NOT EXISTS monthly_day INTEGER NOT NULL DEFAULT 1;

CREATE TABLE IF NOT EXISTS assetpulse.audit_missing_data_CP (
    id              BIGSERIAL PRIMARY KEY,
    consumer_number VARCHAR(100) NOT NULL,
    action_type     VARCHAR(30) NOT NULL,
    requested_by    BIGINT,
    result          VARCHAR(20) NOT NULL,
    reason          TEXT,
    occurred_on     TIMESTAMP NOT NULL DEFAULT NOW()
);

-- ---------------------------------------------------------------------------
-- Configurable bulk data updates. These application-owned tables belong in
-- assetmanagement; the configured public.* operational tables are not altered.
-- ---------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS assetpulse.bulk_update_type
(
    update_type_id VARCHAR(80) PRIMARY KEY,
    display_name   VARCHAR(160) NOT NULL,
    description    VARCHAR(500) NOT NULL DEFAULT '',
    is_active      BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE IF NOT EXISTS assetpulse.bulk_update_master
(
    id                           BIGSERIAL PRIMARY KEY,
    update_type_id               VARCHAR(80) NOT NULL REFERENCES assetpulse.bulk_update_type(update_type_id),
    match_type                   VARCHAR(80) NOT NULL,
    match_label                  VARCHAR(160) NOT NULL,
    target_connection_kind       VARCHAR(20) NOT NULL,
    target_schema                VARCHAR(63) NOT NULL DEFAULT 'public',
    target_table                 VARCHAR(63) NOT NULL,
    match_column                 VARCHAR(63) NOT NULL,
    update_column                VARCHAR(63) NOT NULL,
    target_key_column            VARCHAR(63) NOT NULL,
    validation_rule              VARCHAR(40) NOT NULL DEFAULT 'NonBlank',
    allow_multiple_matches       BOOLEAN NOT NULL DEFAULT FALSE,
    input_match_aliases          TEXT[] NOT NULL DEFAULT '{}',
    input_new_value_aliases      TEXT[] NOT NULL DEFAULT '{}',
    input_remarks_aliases        TEXT[] NOT NULL DEFAULT '{}',
    secondary_connection_kind    VARCHAR(20),
    secondary_schema             VARCHAR(63),
    secondary_table              VARCHAR(63),
    secondary_match_column       VARCHAR(63),
    secondary_update_column      VARCHAR(63),
    secondary_key_column         VARCHAR(63),
    secondary_match_source       VARCHAR(20),
    is_active                    BOOLEAN NOT NULL DEFAULT TRUE,
    UNIQUE (update_type_id, match_type),
    CHECK (target_connection_kind IN ('Default', 'Consumer', 'MDMS')),
    CHECK (secondary_connection_kind IS NULL OR secondary_connection_kind IN ('Default', 'Consumer', 'MDMS')),
    CHECK (
        (secondary_connection_kind IS NULL AND secondary_schema IS NULL AND
         secondary_table IS NULL AND secondary_match_column IS NULL AND
         secondary_update_column IS NULL AND secondary_key_column IS NULL AND
         secondary_match_source IS NULL)
        OR
        (secondary_connection_kind IS NOT NULL AND secondary_schema = 'public' AND
         secondary_table IS NOT NULL AND secondary_match_column IS NOT NULL AND
         secondary_update_column IS NOT NULL AND secondary_key_column IS NOT NULL AND
         secondary_match_source = 'PrimaryOldValue')
    )
);

CREATE TABLE IF NOT EXISTS assetpulse.bulk_update_batch
(
    batch_id             UUID PRIMARY KEY,
    file_name            VARCHAR(260) NOT NULL,
    update_type_id       VARCHAR(80) NOT NULL REFERENCES assetpulse.bulk_update_type(update_type_id),
    uploaded_by_user_id  BIGINT,
    uploaded_by          VARCHAR(200) NOT NULL,
    target_profiles      TEXT[] NOT NULL,
    status               VARCHAR(30) NOT NULL DEFAULT 'Uploaded',
    batch_size           INTEGER NOT NULL DEFAULT 1000,
    total_records        BIGINT NOT NULL DEFAULT 0,
    success_records      BIGINT NOT NULL DEFAULT 0,
    failed_records       BIGINT NOT NULL DEFAULT 0,
    duplicate_records    BIGINT NOT NULL DEFAULT 0,
    pending_records      BIGINT NOT NULL DEFAULT 0,
    current_batch        BIGINT NOT NULL DEFAULT 0,
    total_batches        BIGINT NOT NULL DEFAULT 0,
    uploaded_at_utc      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    started_at_utc       TIMESTAMPTZ,
    completed_at_utc     TIMESTAMPTZ,
    processing_time_ms   BIGINT,
    last_error           TEXT
);

CREATE TABLE IF NOT EXISTS assetpulse.bulk_update_row
(
    batch_id          UUID NOT NULL REFERENCES assetpulse.bulk_update_batch(batch_id) ON DELETE CASCADE,
    profile_id        VARCHAR(100) NOT NULL,
    row_number        BIGINT NOT NULL,
    match_type        VARCHAR(80) NOT NULL,
    match_value       TEXT NOT NULL DEFAULT '',
    new_value         TEXT NOT NULL DEFAULT '',
    remarks           TEXT NOT NULL DEFAULT '',
    source_error      TEXT,
    validation_status VARCHAR(20) NOT NULL DEFAULT 'Pending',
    validation_error  TEXT,
    process_status    VARCHAR(20) NOT NULL DEFAULT 'Pending',
    PRIMARY KEY (batch_id, profile_id, row_number)
);

ALTER TABLE assetpulse.bulk_update_row
    ADD COLUMN IF NOT EXISTS source_error TEXT;

CREATE TABLE IF NOT EXISTS assetpulse.bulk_update_change
(
    id                       BIGSERIAL PRIMARY KEY,
    batch_id                 UUID NOT NULL REFERENCES assetpulse.bulk_update_batch(batch_id),
    profile_id               VARCHAR(100) NOT NULL,
    row_number               BIGINT NOT NULL,
    target_connection_kind   VARCHAR(20) NOT NULL,
    target_schema            VARCHAR(63) NOT NULL,
    target_table             VARCHAR(63) NOT NULL,
    target_key_column        VARCHAR(63) NOT NULL,
    target_key_value_after   TEXT NOT NULL,
    update_column            VARCHAR(63) NOT NULL,
    match_value              TEXT NOT NULL,
    old_value                TEXT NOT NULL,
    new_value                TEXT NOT NULL,
    change_status            VARCHAR(20) NOT NULL DEFAULT 'Prepared',
    changed_at_utc           TIMESTAMPTZ,
    rolled_back_at_utc       TIMESTAMPTZ,
    rollback_error           TEXT
);

CREATE TABLE IF NOT EXISTS assetpulse.bulk_update_audit
(
    id             BIGSERIAL PRIMARY KEY,
    batch_id       UUID NOT NULL REFERENCES assetpulse.bulk_update_batch(batch_id),
    profile_id     VARCHAR(100) NOT NULL,
    row_number     BIGINT NOT NULL,
    update_type_id VARCHAR(80) NOT NULL,
    file_name      VARCHAR(260) NOT NULL,
    match_value    TEXT NOT NULL,
    old_value      TEXT,
    new_value      TEXT NOT NULL,
    status         VARCHAR(20) NOT NULL,
    process_date   TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    actor          VARCHAR(200) NOT NULL,
    remarks        TEXT NOT NULL DEFAULT '',
    error_message  TEXT
);



COMMIT;
