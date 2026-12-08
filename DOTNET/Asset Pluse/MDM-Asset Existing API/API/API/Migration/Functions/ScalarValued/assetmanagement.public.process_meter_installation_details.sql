CREATE OR REPLACE FUNCTION public.process_meter_installation_details(
	p_data jsonb)
    RETURNS jsonb
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
AS $BODY$
DECLARE
    v_result jsonb;

    v_mtrno text;
    v_instl_date date;
    v_installation_type text;

    v_meter_status text;
    v_meter_condition_id integer;
    v_createdby text;

    -- MeterCondition.New
    v_new_condition_id constant integer := 1;

    -- MeterCondition.Reusable
    v_reusable_condition_id constant integer := 5;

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

    v_mtrno := p_data->>'meterNumber';
    v_instl_date := (p_data->>'installationDate')::date;
    v_installation_type := p_data->>'installationType';

    ------------------------------------------------
    -- VALIDATE METER (ONLY FOR INSERT)
    ------------------------------------------------

    IF COALESCE((p_data->>'isInserted')::int, 1) = 1 THEN

        SELECT
            meterstatus,
            meterconditionid,
            createdby
        INTO
            v_meter_status,
            v_meter_condition_id,
            v_createdby
        FROM get_check_meter_status_condition_createdby(v_mtrno);

        IF COALESCE(v_meter_status, '') = '' THEN
            RETURN jsonb_build_object(
                'success', false,
                'status', 'FAILED',
                'message', 'Meter not found.',
                'meterNumber', v_mtrno
            );
        END IF;

        ------------------------------------------------
        -- VALIDATE INSTALLABLE CONDITION
        ------------------------------------------------

        IF v_meter_condition_id IS NOT NULL
           AND v_meter_condition_id > 0
           AND v_meter_condition_id NOT IN
           (
               v_new_condition_id,
               v_reusable_condition_id
           )
        THEN
            RETURN jsonb_build_object(
                'success', false,
                'status', 'FAILED',
                'message', 'Only NEW or REUSABLE meters can be installed.',
                'meterNumber', v_mtrno,
                'meterConditionId', v_meter_condition_id,
                'meterStatus', v_meter_status
            );
        END IF;
    ELSE 
         SELECT
            meterstatus,
            meterconditionid,
            createdby,
            serviceConnectionId
        INTO
            v_meter_status,
            v_meter_condition_id,
            v_createdby,
            v_service_connection_id
        FROM get_check_meter_status_condition_createdby(v_mtrno);
        
		p_data := jsonb_set(
        p_data,
        '{serviceConnectionId}',
        to_jsonb(v_service_connection_id),
        true
    );
