-- -- Table: public.dtmaster

-- -- DROP TABLE IF EXISTS public.dtmaster;
-- --Insert a NEW DT using only NEW identifiers
-- SELECT upsert_dt(
--     p_new_dtcode     => 'DT100',
--     p_dtname         => 'Transformer 100',
--     p_dtcapacity     => 100.50,
--     p_typeofdt       => 'Category A',
--     p_new_ofclhrchy  => 10,
--     p_installedon    => '2023-02-15',
--     p_latitude       => 12.9716,
--     p_longitude      => 77.5946
-- );
-- --Pre-insert an old DT row for update testing
-- INSERT INTO dtmaster(dtcode, dtname, dtcapacity, typeofdt, ofclhrchy)
-- VALUES('DT101', 'Old DT 101', 75.0, 'Category B', 5);
-- --Update existing DT using OLD identifiers only
-- SELECT upsert_dt(
--     p_old_dtcode     => 'DT101',
--     p_old_ofclhrchy  => 5,

--     -- Fields to update:
--     p_dtname         => 'Updated DT 101',
--     p_dtcapacity     => 80.0,
--     p_typeofdt       => 'Category C'
-- );
-- --Update using NEW identifiers (new code + new hierarchy)
-- SELECT upsert_dt(
--     p_new_dtcode     => 'DT1024',
--     p_new_ofclhrchy  => 20,

--     -- Fields to update:
--     p_dtname         => 'DT 1024 Renamed',
--     p_dtcapacity     => 200.0
-- );
-- --Update by OLD and switch to NEW code and hierarchy
-- SELECT upsert_dt(
--     p_old_dtcode     => 'DT101',
--     p_old_ofclhrchy  => 5,

--     p_new_dtcode     => 'DT101A',
--     p_new_ofclhrchy  => 15,

--     p_dtname         => 'DT 101 Upgraded',
--     p_typeofdt       => 'Category X'
-- );
-- --7. Insert a new DT with minimum fields (required only)
-- SELECT upsert_dt(
--     p_new_dtcode     => 'DT200',
--     p_dtname         => 'Transformer 200',
--     p_dtcapacity     => 50.0,
--     p_typeofdt       => 'Category Z',
--     p_new_ofclhrchy  => 30
-- );
-- --8. Insert with extra metadata
-- -- SELECT upsert_dt(
-- --     p_new_dtcode     => 'DT500',
-- --     p_dtname         => 'DT 500',
-- --     p_dtcapacity     => 160.0,
-- --     p_typeofdt       => 'Category High',
-- --     p_new_ofclhrchy  => 9,

-- --     p_requestid      => 'REQ-88911',
-- --     p_scndryvltg     => 11.0,
-- --     p_prmryvltg      => 33.0,
-- --     p_remarks        => 'Installed as part of upgrade program',
-- --     p_istemp         => false
-- -- );
-- -- SELECT * FROM dtmaster WHERE dtcode = 'DT101';
-- -- SELECT * FROM dtmaster WHERE dtcode = 'DT101A';
-- -- SELECT * FROM dtmaster WHERE dtcode = 'DT200';
-- -- SELECT * FROM dtmaster WHERE dtcode = 'DT500';
-- -- SELECT upsert_dt(
-- --     p_old_dtcode     => 'DT500',  
-- --     p_new_ofclhrchy  => 19,
-- --   p_old_ofclhrchy  => 199 
-- -- );

-- FUNCTION: public.upsert_dt(text, text, numeric, timestamp without time zone, numeric, numeric, text, integer, text, integer, text, text, text, text, text, text, numeric, numeric, text, text, integer, timestamp without time zone, text, boolean, timestamp without time zone, timestamp without time zone, boolean, text)

-- DROP FUNCTION IF EXISTS public.upsert_dt(text, text, numeric, timestamp without time zone, numeric, numeric, text, integer, text, integer, text, text, text, text, text, text, numeric, numeric, text, text, integer, timestamp without time zone, text, boolean, timestamp without time zone, timestamp without time zone, boolean, text);

