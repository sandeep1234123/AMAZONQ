-- FUNCTION: public.process_office_hierarchy(character varying, character varying, character varying, character varying, text, character varying, character varying)

-- DROP FUNCTION IF EXISTS public.process_office_hierarchy(character varying, character varying, character varying, character varying, text, character varying, character varying);
--  select * from process_office_hierarchy(
-- '01$$100-714$$100-4$$100-15$$100-90',
-- 'UPCL$$HARIDWAR ZONE$$ROORKEE_CIRCLE$$ROORKEE_RURAL$$LANDHAURA',
-- null,
-- ''
-- '2025-11-20T11:53:41.473Z',
-- 'fb7b7a07-fb24-40b0-92c6-783a1f8a2069',
-- 'OfficeHierarchy',
-- 'New' 
-- )
-- FUNCTION: public.process_office_hierarchy(text, text, text, text, text, character varying, character varying)

-- DROP FUNCTION IF EXISTS public.process_office_hierarchy(text, text, text, text, text, character varying, character varying);

CREATE OR REPLACE FUNCTION public.process_office_hierarchy(
    p_new_officehierarchy_levels       text,
    p_new_officehierarchy_level_names  text,
    p_old_officehierarchy_levels       text DEFAULT NULL::text,
    p_fullpayload                      text DEFAULT NULL::text,
    p_entityid                         text DEFAULT NULL::text,
    p_changetype                       character varying DEFAULT 'OfficeHierarchy',
    p_operation                        character varying DEFAULT NULL
)
RETURNS TABLE (
    changetype     character varying,
    operation      character varying,
    isactive       boolean,
    statusremarks  text,
    id             text,
    payload        text
)
LANGUAGE plpgsql
COST 100
VOLATILE PARALLEL UNSAFE
ROWS 1
AS $BODY$
DECLARE
    v_payload_id      INT  := 0;
    v_payload_next_id UUID := gen_random_uuid();
    v_hierarchy_id    INT;

    v_new_levels      TEXT[];
    v_new_level_names TEXT[];
    v_old_levels      TEXT[];
BEGIN
    ----------------------------------------------------------------
    -- 1. LOG RECEIVED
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
    -- SPLIT LEVELS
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
    -- VALIDATE LEVELS
    ----------------------------------------------------------------
    IF array_length(v_new_levels, 1)
       <> array_length(v_new_level_names, 1)
       OR array_length(v_old_levels, 1)
       <> array_length(v_new_levels, 1)
    THEN
        PERFORM upsert_changelog(
            p_payload_next_id => v_payload_next_id,
            p_change_type     => p_changetype,
            p_operation       => p_operation,
            p_statusremarks   => 'Invalid office Levels',
            p_entity_id       => p_entityid
        );

        RETURN QUERY
        SELECT
            p_changetype,
            p_operation,
            FALSE,
            'Invalid office Levels',
            v_payload_next_id::text,
            p_fullpayload;
        RETURN;
    END IF;

    ----------------------------------------------------------------
    -- 2. PROCESS HIERARCHY
    ----------------------------------------------------------------
    BEGIN
        v_hierarchy_id :=
            upsert_hierarchy(
                v_new_levels,
                v_new_level_names,
                1,
                v_old_levels
            );

        IF v_hierarchy_id = -1 THEN
            PERFORM upsert_changelog(
                p_payload_id      => v_payload_id,
                p_entity_id       => p_entityid,
                p_change_type     => p_changetype,
                p_operation       => p_operation,
                p_payload_next_id => v_payload_next_id,
                p_statusremarks   => 'Failed to process'
            );

            RETURN QUERY
            SELECT
                p_changetype,
                p_operation,
                FALSE,
                'Failed to process',
                v_payload_next_id::text,
                p_fullpayload;
            RETURN;
        END IF;

        ----------------------------------------------------------------
        -- 3. LOG SUCCESS
        ----------------------------------------------------------------
        PERFORM upsert_changelog(
            p_payload_id      => v_payload_id,
            p_entity_id       => p_entityid,
            p_change_type     => p_changetype,
            p_operation       => p_operation,
            p_payload_next_id => v_payload_next_id,
            p_statusremarks   => 'Success'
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
    EXCEPTION
        WHEN OTHERS THEN
            PERFORM upsert_changelog(
                p_payload_id      => v_payload_id,
                p_entity_id       => p_entityid,
                p_change_type     => p_changetype,
                p_operation       => p_operation,
                p_payload_next_id => v_payload_next_id,
                p_statusremarks   => LEFT('Failed: ' || SQLERRM, 50)
            );

            RETURN QUERY
            SELECT
                p_changetype,
                p_operation,
                FALSE,
                LEFT('Failed: ' || SQLERRM, 50),
                v_payload_next_id::text,
                p_fullpayload;
    END;
END;
$BODY$;