-- RAISE NOTICE 'service_connection_id = % %',
--     p_data->>'service_connection_id',v_service_connection_id;
	 
    END IF;

    ------------------------------------------------
    -- PROCESS OLD METER DETAILS
    ------------------------------------------------

    IF COALESCE((p_data->>'isOldMeterDetails')::boolean, false) THEN

        ------------------------------------------------
        -- UPSERT OLD METER DETAILS
        ------------------------------------------------

        v_old_meter_result := upsert_old_meter_details(p_data);

        ------------------------------------------------
        -- DELETE OLD METER DATA
        ------------------------------------------------

        DELETE FROM meterreading
        WHERE mtrno = p_data->>'oldMeterNumber'
          AND event = 'Replacement'
          AND eventdate::date = v_instl_date;

        DELETE FROM metersealdetails
        WHERE mtrno = p_data->>'oldMeterNumber'
          AND event = 'Replacement'
          AND eventdate::date = v_instl_date;

        DELETE FROM meterimage
        WHERE mtrno = p_data->>'oldMeterNumber'
          AND event = 'Replacement'
          AND eventdate::date = v_instl_date;

        ------------------------------------------------
        -- INSERT OLD METER READINGS
        ------------------------------------------------

        PERFORM upsert_meter_readings(
            p_data->>'oldMeterNumber',
            p_data->'oldMeterReadings',
            'Replacement',
            v_instl_date
        );

        ------------------------------------------------
        -- INSERT OLD METER SEALS
        ------------------------------------------------

        PERFORM upsert_meter_seals(
            p_data->>'oldMeterNumber',
            p_data->'oldMeterSealNumbers',
            'Replacement',
            v_instl_date
        );

        ------------------------------------------------
        -- INSERT OLD METER IMAGES
        ------------------------------------------------

        PERFORM upsert_meter_images(
             p_data->>'oldMeterNumber',
             p_data->'oldMeterImages',
            'Replacement',
            v_instl_date
         );

        ------------------------------------------------
        -- INSERT OLD METER VIDEO
        ------------------------------------------------

        IF p_data ? 'oldMeterVideo'
           AND p_data->'oldMeterVideo' IS NOT NULL
        THEN

            INSERT INTO meterimage
            (
                mtrno,
                mtrimg,
                imgtype,
                event,
                eventdate,
                createddate
            )
            VALUES
            (
                p_data->>'oldMeterNumber',
                p_data->'oldMeterVideo'->>'fileName',
                'Video',
                'Replacement',
                v_instl_date,
                now()
             );

        END IF;

    END IF;

    ------------------------------------------------
    -- DELETE EXISTING NEW METER DATA
    ------------------------------------------------

    DELETE FROM meterreading
    WHERE mtrno = v_mtrno
      AND eventdate::date = v_instl_date;

    DELETE FROM metersealdetails
    WHERE mtrno = v_mtrno
      AND eventdate::date = v_instl_date;

    DELETE FROM meterimage
    WHERE mtrno = v_mtrno
      AND eventdate::date = v_instl_date;

    ------------------------------------------------
    -- UPSERT NEW METER INSTALLATION
    ------------------------------------------------

    v_result := upsert_meter_installation(p_data);

    ------------------------------------------------
    -- INSERT NEW METER READINGS
    ------------------------------------------------

    PERFORM upsert_meter_readings(
        v_mtrno,
        p_data->'meterInitialReadings',
        v_installation_type,
        v_instl_date
    );

    ------------------------------------------------
    -- INSERT NEW METER SEALS
    ------------------------------------------------

    PERFORM upsert_meter_seals(
        v_mtrno,
        p_data->'meterSealNumbers',
        v_installation_type,
        v_instl_date
    );

    ------------------------------------------------
    -- INSERT NEW METER IMAGES
    ------------------------------------------------

    PERFORM upsert_meter_images(
        v_mtrno,
        p_data->'meterImages',
        v_installation_type,
        v_instl_date
    );

    ------------------------------------------------
    -- INSERT NEW METER VIDEO
    ------------------------------------------------

    IF p_data ? 'meterVideo'
       AND p_data->'meterVideo' IS NOT NULL
    THEN

        INSERT INTO meterimage
        (
            mtrno,
            mtrimg,
            imgtype,
            event,
            eventdate,
            createddate
        )
        VALUES
        (
            v_mtrno,
            p_data->'meterVideo'->>'fileName',
            'Video',
            v_installation_type,
            v_instl_date,
            now()
        );

    END IF;
    --TODO: check while insert will start finally call process_meter_installation_history_service_connection to complete the cycle
    v_meter_installation_history_service_connection := process_meter_installation_history_service_connection(p_data);  
    ------------------------------------------------
    -- RETURN SUCCESS RESPONSE
    ------------------------------------------------

    RETURN v_result ||
           jsonb_build_object(
               'success', true,
               'meterStatus', v_meter_status,
               'meterConditionId', v_meter_condition_id,
               'createdBy', v_createdby,
               'oldMeterResult', v_old_meter_result
           );

EXCEPTION
    WHEN OTHERS THEN

        GET STACKED DIAGNOSTICS
            v_sqlstate = RETURNED_SQLSTATE,
            v_message = MESSAGE_TEXT,
            v_detail = PG_EXCEPTION_DETAIL,
            v_hint = PG_EXCEPTION_HINT;
			--,c_context=PG_EXCEPTION_CONTEXT;

        RETURN jsonb_build_object(
            'success', false,
            'status', 'ERROR1',--||c_context,
            'meterNumber', COALESCE(v_mtrno, ''),
            'sqlState', v_sqlstate,
            'message', v_message,
            'detail', COALESCE(v_detail, ''),
            'hint', COALESCE(v_hint, '324')
        );

END;
$BODY$;