CREATE OR REPLACE FUNCTION public.upsert_dt(
	p_new_dtcode text DEFAULT NULL::text,
	p_dtname text DEFAULT NULL::text,
	p_dtcapacity numeric DEFAULT NULL::numeric,
	p_installedon timestamp without time zone DEFAULT NULL::timestamp without time zone,
	p_latitude numeric DEFAULT NULL::numeric,
	p_longitude numeric DEFAULT NULL::numeric,
	p_typeofdt text DEFAULT NULL::text,
	p_new_ofclhrchy integer DEFAULT NULL::integer,
	p_old_dtcode text DEFAULT NULL::text,
	p_old_ofclhrchy integer DEFAULT NULL::integer,
	p_adtnlname1 text DEFAULT NULL::text,
	p_adtnlname2 text DEFAULT NULL::text,
	p_adtnlname3 text DEFAULT NULL::text,
	p_adtnlname4 text DEFAULT NULL::text,
	p_socket_id text DEFAULT NULL::text,
	p_requestid text DEFAULT NULL::text,
	p_prmryvltg numeric DEFAULT NULL::numeric,
	p_scndryvltg numeric DEFAULT NULL::numeric,
	p_extension text DEFAULT NULL::text,
	p_remarks text DEFAULT NULL::text,
	p_syncattemptcount integer DEFAULT NULL::integer,
	p_lastattemptsyncdatetime timestamp without time zone DEFAULT NULL::timestamp without time zone,
	p_syncremarks text DEFAULT NULL::text,
	p_syncrequired boolean DEFAULT NULL::boolean,
	p_syncdate timestamp without time zone DEFAULT NULL::timestamp without time zone,
	p_updateddatetime timestamp without time zone DEFAULT NULL::timestamp without time zone,
	p_istemp boolean DEFAULT NULL::boolean,
	p_tempdtcode text DEFAULT NULL::text
    )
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
    -------------------------------------------------------------------
    -- VALIDATION (same style as feeder UPSERT)
    -------------------------------------------------------------------
    IF (p_new_dtcode IS NULL AND p_old_dtcode IS NULL) THEN
        RETURN -1;
    END IF;

    IF (p_new_ofclhrchy IS NULL AND p_old_ofclhrchy IS NULL) THEN
        RETURN -1;
    END IF;

    -------------------------------------------------------------------
    -- 1. UPDATE USING NEW KEY (dtcode + ofclhrchy)
    -------------------------------------------------------------------
    SELECT array_agg(id)
    INTO v_ids
    FROM dtmaster
    WHERE dtcode = p_new_dtcode
      AND ofclhrchy = p_new_ofclhrchy;

    IF v_ids IS NOT NULL AND v_ids[1] IS NOT NULL THEN
        v_row_count := array_length(v_ids,1);

        UPDATE dtmaster SET
            dtname       = COALESCE(p_dtname, dtname),
            dtcode       = COALESCE(p_new_dtcode, dtcode),
            dtcapacity   = COALESCE(p_dtcapacity, dtcapacity),
            installedon  = COALESCE(p_installedon, installedon),
            latitude     = COALESCE(p_latitude, latitude),
            longitude    = COALESCE(p_longitude, longitude),
            typeofdt     = COALESCE(p_typeofdt, typeofdt),
            ofclhrchy    = COALESCE(p_new_ofclhrchy, ofclhrchy)
            --adtnlname1   = COALESCE(p_adtnlname1, adtnlname1),
            --adtnlname2   = COALESCE(p_adtnlname2, adtnlname2),
            --adtnlname3   = COALESCE(p_adtnlname3, adtnlname3)
            --adtnlname4   = COALESCE(p_adtnlname4, adtnlname4),
            --socket_id    = COALESCE(p_socket_id, socket_id)
            --requestid    = COALESCE(p_requestid, requestid),
            --prmryvltg    = COALESCE(p_prmryvltg, prmryvltg),
            --scndryvltg   = COALESCE(p_scndryvltg, scndryvltg),
            --extension    = COALESCE(p_extension, extension),
            --remarks      = COALESCE(p_remarks, remarks),
            --syncattemptcount = COALESCE(p_syncattemptcount, syncattemptcount),
            --lastattemptsyncdatetime = COALESCE(p_lastattemptsyncdatetime, lastattemptsyncdatetime),
            --syncremarks = COALESCE(p_syncremarks, syncremarks),
            --syncrequired = COALESCE(p_syncrequired, syncrequired),
            --syncdate = COALESCE(p_syncdate, syncdate),
            --updateddatetime = COALESCE(p_updateddatetime, updateddatetime),
            --istemp = COALESCE(p_istemp, istemp),
            --tempdtcode = COALESCE(p_tempdtcode, tempdtcode)
            ,updated_at=now()
        WHERE id = ANY(v_ids);

        RETURN CASE WHEN v_row_count > 0 THEN v_ids[1] ELSE 0 END;
    END IF;
