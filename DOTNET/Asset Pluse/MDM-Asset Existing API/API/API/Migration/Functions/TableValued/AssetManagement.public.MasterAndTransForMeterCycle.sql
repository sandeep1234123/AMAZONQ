-- FUNCTION: public.process_meter_installation_history_service_connection(jsonb)

-- DROP FUNCTION IF EXISTS public.process_meter_installation_history_service_connection(jsonb);

CREATE OR REPLACE FUNCTION public.process_meter_installation_history_service_connection(
	p_request jsonb)
    RETURNS jsonb
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
AS $BODY$
DECLARE
    v_resp_service jsonb;
    v_resp_meter jsonb;
	serviceConnectionId BIGINT;
	meterRoleId int;
	v_uan text;
	v_meterNumber text;
BEGIN
    --check for meter in action
    IF ((p_request->> 'extension')::jsonb)->> 'source' ILIKE 'PD' THEN
    v_meterNumber :=p_request->>'oldMeterNumber';
    else
    v_meterNumber :=p_request->>'meterNumber';
    end if;
    --fetch and set serviceConnectionId for PD case
	SELECT service_connection_id
INTO serviceConnectionId
FROM service_connection
WHERE uan = p_request->>'consumerUAN'
  AND consumer_no = p_request->>'consumerNumber'
LIMIT 1;

IF serviceConnectionId IS NOT NULL THEN
    p_request := jsonb_set(
        p_request,
        '{serviceConnectionId}',
        to_jsonb(serviceConnectionId),
        true
    );
END IF;
    -- Step 1: Insert service connection   
    v_resp_service := public.upsert_service_connection(p_request);

    -- Check if failed
    IF (v_resp_service->>'message') ILIKE 'Failed%' THEN
        RETURN jsonb_build_object(
            'step', 'service_connection',
            'status', 'failed',
            'response', v_resp_service
        );
    END IF;

    -- Step 2: Insert meter installation history
    --IF ( p_request->>'isInserted') is null THEN 
    v_resp_meter := public.upsert_meter_installation_history(p_request);
    --END IF;
    -- Check if failed
    IF (v_resp_meter->>'message') ILIKE 'Failed%' THEN
        RETURN jsonb_build_object(
            'step', 'meter_installation_history',
            'status', 'failed',
            'response', v_resp_meter
        );
    END IF;

	--select service_connection_id into serviceConnectionId from service_connection where uan = coalesce(p_request->>'consumerUAN', p_request ->> 'consumerNumber' || '-1');
	serviceConnectionId := (v_resp_service->>'serviceConnectionId')::bigint;
	meterRoleId := (p_request->>'meterRoleId')::int;
	
	v_uan := COALESCE(
        p_request->>'consumerUAN',
        p_request->>'consumerNumber' || '-1'
    );

	-- update public.meterinstallation set uan = coalesce(p_request->>'consumerUAN', p_request ->> 'consumerNumber' || '-1'), service_connection_id = serviceConnectionId 
	-- where uan = p_request ->> 'consumerNumber' and mtrno = p_request ->> 'oldMeterNumber';
	UPDATE public.meterinstallation
    SET 
        uan = v_uan, meter_role_id = meterRoleId, syncrequired = COALESCE(meterRoleId <> 2, true),
        service_connection_id = serviceConnectionId, updated_at=now()
    WHERE 
        consumno = p_request->>'consumerNumber'
        AND mtrno = v_meterNumber;

    -- Final success response
    RETURN jsonb_build_object(
        'status', 'success',
        'service_connection', v_resp_service,
        'meter_installation_history', v_resp_meter
    );

EXCEPTION WHEN OTHERS THEN
    RETURN jsonb_build_object(
        'status', 'failed',
        'message', LEFT('Wrapper Failed: ' || SQLERRM, 200)
    );
END;
$BODY$;

 




CREATE OR REPLACE FUNCTION public.process_permanent_disconnection(
	p_request jsonb)
    RETURNS jsonb
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
AS $BODY$
DECLARE
v_response JSONB;
change_reason_id int;
v_row_count	int;
v_meterNumber text;
BEGIN
   --check for meter in action
    IF ((p_request->> 'extension')::jsonb)->> 'source' ILIKE 'PD' THEN
    v_meterNumber :=p_request->>'oldMeterNumber';
    else
    v_meterNumber :=p_request->>'meterNumber';
    end if;
