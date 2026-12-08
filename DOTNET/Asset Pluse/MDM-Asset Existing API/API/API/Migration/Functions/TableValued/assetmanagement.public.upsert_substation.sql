
-- select *  from substation where substationcode='SUB001_NEW4';
-- select * delete from substation where id=1181;
-- select *   from substation where substationcode='SS800';
-- select * from substation where id=1172;

--Insert new substation (fresh code, no old code)
-- SELECT upsert_substation(
--     'SS100',             	-- new code
--     'Substation 100 q',    	-- name
--     1,                   	-- new hierarchy
--     NULL,                	-- old code
--     NULL,                	-- old hierarchy
--     22.55,               	-- latitude
--     88.44,               	-- longitude
--     'A1', 'A2', 'A3', 'A4'
-- );
--Insert with old code provided but does not exist
-- SELECT upsert_substation(
--     'SS101',             -- new code
--     'Substation 101',    -- name
--     2,                   -- new hierarchy
--     'SSXXX',             -- old code (doesn’t exist)
--     99                   -- old hierarchy (doesn’t exist)
-- );

-- Pre-insert to create duplicate
-- INSERT INTO substation(substationcode, substationname, ofclhrchy)
-- VALUES('SS200', 'Old Name', 3);
-- --Update existing substation using new code + new hierarchy
-- SELECT upsert_substation(
--     'SS200',            -- new code exists
--     'Updated Name',     -- updated name
--     3,                  -- same hierarchy
--     NULL,               -- old code
--     NULL,               -- old hierarchy
--     11.11,              -- latitude
--     22.22               -- longitude
-- );

--Update existing substation using old code + old hierarchy
-- Pre-insert old row
-- INSERT INTO substation(substationcode, substationname, ofclhrchy)
-- VALUES('SS300', 'Old SS300', 4);

-- SELECT upsert_substation(
--     'SS300_NEW',        -- new code
--     'SS300 Updated',    -- new name
--     5,                  -- new hierarchy
--     'SS300',            -- old code
--     4                   -- old hierarchy
-- );
--Skip insert/update if both hierarchies NULL
-- SELECT upsert_substation(
--     'SS400',
--     'Substation 400',
--     NULL,               -- new hierarchy NULL
--     NULL,
--     NULL
-- );

--Skip insert/update if both codes NULL
-- SELECT upsert_substation(
--     NULL,
--     'No Code Substation',
--     6,                  		-- hierarchy exists
--     NULL,
--     NULL
-- );

--Update multiple rows (duplicate NEW code + NEW hierarchy)
-- Pre-insert duplicate
-- INSERT INTO substation(substationcode, substationname, ofclhrchy)
-- VALUES('SS500', 'SS500 Old1', 7),
--       ('SS500', 'SS500 Old2', 7);

-- SELECT upsert_substation(
--     'SS500',
--     'SS500 Updated',
--     7
-- );

--Insert when old code exists but new code is NULL
-- Pre-insert old row
-- INSERT INTO substation(substationcode, substationname, ofclhrchy)
-- VALUES('SS600', 'Old SS600', 8);

-- SELECT upsert_substation(
--     NULL,                -- new code NULL
--     'SS600 Updated',     -- new name
--     9,                   -- new hierarchy
--     'SS600',             -- old code exists
--     8                    -- old hierarchy exists
-- );

--Insert with minimal data (no coordinates or extra names)
-- SELECT upsert_substation(
--     'SS700',
--     'Substation 700',
--     10
-- );
--Update only non-null fields (partial update)
-- Pre-insert row
-- INSERT INTO substation(substationcode, substationname, ofclhrchy, latitude)
-- VALUES('SS800', 'Old SS800', 11, 12.34);

-- SELECT upsert_substation(
--     NULL,                  -- new code NULL
--     'Updated SS800',       -- update name only
--     12,                    -- new hierarchy
--     'SS800',               -- old code
--     11                     -- old hierarchy
-- );





-- FUNCTION: public.upsert_substation(text, text, integer, text, integer, numeric, numeric, text, text, text, text)

-- DROP FUNCTION IF EXISTS public.upsert_substation(text, text, integer, text, integer, numeric, numeric, text, text, text, text);