--RAISE  notice '174';
    -------------------------------------------------------------------
    -- 2. UPDATE USING OLD KEY (dtcode + ofclhrchy)
    -------------------------------------------------------------------
    SELECT array_agg(id)
    INTO v_ids
    FROM dtmaster
    WHERE dtcode = p_old_dtcode
      AND ofclhrchy = p_old_ofclhrchy;
--RAISE  notice '182';
    IF v_ids IS NOT NULL AND v_ids[1] IS NOT NULL THEN
        v_row_count := array_length(v_ids,1);
--RAISE  notice '186';
        UPDATE dtmaster SET
            dtcode       = COALESCE(p_new_dtcode, dtcode),
            dtname       = COALESCE(p_dtname, dtname),
            dtcapacity   = COALESCE(p_dtcapacity, dtcapacity),
            installedon  = COALESCE(p_installedon, installedon),
            latitude     = COALESCE(p_latitude, latitude),
            longitude    = COALESCE(p_longitude, longitude),
            typeofdt     = COALESCE(p_typeofdt, typeofdt),
            ofclhrchy    = COALESCE(p_new_ofclhrchy, ofclhrchy)
            --adtnlname1   = COALESCE(p_adtnlname1, adtnlname1),
            --adtnlname2   = COALESCE(p_adtnlname2, adtnlname2),
            --adtnlname3   = COALESCE(p_adtnlname3, adtnlname3)
            --adtnlname4   = COALESCE(p_adtnlname4, adtnlname4),
            --socket_id    = COALESCE(p_socket_id, socket_id)
            --requestid    = COALESCE(p_requestid, requestid),
            --prmryvltg    = COALESCE(p_prmryvltg, prmryvltg),
            --scndryvltg   = COALESCE(p_scndryvltg, scndryvltg),
            --extension    = COALESCE(p_extension, extension),
            --remarks      = COALESCE(p_remarks, remarks),
            --syncattemptcount = COALESCE(p_syncattemptcount, syncattemptcount),
            --lastattemptsyncdatetime = COALESCE(p_lastattemptsyncdatetime, lastattemptsyncdatetime),
            --syncremarks = COALESCE(p_syncremarks, syncremarks),
            --syncrequired = COALESCE(p_syncrequired, syncrequired),
            --syncdate = COALESCE(p_syncdate, syncdate),
            --updateddatetime = COALESCE(p_updateddatetime, updateddatetime),
            --istemp = COALESCE(p_istemp, istemp),
            --tempdtcode = COALESCE(p_tempdtcode, tempdtcode)
        WHERE id = ANY(v_ids);

        RETURN CASE WHEN v_row_count > 0 THEN v_ids[1] ELSE 0 END;
    END IF;

    -------------------------------------------------------------------
    -- Validate required fields for INSERT
    -------------------------------------------------------------------
    IF p_new_dtcode IS NULL THEN RETURN -1; END IF;
    IF p_new_ofclhrchy IS NULL THEN RETURN -1; END IF;
    IF p_dtname IS NULL THEN RETURN -1; END IF;
    IF p_dtcapacity IS NULL THEN RETURN -1; END IF;
    IF p_typeofdt IS NULL THEN RETURN -1; END IF;

    -------------------------------------------------------------------
    -- 3. INSERT NEW ROW
    -------------------------------------------------------------------
    INSERT INTO dtmaster(
        dtname, dtcode, dtcapacity, installedon, latitude, longitude,
        typeofdt, ofclhrchy, adtnlname1, adtnlname2, adtnlname3
        --adtnlname4, socket_id 
    )
    VALUES(
        p_dtname,
        p_new_dtcode,
        p_dtcapacity,
        p_installedon,
        p_latitude,
        p_longitude,
        p_typeofdt,
        p_new_ofclhrchy,
        p_adtnlname1, p_adtnlname2, p_adtnlname3
        --, p_adtnlname4,p_socket_id        
    )
    RETURNING id INTO v_return_id;

    RETURN v_return_id;
END;
$BODY$;

 
