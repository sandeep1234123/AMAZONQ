CREATE OR REPLACE FUNCTION public.upsert_meter_seals(
    p_mtrno text,
    p_seals jsonb,
    p_event text,
    p_eventdate date
)
RETURNS text
LANGUAGE plpgsql
AS $$
DECLARE
    s jsonb;
    v_count integer := 0;
BEGIN

    IF jsonb_typeof(p_seals) <> 'array' THEN
        RETURN 'No old meter seals available';
    END IF;

    FOR s IN
        SELECT value
        FROM jsonb_array_elements(p_seals)
    LOOP
        INSERT INTO metersealdetails(
            mtrno,
            sealtype,
            sealname,
            sealvalue,
            event,
            eventdate,
            createddate
        )
        VALUES (
            p_mtrno,
            s->>'sealType',
            s->>'sealName',
            s->>'sealValue',
            p_event,
            p_eventdate,
            now()
        );

        v_count := v_count + 1;
    END LOOP;

    RETURN format('Successfully inserted %s seal(s)', v_count);
END;
$$;