--((p_request->> 'extension')::jsonb)->> 'accountNo'
	-- get change reason 
	select id into change_reason_id from connection_change_reason_master 
	where lower(reason_code) = lower(p_request->> 'reasonForChange');

	IF change_reason_id is null THEN
        RAISE EXCEPTION 'Give appropriate reason code';
    END IF;

	--insert in meter installation history
	insert into public.meter_installation_history 
	( uan, mtrno, meter_make, meter_type, mf, ct_ratio, pt_ratio, meter_role_id, installation_type_id,
	connection_status_id, operation_type_id, old_meter_serial_number, remarks, created_by, created_on,
	connection_change_reason_id, lifecycle_source_id)
	(select uan, mi.mtrno, m.mfrname, mi.InstlType, mi.mf, mi.ct_ratio, mi.pt_ratio, mi.meter_role_id, (
    CASE
        WHEN mi.instltype ilike '%wc%' THEN 1	
		WHEN mi.instltype ilike '%ht%' THEN 3
		WHEN mi.instltype ilike '%lt%' THEN 2
        WHEN mi.instltype ilike '%feeder%' THEN 6
        WHEN mi.instltype ilike '%dt%' THEN 7
    END
    ) as  installation_type_id, 6, 7, o.mtrno, '', 1, now(), change_reason_id, 2
	from meterinstallation mi join meter m on m.mtrno = mi.mtrno left join public.oldmeterdetails o on mi.mtrno = o.newmtrno
	WHERE mi.mtrno =v_meterNumber);

    GET DIAGNOSTICS v_row_count = ROW_COUNT;

IF v_row_count = 0 THEN
    RAISE EXCEPTION 'PD cannot be performed for meter number % because no matching record was found.',
        v_meterNumber;
END IF;

	--change status in service connection 
	UPDATE public.service_connection
	SET connection_status = 6, connection_change_reason_id = change_reason_id 
	WHERE trim(uan) = trim(coalesce(p_request->>'consumerUAN', p_request ->> 'consumerNumber' || '-1'));

	-- move meter back to inventory
	call public.process_meter_inventory(ARRAY[v_meterNumber]);

	V_RESPONSE := JSONB_BUILD_OBJECT('message', 'success');

	RETURN v_response;

	EXCEPTION WHEN OTHERS THEN
 
    V_RESPONSE := JSONB_BUILD_OBJECT( 'message', LEFT('Failed: ' || SQLERRM, 200));
    RETURN v_response;
END;
$BODY$;




CREATE OR REPLACE FUNCTION public.upsert_meter_installation_history(
	mi_history jsonb)
    RETURNS jsonb
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
AS $BODY$
DECLARE
    v_response JSONB;
	v_role_id int;
    v_meterNumber text;
BEGIN
 --check for meter in action
    IF ((mi_history->> 'extension')::jsonb)->> 'source' ILIKE 'PD' THEN
    v_meterNumber :=mi_history->>'oldMeterNumber';
    else
    v_meterNumber :=mi_history->>'meterNumber';
    end if;
INSERT INTO public.meter_installation_history
 (uan, mtrno, meter_make, meter_type, mf, ct_ratio, pt_ratio, meter_role_id, installation_type_id,
  connection_status_id, operation_type_id, old_meter_serial_number, remarks, created_by, created_on)
 VALUES (
        coalesce(mi_history->>'consumerUAN', mi_history ->> 'consumerNumber' || '-1'), v_meterNumber,
		mi_history->>'NewMeterMake', mi_history->>'installationType', mi_history->>'mf', mi_history->>'ct_ratio',
		mi_history->>'pt_ratio', (mi_history->>'meterRoleId')::int,
		CASE
		    WHEN (mi_history->>'installationType') ILIKE '%wc%' THEN 1
			WHEN (mi_history->>'installationType') ILIKE '%ht%' THEN 3
			WHEN (mi_history->>'installationType') ILIKE '%lt%' THEN 2
		    WHEN (mi_history->>'installationType') ILIKE '%feeder%' THEN 6
		    WHEN (mi_history->>'installationType') ILIKE '%dt%' THEN 7
		    ELSE NULL
		END,
		1, 1, mi_history->>'oldMeterNumber', '', 1, now()
    ) RETURNING meter_role_id INTO v_role_id;
	
	V_RESPONSE := JSONB_BUILD_OBJECT('message', 'success', 'meter_role_id', v_role_id);

	RETURN v_response;

	EXCEPTION WHEN OTHERS THEN
 
    V_RESPONSE := JSONB_BUILD_OBJECT( 'message', LEFT('Failed: ' || SQLERRM, 200));
    RETURN v_response;
