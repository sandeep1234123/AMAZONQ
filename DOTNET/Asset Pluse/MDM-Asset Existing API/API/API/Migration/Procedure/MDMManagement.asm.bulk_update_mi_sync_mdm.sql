-- PROCEDURE: asm.bulk_update_mi_sync_mdm()

-- DROP PROCEDURE IF EXISTS asm.bulk_update_mi_sync_mdm();

CREATE OR REPLACE PROCEDURE asm.bulk_update_mi_sync_mdm(
	)
LANGUAGE 'plpgsql'
AS $BODY$

declare v_last_run_at TIMESTAMP;
    v_next_run_at TIMESTAMP;
    v_now TIMESTAMP := now();

BEGIN
    RAISE NOTICE 'START >> %', now();
	
	SELECT
        COALESCE(last_run_at, now() - interval '2 days'),
        next_run_at
    INTO
        v_last_run_at,
        v_next_run_at
    FROM asm.crawler_sync_jobs
    WHERE function_name = 'bulk_update_mi_sync_mdm';

    /*
        Skip execution if next_run_at is in future
    */
    IF v_next_run_at IS NOT NULL
       AND v_now < v_next_run_at
    THEN
        RAISE NOTICE
            'Skipping execution. Current Time: %, Next Run At: %',
            v_now,
            v_next_run_at;

        RETURN;
    END IF;

           UPDATE master.meters mm
        SET
            network_hierarchy = asset.nwdvccode,
            official_hierarchy = CONCAT(
                replace(asset.l1,'/','-'), '/',
                replace(asset.l2,'/','-'), '/',
                replace(asset.l3,'/','-'), '/',
                replace(asset.l4,'/','-'), '/'
            ),
            substation_code = split_part(asset.nwdvccode, '/', 1),
            feeder_code     = split_part(asset.nwdvccode, '/', 2),
            dt_code         = split_part(asset.nwdvccode, '/', 3),
            installation_type = asset.instltype,
            communication_mode = asset.commsmode,
            installation_date = asset.instldate,
            installation_status = asset.mtrstatus,
            updated_date = CURRENT_TIMESTAMP,
            latitude = asset.latitude,
            longitude = asset.longitude,
            tariff_code = asset.trffctgry,
            nop = asset.nop,
            santioned_load = asset.snctndload,
			meter_role_id = asset.meter_role_id,
			uan = asset.uan,
			ofclhrchy=asset.ofclhrchy,
			nethrchy=asset.nethrchy,
            consumer_no = CASE
                WHEN asset.instltype ILIKE '%feeder%' THEN split_part(asset.nwdvccode,'/',2)
                WHEN asset.instltype ILIKE '%dt%' THEN split_part(asset.nwdvccode,'/',3)
                ELSE asset.consumno
            END
        FROM (
            SELECT
                m.mtrno,
                m.mtrstatus,
                mi.nwdvccode,
                mi.instltype,
                m.commsmode,
                mi.instldate,
                h.l1, h.l2, h.l3, h.l4,
                mi.trffctgry,
                mi.nop,
                mi.consumno,
                lower(m.mtrngmode) AS mtrngmode,
                lower(m.pymntmode) AS pymntmode,
                mi.latitude,
                mi.longitude,
                mi.snctndload,
				mi.meter_role_id, mi.uan,mi.ofclhrchy,mi.nethrchy
            FROM asm.meter m
            JOIN asm.meterinstallation mi ON m.mtrno = mi.mtrno
            JOIN asm.hierarchy h ON h.id = mi.ofclhrchy
            WHERE mi.updated_at>v_last_run_at
        ) asset
        WHERE asset.mtrno = mm.meter_id;

        COMMIT;  

		 /*
        Update sync status table
    */
    UPDATE asm.crawler_sync_jobs
    SET
        last_run_at = v_now,
        next_run_at = v_now + (schedule_interval_minutes * interval '1 minute')
    WHERE function_name = 'bulk_update_mi_sync_mdm';
	
	 RAISE NOTICE 'Job timestamps updated ... %', now();

    COMMIT;

END;
$BODY$;