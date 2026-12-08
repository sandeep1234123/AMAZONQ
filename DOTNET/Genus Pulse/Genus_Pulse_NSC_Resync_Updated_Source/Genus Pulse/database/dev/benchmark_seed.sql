-- Synthetic volume benchmark only. Run against a disposable database.
-- Set v_total_rows to 1000000 for 10 lakh or 1500000 for 15 lakh rows.
-- The MTR-BENCH prefix avoids collision with live meter numbers.

BEGIN;

DO $benchmark$
DECLARE
    v_total_rows INTEGER := 1000000;
BEGIN
    INSERT INTO public.meter
        (mtrno, prjctname, mfrname, commsmode, phase, mtrstatus, isactive, createddate)
    SELECT
        'MTR-BENCH-' || LPAD(i::text, 10, '0'),
        'PRJ-BENCHMARK',
        'GENUS',
        'GPRS',
        '1P',
        CASE (i % 5)
            WHEN 0 THEN 'Inventory'
            WHEN 1 THEN 'Installed'
            WHEN 2 THEN 'HandoverToUtility'
            WHEN 3 THEN 'Provision'
            ELSE 'Scrapped'
        END,
        TRUE,
        NOW() - ((i % 365) * INTERVAL '1 day')
    FROM generate_series(1, v_total_rows) AS series(i)
    ON CONFLICT (mtrno) DO NOTHING;

    INSERT INTO public.meterinstallation
        (consumno, mtrno, instltype, instldate, nwdvccode, consumername, createddate)
    SELECT
        'KNO-BENCH-' || LPAD(i::text, 10, '0'),
        'MTR-BENCH-' || LPAD(i::text, 10, '0'),
        (ARRAY['DT', 'HTCT', 'WC', 'LTCT'])[(i % 4) + 1],
        NOW() - ((i % 180) * INTERVAL '1 day'),
        'SUB_' || (i % 20) || '/FDR_' || (i % 50) || '/DT_' || (i % 100),
        'Benchmark Consumer ' || i,
        NOW()
    FROM generate_series(1, v_total_rows) AS series(i)
    WHERE (i % 5) = 1
    ON CONFLICT DO NOTHING;
END;
$benchmark$;

COMMIT;
