-- PROCEDURE: asm.update_installed_miscellaneous_meters_from_asset()

-- DROP PROCEDURE IF EXISTS asm.update_installed_miscellaneous_meters_from_asset();

CREATE OR REPLACE PROCEDURE asm.update_installed_miscellaneous_meters_from_asset(
	)
LANGUAGE 'plpgsql'
AS $BODY$
DECLARE
    mi_start_id   bigint;
    mi_end_id     bigint;
    mi_batch_end  bigint;
    batch_size    bigint := 100000;
BEGIN
    RAISE NOTICE 'START >> %', now();

    SELECT MIN(id), MAX(id)
    INTO mi_start_id, mi_end_id
    FROM asm.meterinstallation;

    IF mi_start_id IS NULL THEN
        RAISE NOTICE 'No records found in meterinstallation';
        RETURN;
    END IF;

    WHILE mi_start_id <= mi_end_id LOOP

        mi_batch_end := mi_start_id + batch_size - 1;

        RAISE NOTICE 'Processing batch % to %', mi_start_id, mi_batch_end;

        UPDATE master.miscellaneous_meters mm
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
            WHERE mi.id BETWEEN mi_start_id AND mi_batch_end
        ) asset
        WHERE asset.mtrno = mm.meter_id;

        mi_start_id := mi_batch_end + 1;

        COMMIT;  

    END LOOP;

    RAISE NOTICE 'END >> %', now();
END;
$BODY$;