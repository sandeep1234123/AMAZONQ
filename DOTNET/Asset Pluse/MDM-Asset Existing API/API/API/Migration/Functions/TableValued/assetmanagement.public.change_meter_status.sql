CREATE OR REPLACE FUNCTION fn_change_meter_status(p_request JSONB)
RETURNS JSONB
LANGUAGE plpgsql
AS $$
DECLARE
    v_item JSONB;

    v_meter_serial TEXT;
    v_status TEXT;
    v_timestamp TIMESTAMP;

    v_success_count INT := 0;
    v_failed_count INT := 0;

    v_result JSONB := '[]'::JSONB;

    v_condition_id SMALLINT;
BEGIN

    FOR v_item IN SELECT * FROM jsonb_array_elements(p_request)
    LOOP
        BEGIN
            -- Extract values
            v_meter_serial := v_item ->> 'meter_serial_no';
            v_status := v_item ->> 'status';
            v_timestamp := (v_item ->> 'transaction_timestamp')::TIMESTAMP;

            -- Basic validation
            IF v_meter_serial IS NULL OR v_meter_serial = '' THEN
                RAISE EXCEPTION 'Meter serial missing';
            END IF;

            -- Ensure meter exists
            IF NOT EXISTS (
                SELECT 1 FROM meter WHERE meter_serial_number = v_meter_serial
            ) THEN
                RAISE EXCEPTION 'Meter not found';
            END IF;

            /*
                BUSINESS RULE:
                Incoming "OK" means meter is reusable
            */
            IF v_status = 'OK' THEN
                v_condition_id := 5; -- REUSABLE
            ELSE
                v_condition_id := 6; -- FAULTY (default fallback)
            END IF;

            -- Update meter condition + inventory state
            UPDATE meter
            SET --status = 'INVENTORY',
                meter_condition_id = v_condition_id
                --last_removed_on = v_timestamp
            WHERE meter_serial_number = v_meter_serial;

            -- Close active mapping (if any)
            --UPDATE meter_mapping_history
            --SET is_active = FALSE,
            --    mapping_end_date = v_timestamp
            --WHERE meter_serial_number = v_meter_serial
            --  AND is_active = TRUE;

            -- Log SUCCESS
            INSERT INTO meter_status_sync_log (
                request_id,
                meter_serial_number,
                meter_status,
                sync_status_id,
                transaction_timestamp
            )
            VALUES (
                gen_random_uuid(),
                v_meter_serial,
                v_status,
                1, -- SUCCESS
                v_timestamp
            );

            -- Response
            v_result := v_result || jsonb_build_object(
                'meter_serial_no', v_meter_serial,
                'status', 'SUCCESS',
                'condition_id', v_condition_id
            );

            v_success_count := v_success_count + 1;

        EXCEPTION WHEN OTHERS THEN

            -- Log FAILURE
            INSERT INTO meter_status_sync_log (
                request_id,
                meter_serial_number,
                meter_status,
                sync_status_id,
                error_message,
                transaction_timestamp
            )
            VALUES (
                gen_random_uuid(),
                v_meter_serial,
                v_status,
                2, -- FAILED
                SQLERRM,
                v_timestamp
            );

            v_failed_count := v_failed_count + 1;

            v_result := v_result || jsonb_build_object(
                'meter_serial_no', v_meter_serial,
                'status', 'FAILED',
                'message', SQLERRM
            );

        END;
    END LOOP;

    RETURN jsonb_build_object(
        'total', v_success_count + v_failed_count,
        'success', v_success_count,
        'failed', v_failed_count,
        'results', v_result
    );

END;
$$;


-- SELECT fn_change_meter_status(
-- '[
--   {
--     "meter_serial_no": "18281796",
--     "status": "OK",
--     "transaction_timestamp": "2026-05-04T10:00:00"
--   }
-- ]'::jsonb
-- );