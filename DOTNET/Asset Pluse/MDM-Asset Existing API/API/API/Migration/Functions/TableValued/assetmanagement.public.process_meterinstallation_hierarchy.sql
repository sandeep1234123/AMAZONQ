-- FUNCTION: public.process_meter_installation(character varying, text, character varying, text, text, character varying, character varying)

-- DROP FUNCTION IF EXISTS public.process_meter_installation(character varying, text, character varying, text, text, character varying, character varying);

CREATE OR REPLACE FUNCTION public.process_meter_installation(
	p_new_meternumber character varying,
	p_new_office_network_hierarchy_levels text,
	p_entityid character varying DEFAULT NULL::character varying,
	p_new_office_network_hierarchy_level_names text DEFAULT NULL::text,
	p_fullpayload text DEFAULT NULL::text,
	p_changetype character varying DEFAULT 'MeterInstallation'::character varying,
	p_operation character varying DEFAULT NULL::character varying)
    RETURNS TABLE(changetype character varying, operation character varying, isactive boolean, statusremarks text, id text, payload text) 
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
    ROWS 1

AS $BODY$
DECLARE
    v_meter_id INT;
    v_payload_id INT:=0;
    v_payload_next_id UUID := gen_random_uuid();
    v_meter_type TEXT;
    v_parts TEXT[];
    v_name_parts TEXT[];
    v_parts_len smallint;
    v_office_hierarchy_len smallint;
    v_network_hierarchy_len smallint:=3;
    v_office_parts TEXT[];
    v_network_parts TEXT[];
    v_office_name_parts TEXT[];
    v_network_name_parts TEXT[];

    v_new_officehierarchy_levels TEXT;
    v_new_networkhierarchy_levels TEXT;
    v_new_officehierarchy_level_names TEXT;
    v_new_networkhierarchy_level_names TEXT;

    v_hierarchy_rec RECORD;
