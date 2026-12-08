-- --1. Insert new mapping
-- -- SELECT upsert_feeder_dt_mapping(
-- --     p_new_feedercode => 'F100',
-- --     p_new_dtcode     => 'DT200',
-- --     p_dateofassociation => NOW(),
-- --     p_isnearest => TRUE
-- -- );
-- --OPTION 3 — Pass a String Literal
-- SELECT upsert_feeder_dt_mapping(
--     p_new_feedercode => 'F100',
--     p_new_dtcode     => 'DT200',
--     p_dateofassociation => '2025-01-01 10:00:00',
--     p_isnearest => TRUE
-- );
-- SELECT upsert_feeder_dt_mapping(
--     p_new_feedercode => 'F1001',
--     p_new_dtcode     => 'DT200',
--     p_dateofassociation => NOW(),
--     p_isnearest      => TRUE
-- );
--select * from feederdtmapping where feedercode='F100' id=98253
  
-- FUNCTION: public.upsert_feeder_dt_mapping(text, text, text, text, timestamp with time zone, timestamp with time zone, text, boolean, boolean)

-- DROP FUNCTION IF EXISTS public.upsert_feeder_dt_mapping(text, text, text, text, timestamp with time zone, timestamp with time zone, text, boolean, boolean);

CREATE OR REPLACE FUNCTION public.upsert_feeder_dt_mapping(
	p_new_feedercode text DEFAULT NULL::text,
	p_new_dtcode text DEFAULT NULL::text,
	p_old_feedercode text DEFAULT NULL::text,
	p_old_dtcode text DEFAULT NULL::text,
	p_dateofassociation timestamp with time zone DEFAULT NULL::timestamp with time zone,
	p_dateofdisassociation timestamp with time zone DEFAULT NULL::timestamp with time zone,
	p_reasonforremoval text DEFAULT NULL::text,
	p_isfarthest boolean DEFAULT NULL::boolean,
	p_isnearest boolean DEFAULT NULL::boolean)
    RETURNS integer
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
AS $BODY$
DECLARE
    v_ids INT[];
    v_row_count INT;
    v_return_id INT;
BEGIN
    ------------------------------------------------------------------
    -- VALIDATION
    ------------------------------------------------------------------
    IF (p_new_feedercode IS NULL AND p_old_feedercode IS NULL) THEN
        RETURN -1;
    END IF;

    IF (p_new_dtcode IS NULL AND p_old_dtcode IS NULL) THEN
        RETURN -1;
    END IF;

    ------------------------------------------------------------------
    -- 1. UPDATE BY NEW IDENTIFIERS
    ------------------------------------------------------------------
    SELECT array_agg(id)
    INTO v_ids
    FROM feederdtmapping
    WHERE feedercode = p_new_feedercode
      AND dtcode = p_new_dtcode;

    IF v_ids IS NOT NULL AND v_ids[1] IS NOT NULL THEN
        v_row_count := array_length(v_ids, 1);

        UPDATE feederdtmapping
        SET
            feedercode             = COALESCE(p_new_feedercode, feedercode),
            dtcode                 = COALESCE(p_new_dtcode, dtcode),
            dateofassociation      = COALESCE(p_dateofassociation, dateofassociation),
            dateofdisassociation   = COALESCE(p_dateofdisassociation, dateofdisassociation),
            reasonforremoval       = COALESCE(p_reasonforremoval, reasonforremoval)           
        WHERE id = ANY(v_ids);

        RETURN CASE WHEN v_row_count > 0 THEN v_ids[1] ELSE 0 END;
    END IF;

    ------------------------------------------------------------------
    -- 2. UPDATE BY OLD IDENTIFIERS
    ------------------------------------------------------------------
    SELECT array_agg(id)
    INTO v_ids
    FROM feederdtmapping
    WHERE feedercode = p_old_feedercode
      AND dtcode = p_old_dtcode;

    IF v_ids IS NOT NULL AND v_ids[1] IS NOT NULL THEN
        v_row_count := array_length(v_ids, 1);

        UPDATE feederdtmapping
        SET
            feedercode             = COALESCE(p_new_feedercode, feedercode),
            dtcode                 = COALESCE(p_new_dtcode, dtcode),
            dateofassociation      = COALESCE(p_dateofassociation, dateofassociation),
            dateofdisassociation   = COALESCE(p_dateofdisassociation, dateofdisassociation),
            reasonforremoval       = COALESCE(p_reasonforremoval, reasonforremoval)             
        WHERE id = ANY(v_ids);

        RETURN CASE WHEN v_row_count > 0 THEN v_ids[1] ELSE 0 END;
    END IF;

    ------------------------------------------------------------------
    -- Verify required fields before INSERT
    ------------------------------------------------------------------
    IF p_new_feedercode IS NULL THEN RETURN -1; END IF;
    IF p_new_dtcode IS NULL THEN RETURN -1; END IF;

    ------------------------------------------------------------------
    -- 3. INSERT NEW ROW
    ------------------------------------------------------------------
    INSERT INTO feederdtmapping(
        feedercode,
        dtcode,
        dateofassociation,
        dateofdisassociation,
        reasonforremoval,
        isfarthest,
        isnearest
    )
    VALUES(
        p_new_feedercode,
        p_new_dtcode,
        p_dateofassociation,
        p_dateofdisassociation,
        p_reasonforremoval,
        p_isfarthest,
        p_isnearest
    )
    RETURNING id INTO v_return_id;

    RETURN v_return_id;
END;
$BODY$;

 
