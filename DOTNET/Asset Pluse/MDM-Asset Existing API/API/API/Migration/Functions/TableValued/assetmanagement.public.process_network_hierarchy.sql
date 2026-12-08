-- FUNCTION: public.process_network_hierarchy(text, character varying, character varying, text, text, text, text, text, text, text)

-- DROP FUNCTION IF EXISTS public.process_network_hierarchy(text, character varying, character varying, text, text, text, text, text, text, text);

CREATE OR REPLACE FUNCTION public.process_network_hierarchy(
	p_entityid text,
	p_changetype character varying,
	p_operation character varying,
	p_new_officehierarchy_levels text,
	p_new_officehierarchy_level_names text,
	p_old_officehierarchy_levels text DEFAULT NULL::text,
	p_new_networkhierarchy_levels text DEFAULT NULL::text,
	p_new_networkhierarchy_levels_names text DEFAULT NULL::text,
	p_old_networkhierarchy_levels text DEFAULT NULL::text,
	p_fullpayload text DEFAULT NULL::text)
    RETURNS TABLE(changetype character varying, operation character varying, isactive boolean, statusremarks text, id text, payload text) 
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
    ROWS 1

AS $BODY$
DECLARE
    v_hierarchy_id    INT;
    v_substation_id   INT;
    v_feeder_id       INT;
    v_dt_id           INT;
    v_feeder_dt_id    INT;

    v_has_change      BOOLEAN := FALSE;
    v_payload_id      INT := 0;
    v_payload_next_id UUID := gen_random_uuid();

    v_new_levels      TEXT[];
    v_new_level_names TEXT[];
    v_old_levels      TEXT[];

    v_new_network_levels       TEXT[];
    v_new_network_level_names  TEXT[];
    v_old_network_levels       TEXT[];
    v_network_hierarchy_id INT;