END;
$BODY$;







 CREATE OR REPLACE FUNCTION public.upsert_service_connection(
    p_request jsonb
)
RETURNS jsonb
LANGUAGE plpgsql
AS $BODY$
DECLARE
    v_response jsonb;
    v_id bigint;
BEGIN

    v_id := NULLIF(p_request->>'serviceConnectionId', '')::bigint;

    IF v_id IS NOT NULL
       AND EXISTS (
            SELECT 1
            FROM service_connection
            WHERE service_connection_id = v_id
       )
    THEN
        UPDATE public.service_connection
        SET
            consumer_no = p_request ->> 'consumerNumber',
            uan = COALESCE(
                    p_request->>'consumerUAN',
                    p_request ->> 'consumerNumber' || '-1'
                  ),
            connection_type_id =
                CASE
                    WHEN (p_request ->> 'meteringMode')
                        ILIKE ANY (ARRAY['%Fwd%','%Forward%','%Normal%'])
                    THEN 1
                    WHEN (p_request ->> 'meteringMode') ILIKE '%NetBill%'
                    THEN 6
                    WHEN (p_request ->> 'meteringMode') ILIKE '%Net%'
                    THEN 5
                    ELSE NULL
                END,
            connection_status = 1,
            connection_change_reason_id = NULL,
            update_at=now()
        WHERE service_connection_id = v_id;

        v_response := jsonb_build_object(
            'message', 'updated successfully',
            'serviceConnectionId', v_id
        );

    ELSE

        INSERT INTO public.service_connection
        (
            consumer_no,
            uan,
            connection_type_id,
            created_on,
            connection_status,
            connection_change_reason_id
        )
        VALUES
        (
            p_request ->> 'consumerNumber',
            COALESCE(
                p_request->>'consumerUAN',
                p_request ->> 'consumerNumber' || '-1'
            ),
            CASE
                WHEN (p_request ->> 'meteringMode')
                    ILIKE ANY (ARRAY['%Fwd%','%Forward%','%Normal%'])
                THEN 1
                WHEN (p_request ->> 'meteringMode') ILIKE '%NetBill%'
                THEN 6
                WHEN (p_request ->> 'meteringMode') ILIKE '%Net%'
                THEN 5
                ELSE NULL
            END,
            now(),
            1,
            NULL
        )
        RETURNING service_connection_id
        INTO v_id;

        v_response := jsonb_build_object(
            'message', 'inserted successfully',
            'serviceConnectionId', v_id
        );

    END IF;

    RETURN v_response;

EXCEPTION
    WHEN OTHERS THEN
        RETURN jsonb_build_object(
            'message', LEFT('Failed: ' || SQLERRM, 200)
        );
END;
$BODY$;





CREATE OR REPLACE PROCEDURE public.process_meter_inventory(
	IN p_mtrnos text[])
LANGUAGE 'plpgsql'
AS $BODY$
DECLARE
    v_mtrno TEXT;
BEGIN
    -- Loop through each meter number in the array
    FOREACH v_mtrno IN ARRAY p_mtrnos
    LOOP
        -- Update meter table
        UPDATE meter
        SET mtrstatus = 'Inventory',
            meter_condition_id = 3,--(3, 'REMOVED', 'Meter removed from consumer but not yet inspected') Just removed (PD/LE/LR),
            rmks = 'Inventory'
        WHERE mtrno = v_mtrno;
        -- Delete from meterstatus (Installed)
        DELETE FROM meterstatus
        WHERE mtrno = v_mtrno
          AND mtrstatus = 'Installed';
        -- Insert new meterstatus
        -- INSERT INTO meterstatus (mtrno, mtrstatus, rmks, createddate, createdby)
        -- VALUES (v_mtrno, 'Inventory', 'Inventory', NOW(), NULL);
        -- Delete related records
        DELETE FROM meterinstallation WHERE mtrno = v_mtrno;
        DELETE FROM meterreading WHERE mtrno = v_mtrno AND event = 'Installation';
        DELETE FROM metersealdetails WHERE mtrno = v_mtrno;
        DELETE FROM meterimage WHERE mtrno = v_mtrno;
		DELETE FROM public.oldmeterdetails WHERE newmtrno= v_mtrno;
        -- Update allocatedmeters
        UPDATE allocatedmeters
        SET wrktype = 'Inventory',
            allocatedate = NOW()
        WHERE mtrno = v_mtrno;
    END LOOP;
END;
$BODY$;