-- -- Ensure feeder does not exist
-- DELETE FROM feedermaster WHERE id >5356 feedercode='F100';

-- -- Insert new feeder
-- SELECT upsert_feeder(
--     p_new_feedercode     => 'F100',
--     p_feedername         => 'Feeder 100',
--     p_new_ofclhrchy      => 1,
--     p_new_pss            => 10,
--     p_feedercapacity     => 50.0,
--     p_voltagelevel       => 11.0,
--     p_typeoffeeder       => 'Type A'
-- );


-- Pre-insert row
-- INSERT INTO feedermaster(feedercode, feedername, ofclhrchy, pss, feedercapacity, voltagelevel)
-- VALUES('F101', 'Old F101', 2, 11, 60, 33);

-- -- Update name and voltage only
-- SELECT upsert_feeder(
--     p_new_feedercode     => NULL,                -- new code NULL
--     p_feedername         => 'Updated F101222',
--     p_new_ofclhrchy      => 3,                  -- upgrade hierarchy
--     p_new_pss            => 12,                 -- new substation
--     p_feedercapacity     => 60,
--     p_old_feedercode     => 'F101',
--     p_old_ofclhrchy      => 2,
--     p_old_pss            => 11,
--     p_voltagelevel       => 36
-- );

-- SELECT upsert_feeder(
--     p_new_feedercode     => 'F1011',
-- 	p_old_feedercode     => 'F100',
--     p_feedername         => 'Feeder 10011',
--     p_new_ofclhrchy      => 11,
-- 	 p_old_ofclhrchy      =>1111,
--     p_new_pss            => 10,
--     p_feedercapacity     => 50.0,
--     p_voltagelevel       => 11.0,
--     p_typeoffeeder       => 'Type A'
-- );

-- SELECT upsert_feeder( 
-- 	p_old_feedercode     => 'F101',
--     p_new_ofclhrchy      => 11,
-- 	 p_old_ofclhrchy      =>3,
--     p_old_pss            => 12
-- );
--insert newv feeder
-- SELECT upsert_feeder( 
--		p_feedername         => 'Feeder 10011',
-- 	p_new_feedercode     => 'F10121',
--     p_new_ofclhrchy      => 11, 
--     p_new_pss            => 12,
--		p_feedercapacity=> 1
-- );

-- Verify update
-- SELECT * FROM feedermaster WHERE feedercode='F101';


-- Check result
-- SELECT * FROM feedermaster WHERE feedercode='F1011';
-- select * from feedermaster where id=5369
-- FUNCTION: public.upsert_feeder(text, text, integer, integer, numeric, text, integer, integer, numeric, timestamp without time zone, text, boolean, timestamp without time zone, text, numeric, numeric, text, text, text, text, text)

-- DROP FUNCTION IF EXISTS public.upsert_feeder(text, text, integer, integer, numeric, text, integer, integer, numeric, timestamp without time zone, text, boolean, timestamp without time zone, text, numeric, numeric, text, text, text, text, text);

