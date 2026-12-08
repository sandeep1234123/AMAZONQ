CREATE OR REPLACE FUNCTION public.update_dtcapacity_from_meterinstallation()
RETURNS INTEGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_updated_count INTEGER;
BEGIN
    UPDATE public.dtmaster d
    SET dtcapacity = (mi.extension::jsonb ->> 'DTC_CAPACITY')::numeric
    FROM public.meterinstallation mi
    WHERE
        d.dtcapacity = 0
        AND mi.instltype = 'DT Meter'
        AND d.dtcode = split_part(mi.nwdvccode, '/', 3)
        AND d.ofclhrchy = mi.ofclhrchy
        AND (mi.extension::jsonb ->> 'DTC_CAPACITY') IS NOT NULL
        AND (mi.extension::jsonb ->> 'DTC_CAPACITY') ~ '^[0-9]+(\.[0-9]+)?$';

    GET DIAGNOSTICS v_updated_count = ROW_COUNT;
    RETURN v_updated_count;
END;
$$;
