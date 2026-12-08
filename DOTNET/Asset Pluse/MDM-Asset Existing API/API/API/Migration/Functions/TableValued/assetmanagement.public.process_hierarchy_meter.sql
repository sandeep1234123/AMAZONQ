-- FUNCTION: public.process_network_hierarchy(text, character varying, character varying, text, text, text, text, text, text, text)

-- DROP FUNCTION IF EXISTS public.process_network_hierarchy(text, character varying, character varying, text, text, text, text, text, text, text);
-- select * from public.process_hierarchy_meter('01$$100-714$$100-4$$100-736$$100-739',
-- 'UPCL$$HARIDWAR ZONE$$ROORKEE_CIRCLE$$EDD BHAGWANPUR$$PUHANA',
-- '2005068019$$100050680112$$GQPJ431872',
-- '33/11 kV Chudiyala S/s$$11 kV O/G Dadli$$dadlli ka choraya 100KV'
-- );
 -- FUNCTION: public.process_hierarchy_meter(text, text, text, text)

-- DROP FUNCTION IF EXISTS public.process_hierarchy_meter(text, text, text, text);

CREATE OR REPLACE FUNCTION public.process_hierarchy_meter(
	p_new_officehierarchy_levels text,
	p_new_officehierarchy_level_names text,
	p_new_networkhierarchy_levels text,
	p_new_networkhierarchy_levels_names text)
    RETURNS TABLE(ofclhrchy integer, nethrchy integer, substation_code character varying, feeder_code character varying, dt_code character varying, statusremarks text, issuccess boolean) 
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
    ROWS 1

AS $BODY$
DECLARE
    v_hierarchy_id INT;
    v_substation_id INT;
    v_feeder_id INT;
    v_dt_id INT;
    v_feeder_dt_id INT;
    v_tmp INT;
    v_has_change BOOLEAN := FALSE; --default issuccess false
	v_payload_id INT;
	v_payload_next_id UUID := gen_random_uuid();  -- Generate a new UUID for the payload
    -- Declare array variables to store split string values for old and new levels
    v_new_levels TEXT[];
    v_new_level_names TEXT[];
    v_old_levels TEXT[];

    -- Declare array variables to store split string values for old and new levels
    v_new_network_levels TEXT[];
    v_new_network_level_names TEXT[];
    v_old_network_levels TEXT[];

    -- Explicit parameters for substation, feeder, and DT
    v_substation_new_level     varchar(100);
    v_substation_old_level    TEXT;
    v_substation_new_level_name TEXT;

    v_feeder_new_level      varchar(100);
    v_feeder_old_level     TEXT;
    v_feeder_new_level_name TEXT;

    v_dt_new_level    varchar(100);
    v_dt_old_level     TEXT;
    v_dt_new_level_name TEXT;
    v_network_hierarchy_id INT:=-1;
    v_network_hierarchy_response text;
BEGIN
    -- Split the delimited strings into arrays using '$' as the delimiter
    v_new_levels := string_to_array(p_new_officehierarchy_levels, '$$');
    v_new_level_names := string_to_array(p_new_officehierarchy_level_names, '$$'); 
			
    -- STEP 1: UPSERT HIERARCHY
    v_hierarchy_id := upsert_hierarchy(
        v_new_levels,            -- New levels from input
        v_new_level_names,       -- New level names from input
        1,                       -- Assuming '1' is a constant required for your hierarchy logic
        v_old_levels             -- Old levels (only if provided)
    );
 --function upsert_changelog(uuid, unknown, text, unknown, p_entity_id => text)
    -- If hierarchy creation fails (v_hierarchy_id = -1), log failure and return
    IF v_hierarchy_id = -1 THEN
        RETURN QUERY
        SELECT
            -1,-1
            NULL,
            NULL,
            NULL,
            'office Hierarchy not found',FALSE;
        RETURN;
    END IF;

    -- STEP 2: RESOLVE NETWORK CODES & NAMES
    -- Here, you can use `v_new_levels` and `v_new_level_names` for resolving values, or leave it as is.
     
    v_new_network_levels := string_to_array(p_new_networkhierarchy_levels, '$$');
    v_new_network_level_names := string_to_array(p_new_networkhierarchy_levels_names, '$$');
   
    -- Example (Adjust as necessary for your logic):
    -- Substation (assuming 1st element is the substation of v_new_network_levels)    
v_substation_new_level := v_new_network_levels[1];
v_substation_new_level_name := v_new_network_level_names[1];