BEGIN
    -- Check meter
    SELECT meterinstallation.id,meterinstallation.instltype INTO v_meter_id,v_meter_type
    FROM meterinstallation
    WHERE meterinstallation.mtrno = p_new_meternumber LIMIT 1;

    IF v_meter_id IS NULL THEN
        RAISE EXCEPTION 'Meter number % does not exist', p_new_meternumber;
    END IF;
     IF v_meter_type IS not NULL and v_meter_type='Feeder Meter' THEN
         v_network_hierarchy_len :=2;
    END IF;
    
    -- Split hierarchy
    v_parts := string_to_array(p_new_office_network_hierarchy_levels, '$$');
    v_parts_len := array_length(v_parts, 1);

    CASE UPPER(v_parts[1])
        --WHEN 'UPCL' THEN v_office_hierarchy_len := 5;
        WHEN 'MSEDCL' THEN v_office_hierarchy_len := 6;
        ELSE v_office_hierarchy_len := 5;
    END CASE;
    --check meter type for porper hierarchy association and in case of HTCT not possible to fix with network level.
    IF v_parts_len <> (v_office_hierarchy_len+v_network_hierarchy_len)  AND (v_meter_type NOT iLIKE 'HTCT%') THEN
        RAISE EXCEPTION 'Expected % hierarchy levels, got %',
            v_office_hierarchy_len+v_network_hierarchy_len, v_parts_len;
    END IF;

    v_office_parts := v_parts[1:v_office_hierarchy_len];
    v_network_parts := CASE
        WHEN v_parts_len > v_office_hierarchy_len
        THEN v_parts[(v_office_hierarchy_len+1):v_parts_len]
    END;

    v_new_officehierarchy_levels := array_to_string(v_office_parts, '$$');
    v_new_networkhierarchy_levels := array_to_string(v_network_parts, '$$');

    -- Split names
    v_name_parts := string_to_array(p_new_office_network_hierarchy_level_names, '$$');

    IF array_length(v_name_parts, 1) <> v_parts_len THEN
        RAISE EXCEPTION 'Hierarchy levels and names count mismatch';
    END IF;

    v_office_name_parts := v_name_parts[1:v_office_hierarchy_len];
    v_network_name_parts := CASE
        WHEN v_parts_len > v_office_hierarchy_len
        THEN v_name_parts[(v_office_hierarchy_len+1):v_parts_len]
    END;

    v_new_officehierarchy_level_names := array_to_string(v_office_name_parts, '$$');
    v_new_networkhierarchy_level_names := array_to_string(v_network_name_parts, '$$');

    -- Process hierarchy
    SELECT * INTO v_hierarchy_rec
    FROM public.process_hierarchy_meter(
        v_new_officehierarchy_levels,
        v_new_officehierarchy_level_names,
        v_new_networkhierarchy_levels,
        v_new_networkhierarchy_level_names
    );

    IF NOT v_hierarchy_rec.issuccess THEN
        RAISE EXCEPTION '%', v_hierarchy_rec.statusremarks;
    END IF;

    -- Update meter hierarchy
    UPDATE meterinstallation
    SET ofclhrchy = v_hierarchy_rec.ofclhrchy,
        nethrchy = v_hierarchy_rec.nethrchy,
        nwdvccode = concat_ws(
            '/',
            v_hierarchy_rec.substation_code,
            v_hierarchy_rec.feeder_code,
            v_hierarchy_rec.dt_code
        ),
        updated_at=now()
    WHERE meterinstallation.id = v_meter_id;

    -- Log success
    PERFORM upsert_changelog(
        p_payload_id      => v_payload_id,
        p_payload_next_id => v_payload_next_id,
        p_entity_id       => p_entityid,
        p_change_type     => p_changetype,
        p_operation       => p_operation,      
        p_statusremarks   => 'Success',
          p_full_payload    => json_build_object(
                                'new_code', p_new_office_network_hierarchy_levels,
                                'new_name', p_new_office_network_hierarchy_level_names,
                                'meter_number', p_new_meternumber
                             )::text
    );

    RETURN QUERY
    SELECT p_changetype, p_operation, TRUE, 'Success',
           v_payload_next_id::text, p_fullpayload;
            RETURN;

-- Log Failed
EXCEPTION WHEN OTHERS THEN
    PERFORM upsert_changelog(
        p_payload_id      => v_payload_id,
        p_payload_next_id => v_payload_next_id,
        p_entity_id       => p_entityid,
        p_change_type     => p_changetype,
        p_operation       => p_operation,
        p_statusremarks   =>  LEFT('Failed: ' || SQLERRM, 50),
          p_full_payload    => json_build_object(
                                'new_code', p_new_office_network_hierarchy_levels,
                                'new_name', p_new_office_network_hierarchy_level_names,
                                'meter_number', p_new_meternumber
                             )::text
    );

    RETURN QUERY
    SELECT p_changetype, p_operation, FALSE,
            LEFT('Failed: ' || SQLERRM, 50),
           v_payload_next_id::text, p_fullpayload;
    RETURN;
END;
$BODY$;

 
 
--select * from dtmaster where dtcode='DUXN636330'
--select * from meterinstallation where mtrno='1000010'
--select * from changelogs  where   entityid='c53017-911e-46b9-972d-ece364e2dbf6'


 --select * from meterinstallation order by id desc limit 1
--select * from changelogs order by id desc limit 10
-- select * from meterinstallation order by id desc limit 10
-- select * from process_meter_installation(
-- 'JB1478712',
-- '01$$100-714$$100-4$$100-15$$100-90$$2005068062$$100050680384$$YZRF998327',
-- 'fb7b7a07-fb24-40b0-92c6-783a1f8a2089',
-- 'UPCL$$HARIDWAR ZONE$$ROORKEE_CIRCLE$$ROORKEE_RURAL$$LANDHAURA$$33/11 kV Mundlana S/s$$11 kV O/G Ghoripura$$25 KVA Near pani ki tanki shikka',	
-- null, 
-- 'MeterInstallation',
-- 'New'
-- )