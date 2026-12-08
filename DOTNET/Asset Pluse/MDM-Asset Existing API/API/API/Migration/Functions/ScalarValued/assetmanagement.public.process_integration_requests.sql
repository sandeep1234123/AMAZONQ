CREATE OR REPLACE FUNCTION fn_create_integration_request
(
    p_process_id SMALLINT,
    p_reference_id VARCHAR,
    p_consumer_no VARCHAR DEFAULT NULL,
    p_uan VARCHAR DEFAULT NULL,
    p_meter_no VARCHAR DEFAULT NULL,
    p_external_request_id VARCHAR DEFAULT NULL,
    p_idempotency_key VARCHAR DEFAULT NULL,
    p_request_payload JSONB DEFAULT NULL,
    p_max_retry_count SMALLINT DEFAULT 5
)
RETURNS BIGINT
LANGUAGE plpgsql
AS
$$
DECLARE
    v_request_id BIGINT;
BEGIN

    INSERT INTO integration_request
    (
        process_id,
        reference_id,
        consumer_no,
        uan,
        meter_no,
        external_request_id,
        idempotency_key,
        request_payload,
        current_status_id,
        max_retry_count
    )
    VALUES
    (
        p_process_id,
        p_reference_id,
        p_consumer_no,
        p_uan,
        p_meter_no,
        p_external_request_id,
        p_idempotency_key,
        p_request_payload,
        1, -- Pending
        p_max_retry_count
    )
    RETURNING request_id
    INTO v_request_id;

    RETURN v_request_id;

END;
$$;



CREATE OR REPLACE FUNCTION fn_insert_integration_attempt
(
    p_request_id BIGINT,
    p_attempt_no INT,
    p_status_id SMALLINT,
    p_request_payload JSONB,
    p_response_payload JSONB,
    p_response_code VARCHAR,
    p_response_message VARCHAR,
    p_error_message TEXT,
    p_started_at TIMESTAMP,
    p_completed_at TIMESTAMP,
    p_executed_by VARCHAR DEFAULT 'SYSTEM'
)
RETURNS BIGINT
LANGUAGE plpgsql
AS
$$
DECLARE
    v_attempt_id BIGINT;
BEGIN

    INSERT INTO integration_attempt_log
    (
        request_id,
        attempt_no,
        status_id,
        request_payload,
        response_payload,
        response_code,
        response_message,
        error_message,
        started_at,
        completed_at,
        duration_ms,
        executed_by
    )
    VALUES
    (
        p_request_id,
        p_attempt_no,
        p_status_id,
        p_request_payload,
        p_response_payload,
        p_response_code,
        p_response_message,
        p_error_message,
        p_started_at,
        p_completed_at,
        EXTRACT(EPOCH FROM (p_completed_at - p_started_at))*1000,
        p_executed_by
    )
    RETURNING attempt_id
    INTO v_attempt_id;

    RETURN v_attempt_id;

END;
$$;



CREATE OR REPLACE FUNCTION fn_mark_integration_success
(
    p_request_id BIGINT
)
RETURNS VOID
LANGUAGE plpgsql
AS
$$
BEGIN

    UPDATE integration_request
    SET
        current_status_id = 2, -- Success
        success_datetime = NOW(),
        updated_at = NOW()
    WHERE request_id = p_request_id;

END;
$$;



CREATE OR REPLACE FUNCTION fn_mark_integration_retry
(
    p_request_id BIGINT,
    p_retry_after_minutes INT DEFAULT 5
)
RETURNS VOID
LANGUAGE plpgsql
AS
$$
DECLARE
    v_retry_count INT;
    v_max_retry_count INT;
BEGIN

    SELECT
        retry_count,
        max_retry_count
    INTO
        v_retry_count,
        v_max_retry_count
    FROM integration_request
    WHERE request_id = p_request_id;

    v_retry_count := COALESCE(v_retry_count,0) + 1;

    UPDATE integration_request
    SET
        retry_count = v_retry_count,
        current_status_id =
            CASE
                WHEN v_retry_count >= v_max_retry_count
                    THEN 7 -- DeadLetter
                ELSE 4 -- Retry
            END,
        next_retry_datetime =
            CASE
                WHEN v_retry_count >= v_max_retry_count
                    THEN NULL
                ELSE NOW() + make_interval(mins => p_retry_after_minutes)
            END,
        updated_at = NOW()
    WHERE request_id = p_request_id;

END;
$$;


CREATE OR REPLACE FUNCTION fn_get_pending_integrations()
RETURNS TABLE
(
    request_id BIGINT,
    process_id SMALLINT,
    reference_id VARCHAR,
    request_payload JSONB
)
LANGUAGE plpgsql
AS
$$
BEGIN

    RETURN QUERY
    SELECT
        ir.request_id,
        ir.process_id,
        ir.reference_id,
        ir.request_payload
    FROM integration_request ir
    WHERE ir.current_status_id IN (1,4)
    AND (
            ir.next_retry_datetime IS NULL
            OR ir.next_retry_datetime <= NOW()
        );

END;
$$;


--SELECT fn_insert_integration_attempt(
--    1001,
--    1,
--    3,
--    '{"meterNo":"22159070"}',
--    NULL,
--    '500',
--    'Internal Error',
--    'Timeout',
--    NOW(),
--    NOW()
--);

--SELECT fn_mark_integration_retry(1001, 10);


--Typical Flow
--1. fn_create_integration_request()
--          ↓
--2. Scheduler picks request
--          ↓
--3. Call external API
--          ↓
--4. fn_insert_integration_attempt()
--          ↓
--5A. Success
--      fn_mark_integration_success()
--
--5B. Failure
--      fn_mark_integration_retry()