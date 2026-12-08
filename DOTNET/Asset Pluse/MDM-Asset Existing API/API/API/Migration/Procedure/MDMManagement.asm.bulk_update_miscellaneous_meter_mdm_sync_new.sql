-- PROCEDURE: asm.bulk_update_miscellaneous_meter_mdm_sync_new()

-- DROP PROCEDURE IF EXISTS asm.bulk_update_miscellaneous_meter_mdm_sync_new();

 
CREATE OR REPLACE PROCEDURE asm.bulk_update_miscellaneous_meter_mdm_sync_new(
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
    WHERE function_name = 'bulk_update_miscellaneous_meter_mdm_sync_new';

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

        UPDATE master.miscellaneous_meters mm
			SET
			    phase_type = asset.phase_type,
			   --meter_type = asset.meter_type,
			    --config_id = asset.config_id,
			    --is_active = asset.is_active,
			   -- meter_category = asset.meter_category,
			
			    official_hierarchy = asset.official_hierarchy,
			    network_hierarchy = asset.network_hierarchy,
			
			    substation_code = asset.substation_code,
			    feeder_code = asset.feeder_code,
			    dt_code = asset.dt_code,
			
			    installation_type = asset.installation_type,
			    --communication_mode = asset.communication_mode, "to be asked from PE"
			    installation_date = asset.installation_date,
			    --installation_status = asset.installation_status,
			
			    --metering_mode = asset.metering_mode, "to be asked from PE"
			    --payment_mode = asset.payment_mode,
			    --relay_status = asset.relay_status,
			
			    official_hierarchy_name = asset.official_hierarchy_name,
			    network_hierarchy_name = asset.network_hierarchy_name,
			
			    --metering_mode_date = CURRENT_TIMESTAMP,
			    --payment_mode_date = CURRENT_TIMESTAMP,
			    --relay_status_date = CURRENT_TIMESTAMP,
			
			    santioned_load = asset.santioned_load,
			    consumer_no = asset.consumer_no,
			    consumer_name = asset.consumer_name,
			
			    asset_install_date = asset.asset_install_date,
			    tariff_code = asset.tariff_code,
			    nop = asset.nop,
			    mf = asset.mf,
			
			    latitude = asset.latitude,
			    longitude = asset.longitude,
			
			    capacity = asset.capacity,
			
			    meter_role_id = asset.meter_role_id,
			    uan = asset.uan,
			    ofclhrchy = asset.ofclhrchy,
			    nethrchy = asset.nethrchy,
			    --current_rating 
			    --santioned_load_unit 
			    --provision_date
			    --capacity_unit
			    --action_date
			    updated_date = now()
			
			FROM (
			
			 with installed_meters AS (
			        SELECT
			            m.mtrno,mi.consumno,mi.consumername,m.mtrstatus,m.phase,m.mfrname,m.fwver,
			            m.mtrconst,m.vltgrtg,m.nicfwver,CONCAT(
			                replace(nh.l1,'/','-'), '/',
			                replace(nh.l2,'/','-'), '/',
			                replace(nh.l3,'/','-')
			            ) AS nwdvccode,
			            m.nichwver,mi.instltype,mi.instldate,m.simid,
						CONCAT(replace(h.l1,'/','-'), '/',
			                replace(h.l2,'/','-'), '/',
			                replace(h.l3,'/','-'), '/',
			                replace(h.l4,'/','-'), '/'
			            ) AS officialhierarchy,
			            CONCAT(replace(h.l1_name,'/','-'), '/',
			                replace(h.l2_name,'/','-'), '/',
			                replace(h.l3_name,'/','-'), '/',
			                replace(h.l4_name,'/','-'), '/'
			            ) AS officialhierarchyname,
			
			            lower(mi.meteringmode) AS mtrngmode,m.prdctnyr,m.prdctnmnth,m.currrtgmin,m.currrtgmax,
			            m.commsmode,mi.isprepaid,mi.snctndload AS santionedload,mi.createddate,mi.trffctgry AS tariffcode,
			            mi.nop,mi.mf,nh.l1 AS substationcode,nh.l2 AS feedercode,nh.l3 AS dtcode,mi.latitude,
			            mi.longitude, mi.meter_role_id, mi.uan,mi.ofclhrchy,mi.nethrchy
			
			        FROM asm.meter m
			        JOIN asm.meterinstallation mi
			            ON m.mtrno = mi.mtrno
			        JOIN asm.hierarchy h
			            ON h.id = mi.ofclhrchy
					JOIN asm.network_hierarchy nh
			            ON nh.id = mi.nethrchy
			
			        WHERE mi.updated_at > v_last_run_at - INTERVAL '1 MINUTE'
			     )
			    SELECT
			        i.mtrno AS meter_id,
			        CASE
			            WHEN i.phase ILIKE '%1%' THEN '1 Phase'
			            ELSE '3 Phase'
			        END AS phase_type,
			        CASE
			            WHEN i.phase ILIKE '%1%' THEN 6
			            ELSE 7
			        END AS meter_type,
			        --3 AS config_id,
			        --FALSE AS is_active,
			        CASE
			            WHEN i.phase ILIKE '%1%' THEN 'D1'
			            ELSE 'D2'
			        END AS meter_category,
			        i.officialhierarchy AS official_hierarchy,
			        i.nwdvccode AS network_hierarchy,
					
			        i.substationcode AS substation_code,
			        i.feedercode AS feeder_code,
			        i.dtcode AS dt_code,
			
			        i.instltype AS installation_type,
			
			        CASE
			            WHEN COALESCE(i.commsmode,'') ILIKE '%rf%'
			            THEN 'rf'
			            ELSE 'cellular'
			        END AS communication_mode,
			
			        i.instldate AS installation_date,
			
			        --'Installed' AS installation_status,
			
			        CASE
			            WHEN COALESCE(i.mtrngmode,'') ILIKE '%n%'
			            THEN 'net metering'
			            ELSE 'forwarded'
			        END AS metering_mode,
			
			        CASE
			            WHEN i.isprepaid
			            THEN 'prepaid'
			            ELSE 'postpaid'
			        END AS payment_mode,
			
			        --'connect' AS relay_status,
			
			        i.officialhierarchyname AS official_hierarchy_name,
			
			        CONCAT(
			            REPLACE(COALESCE(s.substationname,s.substationcode),'/','-'),
			            '/',
			            REPLACE(COALESCE(f.feedername,f.feedercode),'/','-'),
			            '/',
			            REPLACE(COALESCE(dt.dtname,dt.dtcode),'/','-'),
			            '/'
			        ) AS network_hierarchy_name,
			
			        i.santionedload AS santioned_load,
			
			        CASE
			            WHEN i.instltype ILIKE '%feeder%'
			                THEN split_part(i.nwdvccode,'/',2)
			            WHEN i.instltype ILIKE '%dt%'
			                THEN split_part(i.nwdvccode,'/',3)
			            ELSE i.consumno
			        END AS consumer_no,
			
			        i.consumername AS consumer_name,
			
			        i.createddate AS asset_install_date,
			        i.tariffcode AS tariff_code,
			        i.nop,
			        i.mf,
			
			        i.latitude,
			        i.longitude,
			
			        CASE
			            WHEN i.instltype ILIKE '%feeder%'
			                THEN f.feedercapacity::numeric
			            WHEN i.instltype ILIKE '%dt%'
			                THEN dt.dtcapacity::numeric
			            ELSE i.santionedload::numeric
			        END AS capacity,
			
			        i.meter_role_id,
			        i.uan,
			        i.ofclhrchy,
			        i.nethrchy
			
			    FROM installed_meters i
			    LEFT JOIN master.view_substation_master s
			        ON s.substationcode = i.substationcode
			    LEFT JOIN master.view_feeder_master f
			        ON f.feedercode = i.feedercode
			    LEFT JOIN master.view_dt_master dt
			        ON dt.dtcode = i.dtcode
			) asset
			WHERE mm.meter_id = asset.meter_id;

        COMMIT;  

		 /*
        Update sync status table
    */
    UPDATE asm.crawler_sync_jobs
    SET
        last_run_at = v_now,
        next_run_at = v_now + (schedule_interval_minutes * interval '1 minute')
    WHERE function_name = 'bulk_update_miscellaneous_meter_mdm_sync_new';
	
	 RAISE NOTICE 'Job timestamps updated ... %', now();

    COMMIT;

END;
$BODY$;