CREATE OR REPLACE FUNCTION public.upsert_feeder(
	p_new_feedercode text DEFAULT NULL::text,
	p_feedername text DEFAULT NULL::text,
	p_new_ofclhrchy integer DEFAULT NULL::integer,
	p_new_pss integer DEFAULT NULL::integer,
	p_feedercapacity numeric DEFAULT NULL::numeric,
	p_old_feedercode text DEFAULT NULL::text,
	p_old_ofclhrchy integer DEFAULT NULL::integer,
	p_old_pss integer DEFAULT NULL::integer,
	p_voltagelevel numeric DEFAULT NULL::numeric,
	p_installedon timestamp without time zone DEFAULT NULL::timestamp without time zone,
	p_typeoffeeder text DEFAULT NULL::text,
	p_isfeedermeterfaulty boolean DEFAULT NULL::boolean,
	p_dateofmeterfaulty timestamp without time zone DEFAULT NULL::timestamp without time zone,
	p_energytype text DEFAULT NULL::text,
	p_latitude numeric DEFAULT NULL::numeric,
	p_longitude numeric DEFAULT NULL::numeric,
	p_adtnlname1 text DEFAULT NULL::text,
	p_adtnlname2 text DEFAULT NULL::text,
	p_adtnlname3 text DEFAULT NULL::text,
	p_adtnlname4 text DEFAULT NULL::text,
	p_socket_id text DEFAULT NULL::text)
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
    -- Validate required parameters
    IF (p_new_feedercode IS NULL AND p_old_feedercode IS NULL) THEN
        --RAISE EXCEPTION 'Either new or old feedercode must be provided';
		RETURN -1;
    END IF;

    IF (p_new_ofclhrchy IS NULL AND p_old_ofclhrchy IS NULL) THEN
        --RAISE EXCEPTION 'Either new or old ofclhrchy must be provided';
		RETURN -1;
    END IF;

    IF (p_new_pss IS NULL AND p_old_pss IS NULL) THEN
        --RAISE EXCEPTION 'Either new or old substation ID (pss) must be provided';
		RETURN -1;
    END IF; 
    
    ----------------------------------------------------------
    -- 1. Try updating by NEW combination (if NEW code/hierarchy/pss exists)
    ----------------------------------------------------------
    SELECT array_agg(id) INTO v_ids
    FROM feedermaster
    WHERE feedercode = p_new_feedercode
      AND ofclhrchy = p_new_ofclhrchy
      AND pss = p_new_pss;

    IF v_ids IS NOT NULL AND v_ids[1] IS NOT NULL THEN
        v_row_count := array_length(v_ids,1);

        UPDATE feedermaster
        SET
            feedername          = COALESCE(p_feedername, feedername),
            voltagelevel        = COALESCE(p_voltagelevel, voltagelevel),
            installedon         = COALESCE(p_installedon, installedon),
            typeoffeeder        = COALESCE(p_typeoffeeder, typeoffeeder),
            isfeedermeterfaulty = COALESCE(p_isfeedermeterfaulty, isfeedermeterfaulty),
            dateofmeterfaulty   = COALESCE(p_dateofmeterfaulty, dateofmeterfaulty),
            energytype          = COALESCE(p_energytype, energytype),
            latitude            = COALESCE(p_latitude, latitude),
            longitude           = COALESCE(p_longitude, longitude),
            feedercapacity      = COALESCE(p_feedercapacity, feedercapacity),
            ofclhrchy           = COALESCE(p_new_ofclhrchy, ofclhrchy),
            pss                 = COALESCE(p_new_pss, pss)
           ,updated_at=now()
        WHERE id = ANY(v_ids);

        RETURN CASE WHEN v_row_count > 0 THEN v_ids[1] ELSE 0 END;
    END IF;
    ----------------------------------------------------------
    -- 2. Try updating by OLD combination
    ----------------------------------------------------------
    SELECT array_agg(id) INTO v_ids
    FROM feedermaster
    WHERE feedercode = p_old_feedercode
      AND ofclhrchy = p_old_ofclhrchy
      AND pss = p_old_pss;

    IF v_ids IS NOT NULL AND v_ids[1] IS NOT NULL THEN
        v_row_count := array_length(v_ids,1);

        UPDATE feedermaster
        SET
            feedercode          = COALESCE(p_new_feedercode, feedercode),--new
            feedername          = COALESCE(p_feedername, feedername),
            voltagelevel        = COALESCE(p_voltagelevel, voltagelevel),
            installedon         = COALESCE(p_installedon, installedon),
            typeoffeeder        = COALESCE(p_typeoffeeder, typeoffeeder),
            isfeedermeterfaulty = COALESCE(p_isfeedermeterfaulty, isfeedermeterfaulty),
            dateofmeterfaulty   = COALESCE(p_dateofmeterfaulty, dateofmeterfaulty),
            energytype          = COALESCE(p_energytype, energytype),
            latitude            = COALESCE(p_latitude, latitude),
            longitude           = COALESCE(p_longitude, longitude),
            feedercapacity      = COALESCE(p_feedercapacity, feedercapacity),
            ofclhrchy           = COALESCE(p_new_ofclhrchy, ofclhrchy),--new
            pss                 = COALESCE(p_new_pss, pss),--new    
            updated_at=now()
        WHERE id = ANY(v_ids);

        RETURN CASE WHEN v_row_count > 0 THEN v_ids[1] ELSE 0 END;
    END IF;

    
    IF (p_new_feedercode  IS NULL ) THEN
        --RAISE EXCEPTION 'Either new feedercode must be provided';
		RETURN -1;
    END IF;

    IF (p_new_ofclhrchy  IS NULL ) THEN
        --RAISE EXCEPTION 'Either new ofclhrchy must be provided';
		RETURN -1;
    END IF;

    IF (p_new_pss IS NULL  ) THEN
        --RAISE EXCEPTION 'Either new substation ID (pss) must be provided';
		RETURN -1;
    END IF;
	IF p_feedername IS NULL THEN
       --RAISE EXCEPTION 'feedername is required';
	   RETURN -1;
    END IF;
	IF p_feedercapacity IS NULL THEN
       --RAISE EXCEPTION 'Feedercapacity is required';
	   RETURN -1;
    END IF;
    ----------------------------------------------------------
    -- 3. Insert new row if neither OLD nor NEW exists
    ----------------------------------------------------------
    INSERT INTO feedermaster(
        feedercode, feedername, voltagelevel, installedon, typeoffeeder,
        isfeedermeterfaulty, dateofmeterfaulty, energytype, latitude, longitude,
        feedercapacity, ofclhrchy, pss, adtnlname1, adtnlname2, adtnlname3
        --, adtnlname4, socket_id
    )
    VALUES (
        COALESCE(p_new_feedercode, p_old_feedercode),
        p_feedername,
        p_voltagelevel,
        p_installedon,
        p_typeoffeeder,
        p_isfeedermeterfaulty,
        p_dateofmeterfaulty,
        p_energytype,
        p_latitude,
        p_longitude,
        p_feedercapacity,
        COALESCE(p_new_ofclhrchy, p_old_ofclhrchy),
        COALESCE(p_new_pss, p_old_pss),
        p_adtnlname1,
        p_adtnlname2,
        p_adtnlname3
        --, p_adtnlname4, p_socket_id
    )
    RETURNING id INTO v_return_id;

    RETURN v_return_id;
END;
$BODY$;

 
