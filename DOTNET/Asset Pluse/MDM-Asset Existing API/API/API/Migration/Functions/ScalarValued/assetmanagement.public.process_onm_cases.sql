 CREATE OR REPLACE FUNCTION public.process_onm_cases(
    p_data jsonb
)
RETURNS jsonb
LANGUAGE plpgsql
AS
$BODY$
DECLARE
    v_result jsonb;
    v_first_result jsonb;

    v_mtrno text;
    v_instl_date date;
    v_installation_type text;

    v_meter_status text;
    v_meter_condition_id integer;
    v_createdby text;

    v_new_condition_id CONSTANT integer := 1;
    v_reusable_condition_id CONSTANT integer := 5;

    v_sqlstate text;
    v_message text;
    v_detail text;
    v_hint text;

    v_old_meter_result jsonb;
    v_meter_installation_history_service_connection jsonb;
    c_context text;
    v_service_connection_id bigint;
BEGIN

    ------------------------------------------------
    -- EXTRACT INPUT
    ------------------------------------------------
    v_mtrno := p_data->>'newMeterSerialNumber';
    v_instl_date := NULLIF(p_data->>'installationDate','')::date;
    v_installation_type := p_data->>'installationType';

    ------------------------------------------------
    -- VALIDATE INPUT
    ------------------------------------------------
    IF v_mtrno IS NULL OR trim(v_mtrno) = '' THEN
        RETURN jsonb_build_object(
            'success', false,
            'status', 'FAILED',
            'message', 'Meter number is required.',
            'meterNumber', v_mtrno
        );
    END IF;

    ------------------------------------------------
    -- STEP 1 : CALL FIRST FUNCTION
    ------------------------------------------------
    --v_first_result := <FIRST_FUNCTION_NAME>(p_data);

    -- Stop processing if first function failed
    --IF COALESCE((v_first_result->>'success')::boolean, FALSE) = FALSE THEN
    --    RETURN v_first_result;
    --END IF;

    ------------------------------------------------
    -- STEP 2 : INSERT/UPDATE ONM CASE
    ------------------------------------------------
    v_result := upsert_onm_cases(p_data);

    IF COALESCE((v_result->>'success')::boolean, FALSE) = FALSE THEN
        RETURN v_result;
    END IF;

    ------------------------------------------------
    -- SUCCESS
    ------------------------------------------------
    RETURN v_result ||
           jsonb_build_object(
               'meterStatus', v_meter_status,
               'meterConditionId', v_meter_condition_id,
               'createdBy', v_createdby,
               'oldMeterResult', v_old_meter_result,
               'previousFunctionResult', v_first_result
           );

EXCEPTION
    WHEN OTHERS THEN
        GET STACKED DIAGNOSTICS
            v_sqlstate = RETURNED_SQLSTATE,
            v_message = MESSAGE_TEXT,
            v_detail = PG_EXCEPTION_DETAIL,
            v_hint = PG_EXCEPTION_HINT;

        RETURN jsonb_build_object(
            'success', false,
            'status', 'ERROR',
            'newMeterSerialNumber', COALESCE(v_mtrno, ''),
            'sqlState', v_sqlstate,
            'message', v_message,
            'detail', COALESCE(v_detail, ''),
            'hint', COALESCE(v_hint, '')
        );
END;
$BODY$;




CREATE OR REPLACE FUNCTION upsert_onm_cases(
    p_data jsonb
)
RETURNS jsonb
LANGUAGE plpgsql
AS
$$
DECLARE
    v_id bigint;
BEGIN

    INSERT INTO onm_cases
    (
        meter_id,
        consumer_no,
        onm_installation_date,
        issue_category,
        issue_sub_type,
        issue_dependency,
        full_payload,
        status,
        updated_at
    )
    VALUES
    (
        p_data->>'newMeterSerialNumber',
        p_data->>'consumerNumber',
        NULLIF(p_data->>'oNminstallationDate','')::timestamp,
        p_data->>'issueType',
        p_data->>'subIssueType',
        p_data->>'dependency',
        p_data,
        COALESCE(p_data->>'status','Pending'),
        NULL
    )
    RETURNING id
    INTO v_id;

    RETURN jsonb_build_object(
        'success', true,
        'id', v_id,
        'meterNumber', p_data->>'newMeterSerialNumber',
        'consumerNumber', p_data->>'consumerNumber',
        'status', 'INSERTED'
    );

EXCEPTION
    WHEN OTHERS THEN
        RETURN jsonb_build_object(
            'success', false,
            'message', SQLERRM
        );
END;
$$;