-- Feeder
v_feeder_new_level := v_new_network_levels[2];
v_feeder_new_level_name := v_new_network_level_names[2];

-- DT
v_dt_new_level := v_new_network_levels[3];
v_dt_new_level_name := v_new_network_level_names[3];

    

    -- STEP 3: UPSERT SUBSTATION
    IF v_substation_new_level IS NOT NULL AND v_substation_new_level <> '' THEN
       v_substation_id :=upsert_substation(p_new_substation_code=>v_substation_new_level,
       p_substation_name=>v_substation_new_level_name,
       p_substation_code=>v_substation_old_level,
       p_new_ofclhrchy=>v_hierarchy_id) ;
	    IF v_substation_id = -1 THEN
        RETURN QUERY
        SELECT
            v_hierarchy_id,v_network_hierarchy_id,
            v_substation_new_level,
            NULL,
            NULL,
            'SUBSTATION not found',FALSE;
        RETURN;
    	END IF;
    END IF;

    -- STEP 4: UPSERT FEEDER
    IF v_feeder_new_level IS NOT NULL AND v_feeder_new_level <> '' and v_substation_id>0 THEN
    v_feeder_id := upsert_feeder( 
    	p_feedername         => v_feeder_new_level_name,
    	p_new_feedercode     => v_feeder_new_level,
        p_old_feedercode     => v_feeder_old_level,
        p_new_ofclhrchy      => v_hierarchy_id, 
        p_old_ofclhrchy      => v_hierarchy_id, --it should be identical always for feeder/dt change
        p_new_pss            => v_substation_id,
        p_old_pss            => v_substation_id,--it should be identical always for feeder/dt change
    	p_feedercapacity=> 0 --default
    );
         
       IF v_feeder_id = -1 THEN
        RETURN QUERY
        SELECT
            v_hierarchy_id,v_network_hierarchy_id,
            v_substation_new_level,
            v_feeder_new_level,
            NULL,
            'FEEDER not found',FALSE;
        RETURN;
		else
		v_has_change := TRUE; --only in case of feeder we should mark as true
		END IF;
    END IF;

    -- STEP 5: UPSERT DT
    IF v_dt_new_level IS NOT NULL AND v_dt_new_level <> '' and v_feeder_id>0 THEN
     v_dt_id :=   upsert_dt(
     p_new_dtcode     => v_dt_new_level,
      p_old_dtcode     => v_dt_old_level,
    p_dtname         => v_dt_new_level_name,
    p_dtcapacity     => 0,
     p_typeofdt       => 'Public',
     p_new_ofclhrchy  => v_hierarchy_id
 ); 
  IF v_dt_id = -1 THEN
		 RETURN QUERY
        SELECT
            v_hierarchy_id,v_network_hierarchy_id,
            v_substation_new_level,
            v_feeder_new_level,
            v_dt_new_level,
            'DT not found',FALSE;
        RETURN;
    END IF;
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
         RETURN QUERY
        SELECT
            v_hierarchy_id,
            v_network_hierarchy_id,
            v_substation_new_level,
            v_feeder_new_level,
            v_dt_new_level,
            'Failed: code '||v_network_hierarchy_id::text,
            v_has_change;
        RETURN;    
    END IF;
    --------------------------


    -- STEP 6: UPSERT FEEDER-DT MAPPING
    IF v_feeder_id>0 AND v_dt_id >0 THEN
 
     v_feeder_dt_id :=  upsert_feeder_dt_mapping(
     p_new_feedercode => v_feeder_new_level,
     p_new_dtcode     => v_dt_new_level
--     p_dateofassociation => NOW(),
--     p_isnearest      => TRUE
 );
 IF v_feeder_dt_id > 0 THEN v_has_change := TRUE; END IF;
    END IF;

    -- STEP 7: LOG CHANGE
    IF v_has_change THEN
       
		 RETURN QUERY
        SELECT
            v_hierarchy_id,
            v_network_hierarchy_id,
            v_substation_new_level,
            v_feeder_new_level,
            v_dt_new_level,
            'Success',v_has_change;
        RETURN;    
    ELSE
       RETURN QUERY
        SELECT
            v_hierarchy_id,
            v_network_hierarchy_id,
            v_substation_new_level,
            v_feeder_new_level,
            v_dt_new_level,
            'Failed',v_has_change;
        RETURN;
    END IF; 
END;
$BODY$;
 
 
