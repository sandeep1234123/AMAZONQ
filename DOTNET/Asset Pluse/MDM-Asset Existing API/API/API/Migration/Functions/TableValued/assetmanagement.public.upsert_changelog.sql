CREATE OR REPLACE FUNCTION public.upsert_changelog(
	p_payload_next_id uuid,
	p_entity_id character varying,
	p_full_payload text DEFAULT NULL::text,
	p_payload_id integer DEFAULT -1::integer,
	p_change_type text DEFAULT NULL::text,
	p_operation text DEFAULT NULL::text,
	p_old_code text DEFAULT NULL::text,
	p_old_name text DEFAULT NULL::text,
	p_new_code text DEFAULT NULL::text,
	p_new_name text DEFAULT NULL::text,
	p_statusremarks text DEFAULT 'Received'::text)
    RETURNS void
    LANGUAGE 'plpgsql'
    COST 100
    VOLATILE PARALLEL UNSAFE
AS $BODY$
BEGIN
    -- Step 1: Try to update existing row first
    UPDATE changelogs
    SET
        fullpayload = COALESCE(p_full_payload, fullpayload),
        statusremarks = COALESCE(p_statusremarks, statusremarks, 'Received'),
        isactive = TRUE,
        updatedat = NOW()
    WHERE payloadnextid = p_payload_next_id
      AND entityid = p_entity_id;

    -- Step 2: Insert only if no row was updated
    IF NOT FOUND THEN
        INSERT INTO changelogs (
            payloadid, entityid, changetype, operation,
            oldcode, oldname, newcode, newname,
            statusremarks, isactive, fullpayload, updatedat, payloadnextid
        ) VALUES (
            p_payload_id, p_entity_id, p_change_type, p_operation,
            p_old_code, p_old_name, p_new_code, p_new_name,
            COALESCE(p_statusremarks, 'Received'),
            TRUE,
            p_full_payload,
            NOW(),
            p_payload_next_id
        );
    END IF;
END;
$BODY$; 

--CREATE OR REPLACE   FUNCTION public.upsert_changelog(
--    p_payload_next_id uuid,  -- This is required and must always be passed
--	p_entity_id character varying(100),
--	p_full_payload text DEFAULT NULL,
--    p_payload_id integer DEFAULT NULL,    
--    p_change_type text DEFAULT NULL,  -- changetype can still be passed, but won't be part of the conflict key
--    p_operation text DEFAULT NULL,  -- Remove this if you no longer want to pass operation during update
--    p_old_code text DEFAULT NULL,
--    p_old_name text DEFAULT NULL,
--    p_new_code text DEFAULT NULL,
--    p_new_name text DEFAULT NULL,   
--    p_statusremarks text DEFAULT 'Received'  -- Default 'Received' if not provided
--)
--RETURNS void
--LANGUAGE 'plpgsql'
--COST 100
--VOLATILE PARALLEL UNSAFE
--AS $BODY$
--BEGIN
--    -- Insert into changelogs or update existing if conflict occurs
--    INSERT INTO changelogs (
--        payloadid, entityid, changetype, operation,
--        oldcode, oldname, newcode, newname,
--        statusremarks, isactive, fullpayload, updatedat, payloadnextid
--    ) VALUES (
--        p_payload_id, p_entity_id, p_change_type, p_operation,
--        p_old_code, p_old_name, p_new_code, p_new_name,
--        COALESCE(p_statusremarks, 'Received'),  -- Default to 'Received' if statusremarks is NULL
--        TRUE, p_full_payload, NOW(), p_payload_next_id  -- Use the passed UUID
--    )
--    ON CONFLICT (payloadnextid,entityid)  -- Conflict on payloadnextid alone (since changetype and operation are not passed)
--    DO UPDATE SET 
--        fullpayload = EXCLUDED.fullpayload,  -- Update fullpayload with new value
--        statusremarks = COALESCE(p_statusremarks, 'Received'),  -- Update statusremarks, defaulting to 'Received' if NULL
--        isactive = TRUE,  -- Ensure record is active
--        updatedat = NOW();  -- Update the timestamp on conflict
--END;
--$BODY$;
--

-- SELECT public.upsert_changelog(
--     p_payload_next_id := 'a0eebd5a-1234-4b8b-9d2e-d34d6d2f75c3',  -- Your custom UUID
--     p_payload_id := 123,
--     p_entity_id := 456,
--     p_change_type := 'OfficeHierarchy',  -- Changetype is passed for the insert
--     p_operation := 'New',  -- Operation can still be passed for the insert
--     p_old_code := 'OldCode',
--     p_old_name := 'OldName',
--     p_new_code := 'NewCode',
--     p_new_name := 'NewName',
--     p_full_payload := '{"example": "data"}'
--     -- No statusremarks passed, so it defaults to 'Received'
-- );


-- SELECT public.upsert_changelog(
--     p_payload_next_id := 'a0eebd5a-1234-4b8b-9d2e-d34d6d2f75c3',  -- Your custom UUID
--     p_payload_id := 123,
--     p_entity_id := 456,
--     p_full_payload := '{"updated": "data"}',  -- New full payload for the update
--     p_statusremarks := 'Success'  -- Provide custom statusremarks
-- );