BEGIN
    ----------------------------------------------------------------
    -- LOG RECEIVED
    ----------------------------------------------------------------
    PERFORM upsert_changelog(
        p_payload_id      => v_payload_id,
        p_entity_id       => p_entityid,
        p_change_type     => p_changetype,
        p_operation       => p_operation,
        p_full_payload    => p_fullpayload,
        p_payload_next_id => v_payload_next_id,
        p_statusremarks   => 'Received'
    );

    ----------------------------------------------------------------
    -- SPLIT OFFICE HIERARCHY
    ----------------------------------------------------------------
    v_new_levels :=
        string_to_array(p_new_officehierarchy_levels, '$$');

    v_new_level_names :=
        string_to_array(p_new_officehierarchy_level_names, '$$');

    v_old_levels :=
        CASE
            WHEN p_old_officehierarchy_levels IS NOT NULL
            THEN string_to_array(p_old_officehierarchy_levels, '$$')
        END;

    ----------------------------------------------------------------
    -- VALIDATE OFFICE HIERARCHY
    ----------------------------------------------------------------
    IF array_length(v_new_levels, 1) <> array_length(v_new_level_names, 1)
       OR array_length(v_old_levels, 1) <> array_length(v_new_level_names, 1)
    THEN
        PERFORM upsert_changelog(
            p_payload_next_id => v_payload_next_id,
            p_change_type     => 'NetworkHierarchy',
            p_operation       => p_operation,
            p_statusremarks   => 'Invalid Levels',
            p_entity_id       => p_entityid
        );

        RETURN QUERY
        SELECT
            p_changetype,
            p_operation,
            FALSE,
            'Invalid Levels',
            v_payload_next_id::text,
            p_fullpayload;
        RETURN;
    END IF;

    ----------------------------------------------------------------
    -- UPSERT OFFICE HIERARCHY
    ----------------------------------------------------------------
    v_hierarchy_id :=
        upsert_hierarchy(
            v_new_levels,
            v_new_level_names,
            1,
            v_old_levels
        );

    IF v_hierarchy_id = -1 THEN
        PERFORM upsert_changelog(
            p_payload_next_id => v_payload_next_id,
            p_change_type     => 'NetworkHierarchy',
            p_operation       => p_operation,
            p_statusremarks   => 'Invalid office hierarchy',
            p_entity_id       => p_entityid
        );

        RETURN QUERY
        SELECT
            p_changetype,
            p_operation,
            FALSE,
            'Invalid office hierarchy',
            v_payload_next_id::text,
            p_fullpayload;
        RETURN;
    END IF;

    ----------------------------------------------------------------
    -- SPLIT NETWORK HIERARCHY
    ----------------------------------------------------------------
    v_new_network_levels :=
        string_to_array(p_new_networkhierarchy_levels, '$$');

    v_new_network_level_names :=
        string_to_array(p_new_networkhierarchy_levels_names, '$$');

    v_old_network_levels :=
        CASE
            WHEN p_old_networkhierarchy_levels IS NOT NULL
            THEN string_to_array(p_old_networkhierarchy_levels, '$$')
        END;

    ----------------------------------------------------------------
    -- VALIDATE NETWORK HIERARCHY
    ----------------------------------------------------------------
    IF array_length(v_new_network_levels, 1)
       <> array_length(v_new_network_level_names, 1)
       OR array_length(v_old_network_levels, 1)
       <> array_length(v_new_network_levels, 1)
    THEN
        PERFORM upsert_changelog(
            p_payload_next_id => v_payload_next_id,
            p_change_type     => 'NetworkHierarchy',
            p_operation       => p_operation,
            p_statusremarks   => 'Invalid network Levels',
            p_entity_id       => p_entityid
        );

        RETURN QUERY
        SELECT
            p_changetype,
            p_operation,
            FALSE,
            'Invalid network Levels',
            v_payload_next_id::text,
            p_fullpayload;
        RETURN;
    END IF;

    ----------------------------------------------------------------
    -- UPSERT NETWORK ENTITIES
    ----------------------------------------------------------------
    IF v_new_network_levels[1] IS NOT NULL THEN
        v_substation_id :=
            upsert_substation(
                p_new_substation_code => v_new_network_levels[1],
                p_substation_name     => v_new_network_level_names[1],
                p_substation_code     => v_old_network_levels[1],
                p_new_ofclhrchy       => v_hierarchy_id
            );
            v_has_change := TRUE;
    END IF;

    IF v_new_network_levels[2] IS NOT NULL
       AND v_substation_id > 0
    THEN
        v_feeder_id :=
            upsert_feeder(
                p_feedername     => v_new_network_level_names[2],
                p_new_feedercode => v_new_network_levels[2],
                p_old_feedercode => v_old_network_levels[2],
                p_new_ofclhrchy  => v_hierarchy_id,
                p_old_ofclhrchy  => v_hierarchy_id, --it should be identical always for feeder/dt change
                p_new_pss        => v_substation_id,
                p_old_pss        => v_substation_id,--it should be identical always for feeder/dt change
                p_feedercapacity => 0
            );
            v_has_change := FALSE;
            --if no dt
            IF v_new_network_levels[3] IS NULL
            Then
            v_has_change := TRUE;
            end if;

    END IF;

    IF v_new_network_levels[3] IS NOT NULL
       AND v_feeder_id > 0
    THEN
        v_dt_id :=
            upsert_dt(
                p_new_dtcode    => v_new_network_levels[3],
                p_old_dtcode    => v_old_network_levels[3],
                p_dtname        => v_new_network_level_names[3],
                p_dtcapacity    => 0,
                p_typeofdt      => 'Public',
                p_new_ofclhrchy => v_hierarchy_id
            );
    END IF;

     ----------------------------------------------------------------
    -- UPSERT NETWORK HIERARCHY
    ----------------------------------------------------------------
    v_network_hierarchy_id :=
    upsert_network_hierarchy(
        v_hierarchy_id,
        v_new_network_levels, 
        v_old_network_levels
    );

    IF v_network_hierarchy_id <= 0 THEN        
        -- NOT an integer → upsert into changelog
        PERFORM upsert_changelog(
            p_payload_next_id => v_payload_next_id,
            p_change_type     => 'NetworkHierarchy',
            p_operation       => p_operation,
            p_statusremarks   =>  LEFT('Failed: code' || v_network_hierarchy_id::text, 50),  
            p_entity_id       => p_entityid
        );
        RETURN QUERY
        SELECT
            p_changetype,
            p_operation,
            FALSE,
            v_network_hierarchy_id::text,
            v_payload_next_id::text,
            p_fullpayload;
        RETURN;
    END IF;
    --------------------------
     


    IF v_feeder_id > 0
       AND v_dt_id > 0
    THEN
        v_feeder_dt_id :=
            upsert_feeder_dt_mapping(
                p_new_feedercode => v_new_network_levels[2],
                p_new_dtcode     => v_new_network_levels[3]
            );
        v_has_change := FALSE;
        IF v_feeder_dt_id > 0 THEN
            v_has_change := TRUE;
        END IF;
    END IF;

    ----------------------------------------------------------------
    -- FINAL LOGGING
    ----------------------------------------------------------------
    IF v_has_change THEN
        PERFORM upsert_changelog(
            p_payload_next_id => v_payload_next_id,
            p_change_type     => 'NetworkHierarchy',
            p_operation       => p_operation,
            p_statusremarks   => 'Success',
            p_entity_id       => p_entityid
        );

        RETURN QUERY
        SELECT
            p_changetype,
            p_operation,
            TRUE,
            'Success',
            v_payload_next_id::text,
            p_fullpayload;
        RETURN;
    ELSE
        PERFORM upsert_changelog(
            p_payload_next_id => v_payload_next_id,
            p_change_type     => 'NetworkHierarchy',
            p_operation       => p_operation,
            p_statusremarks   => 'No Change',
            p_entity_id       => p_entityid
        );

        RETURN QUERY
        SELECT
            p_changetype,
            p_operation,
            TRUE,
            'No Change',
            v_payload_next_id::text,
            p_fullpayload;
        RETURN;
    END IF;

