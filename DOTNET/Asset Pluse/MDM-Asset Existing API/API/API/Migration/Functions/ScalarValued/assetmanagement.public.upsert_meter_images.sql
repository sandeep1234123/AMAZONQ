CREATE OR REPLACE FUNCTION upsert_meter_images(
    p_mtrno text,
    p_images jsonb,
    p_event text,
    p_eventdate date
)
RETURNS text
LANGUAGE plpgsql
AS
$$
DECLARE
    k text;
    v jsonb;
    v_count integer := 0;
BEGIN

    -- Process only JSON objects
    IF jsonb_typeof(p_images) <> 'object' THEN
        RETURN 'No meter images available';
    END IF;

    FOR k, v IN
        SELECT *
        FROM jsonb_each(p_images)
    LOOP

        -- Skip null image entries
        IF v IS NULL
           OR v = 'null'::jsonb
        THEN
            CONTINUE;
        END IF;

        INSERT INTO meterimage
        (
            mtrno,
            mtrimg,
            imgtype,
            event,
            eventdate,
            createddate
        )
        VALUES
        (
            p_mtrno,
            v->>'fileName',
            k,
            p_event,
            p_eventdate,
            now()
        );

        v_count := v_count + 1;

    END LOOP;

    RETURN format('Successfully inserted %s image(s)', v_count);

 
END;
$$;