CREATE OR REPLACE FUNCTION public.upsert_substation(
	p_new_substation_code text DEFAULT NULL::text,
	p_substation_name text DEFAULT NULL::text,
	p_new_ofclhrchy integer DEFAULT NULL::integer,
	p_substation_code text DEFAULT NULL::text,
	p_ofclhrchy integer DEFAULT NULL::integer,
	p_latitude numeric DEFAULT NULL::numeric,
	p_longitude numeric DEFAULT NULL::numeric,
	p_adtnlname1 text DEFAULT NULL::text,
	p_adtnlname2 text DEFAULT NULL::text,
	p_adtnlname3 text DEFAULT NULL::text,
	p_adtnlname4 text DEFAULT NULL::text)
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
    ----------------------------------------------------------
    -- EXIT only if BOTH hierarchies are NULL
    ----------------------------------------------------------
    IF p_new_ofclhrchy IS NULL AND p_ofclhrchy IS NULL THEN
        RETURN -1;
    END IF;

    ----------------------------------------------------------
    -- EXIT only if BOTH codes are NULL
    ----------------------------------------------------------
    IF p_new_substation_code IS NULL AND p_substation_code IS NULL THEN
        RETURN -1;
    END IF;

    ----------------------------------------------------------
    -- 1. Check NEW code + NEW hierarchy
    ----------------------------------------------------------
    SELECT array_agg(id)
    INTO v_ids
    FROM substation
    WHERE substationcode = COALESCE( p_new_substation_code,p_substation_code) 
      AND ofclhrchy = p_new_ofclhrchy;

    IF v_ids IS NOT NULL AND v_ids[1] IS NOT NULL THEN
        v_row_count := array_length(v_ids, 1);

        UPDATE substation
        SET 
            substationname = COALESCE(p_substation_name, substationname),
            --latitude       = COALESCE(p_latitude, latitude),
            --longitude      = COALESCE(p_longitude, longitude),
            --adtnlname1     = COALESCE(p_adtnlname1, adtnlname1),
            --adtnlname2     = COALESCE(p_adtnlname2, adtnlname2),
            --adtnlname3     = COALESCE(p_adtnlname3, adtnlname3),
            adtnlname4     = COALESCE(p_adtnlname4, adtnlname4),
            updated_at=now()
        WHERE id = ANY(v_ids);

        RETURN CASE WHEN v_row_count > 0 THEN v_ids[1] ELSE 0 END;
    END IF;

    ----------------------------------------------------------
    -- 2. Check OLD code + OLD hierarchy
    ----------------------------------------------------------
    SELECT array_agg(id)
    INTO v_ids
    FROM substation
    WHERE substationcode = COALESCE(p_substation_code, p_new_substation_code)
      AND ofclhrchy = COALESCE(p_ofclhrchy, p_new_ofclhrchy);

    IF v_ids IS NULL OR v_ids[1] IS NULL THEN
        ----------------------------------------------------------
        -- INSERT NEW ROW
        ----------------------------------------------------------
        INSERT INTO substation(
            substationcode, substationname, latitude, longitude,
            adtnlname1, adtnlname2, adtnlname3, adtnlname4, ofclhrchy
        )
        VALUES (
            COALESCE(p_new_substation_code, p_substation_code),
            p_substation_name,
            p_latitude,
            p_longitude,
            p_adtnlname1,
            p_adtnlname2,
            p_adtnlname3,
            p_adtnlname4,
            COALESCE(p_new_ofclhrchy, p_ofclhrchy)
        )
        RETURNING id INTO v_return_id;

        RETURN v_return_id;
    END IF;

    ----------------------------------------------------------
    -- 3. UPDATE OLD entries → move to NEW code/hierarchy
    ----------------------------------------------------------
    v_row_count := array_length(v_ids, 1);

    UPDATE substation
    SET 
        substationcode = COALESCE(p_new_substation_code, substationcode),
        substationname = COALESCE(p_substation_name, substationname),
        --latitude       = COALESCE(p_latitude, latitude),
        --longitude      = COALESCE(p_longitude, longitude),
        --adtnlname1     = COALESCE(p_adtnlname1, adtnlname1),
        --adtnlname2     = COALESCE(p_adtnlname2, adtnlname2),
        --adtnlname3     = COALESCE(p_adtnlname3, adtnlname3),
        --adtnlname4     = COALESCE(p_adtnlname4, adtnlname4),
        ofclhrchy      = COALESCE(p_new_ofclhrchy, p_ofclhrchy),
        updated_at=now()
    WHERE id = ANY(v_ids);

    RETURN CASE WHEN v_row_count > 0 THEN v_ids[1] ELSE 0 END;
END;
$BODY$;

 