EXCEPTION
    WHEN OTHERS THEN
     PERFORM upsert_changelog(
            p_payload_next_id => v_payload_next_id,
            p_change_type     => 'NetworkHierarchy',
            p_operation       => p_operation,
            p_statusremarks   =>  LEFT('Failed: ' || SQLERRM, 50),
            p_entity_id       => p_entityid
        );
        RETURN QUERY
        SELECT
            p_changetype,
            p_operation,
            FALSE,
            'Failed: ' || SQLERRM,
            v_payload_next_id::text,
            p_fullpayload;
END;
$BODY$; 
 

 

--SELECT * FROM public.network_hierarchy
--ORDER BY id DESC LIMIT 100
 
--  WITH parsed AS (
--    SELECT
--        id,
--  		ofclhrchy,
--        string_to_array(nwdvccode, '/') AS arr
--    FROM meterinstallation
--    WHERE nwdvccode IS NOT NULL
--    AND nethrchy is null
--    order by id desc limit 10000
--    ),
--  hierarchy_map AS (
--    SELECT
--        id,
--        upsert_network_hierarchy(
--  		ofclhrchy,
--            CASE
--                WHEN arr[1] = '33' AND array_length(arr,1) >= 2 THEN
--                    ARRAY[
--                        arr[1] || '/' || arr[2],
--                        arr[3],
--                        arr[4],
--                        arr[5]
--                    ]
--                ELSE
--                    ARRAY[
--                        arr[1],
--                        arr[2],
--                        arr[3],
--                        arr[4]
--                    ]
--            END,
--            NULL
--        ) AS hierarchy_id
--    FROM parsed
--    ) 
--  UPDATE meterinstallation m
--  SET nethrchy = h.hierarchy_id::INT
--  FROM hierarchy_map h
--  WHERE m.id = h.id AND nethrchy is null
--  AND h.hierarchy_id::text ~ '^[0-9]+$';
--  
--  
--  
--  WITH parsed AS (
--    SELECT
--        ofclhrchy,
--        string_to_array(nwdvccode, '/') AS arr
--    FROM meterinstallation
--    WHERE nwdvccode IS NOT NULL
--  )
--  UPDATE network_hierarchy m
--  SET ofclhrchy = h.ofclhrchy
--  FROM parsed h
--  WHERE m.l1 = h.arr[1]
--    AND m.l2 = h.arr[2]
--    AND m.ofclhrchy IS NULL
--    AND EXISTS (
--        SELECT 1
--        FROM hierarchy hh
--        WHERE hh.ofclhrchy = h.ofclhrchy
--    );
--  
--  
--  
--  
--  WITH extracted AS (
--    SELECT
--      c.id,
--      MAX(CASE WHEN elem->>'ChangeType' = 'OfficeHierarchy'
--           THEN string_to_array(elem->'ChangeTypeValue'->>'New_Code', '$$') END) AS o_arr,
--      MAX(CASE WHEN elem->>'ChangeType' = 'NetworkHierarchy'
--           THEN string_to_array(elem->'ChangeTypeValue'->>'New_Code', '$$') END) AS n_arr
--    FROM changelog c,
--         jsonb_array_elements(c.fullpayload::jsonb -> 'Changes') elem
--    GROUP BY c.id
--  )
--  UPDATE network_hierarchy nh
--  SET ofclhrchy = h.id
--  FROM extracted e
--  JOIN hierarchy h
--    ON h.l1 = e.o_arr[2]
--  AND h.l2 = e.o_arr[3]
--  AND h.l3 = e.o_arr[4]
--  AND h.l4 = e.o_arr[5]
--  WHERE nh.l1 = e.n_arr[1]
--    AND nh.l2 = e.n_arr[2]
--    AND nh.l3 = e.n_arr[3]
--    AND nh.ofclhrchy IS NULL
--    AND array_length(e.o_arr,1) >= 5
--    AND array_length(e.n_arr,1) >= 3;

