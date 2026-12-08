CREATE OR REPLACE FUNCTION upsert_meter_readings(
    p_mtrno text,
    p_readings jsonb,
    p_event text,
    p_eventdate date
)
RETURNS text
LANGUAGE plpgsql
AS
$$
DECLARE
    r jsonb;
    v_count integer := 0;
BEGIN

    -- Process only JSON arrays
    IF jsonb_typeof(p_readings) <> 'array' THEN
        RETURN 'No meter readings available';
    END IF;

    FOR r IN
        SELECT value
        FROM jsonb_array_elements(p_readings)
    LOOP

        INSERT INTO meterreading
        (
            mtrno,
            readingtype,
            readingvalue,
            unit,
            event,
            eventdate,
            createddate
        )
        VALUES
        (
            p_mtrno,
            r->>'readingType',
            CASE
                WHEN r->>'readingValue' IS NOT NULL
                THEN (r->>'readingValue')::numeric
                ELSE NULL
            END,
            r->>'readingUnit',
            p_event,
            p_eventdate,
            now()
        );

        v_count := v_count + 1;

    END LOOP;

    RETURN format('Successfully inserted %s reading(s)', v_count);

 
END;
$$;