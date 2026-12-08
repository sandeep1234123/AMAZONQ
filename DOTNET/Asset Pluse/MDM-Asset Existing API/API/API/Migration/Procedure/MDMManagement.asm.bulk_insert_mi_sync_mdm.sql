-- PROCEDURE: asm.bulk_insert_mi_sync_mdm()

-- DROP PROCEDURE IF EXISTS asm.bulk_insert_mi_sync_mdm();

CREATE OR REPLACE PROCEDURE asm.bulk_insert_mi_sync_mdm(
	)
LANGUAGE 'plpgsql'
AS $BODY$
DECLARE
    v_last_run_at TIMESTAMP;
    v_next_run_at TIMESTAMP;
    v_now TIMESTAMP := now();
	 v_hierarchy_name text;

BEGIN

SELECT lower(name)
INTO v_hierarchy_name
FROM asm.hierarchydefinition
LIMIT 1;

    SELECT
        COALESCE(last_run_at, now() - interval '2 days'),
        next_run_at
    INTO
        v_last_run_at,
        v_next_run_at
    FROM asm.crawler_sync_jobs
    WHERE function_name = 'bulk_insert_mi_sync_mdm';

    
    -- IF v_next_run_at IS NOT NULL
    --    AND v_now < v_next_run_at
    -- THEN
    --     RAISE NOTICE
    --         'Skipping execution. Current Time: %, Next Run At: %',
    --         v_now,
    --         v_next_run_at;

    --     RETURN;
    -- END IF;
   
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
            mi.longitude, coalesce(mi.meter_role_id,1) as meter_role_id, mi.uan,mi.ofclhrchy,mi.nethrchy

        FROM asm.meter m
        JOIN asm.meterinstallation mi
            ON m.mtrno = mi.mtrno
        JOIN asm.hierarchy h
            ON h.id = mi.ofclhrchy
		JOIN asm.network_hierarchy nh
            ON nh.id = mi.nethrchy

        WHERE mi.createddate > v_last_run_at - INTERVAL '1 MINUTE'
     ),
	 
installed_meters_all as (
SELECT
       mtrno
		, case when phase ilike '%1%' then '1 Phase' ELSE '3 Phase' END as phase_type
		, case when phase ilike '%1%' then 6 ELSE 7 END as meter_type
		,3,false, case when phase ilike '%1%' then 'D1' ELSE 'D2' END  as meter_category
		, now(),'A'
		, officialhierarchy as official_hierarchy
		, nwdvccode as network_hierarchy
	 , i.substationcode as substation_code
	 , i.feedercode as feeder_code
	 , i.dtcode as dt_code
	 , instltype as installation_type
	 , case when coalesce(commsmode,'') ilike '%rf%' then 'rf' else 'cellular' end as communication_mode
	 , instldate as installation_date
	 , 'Installed' as installation_status
	  , case 
		when (coalesce(mtrngmode,'') ILIKE '%n%')  
		then 'net metering'  else 'forwarded'
	end as metering_mode
	,case
		when (isprepaid = true) 
		then 'prepaid' else 'postpaid'
	end as payment_mode
	, 'connect' as relay_status
	, officialhierarchyname as  official_hierarchy_name
	, CONCAT(Replace(Coalesce(s.substationname,s.substationcode),'/','-')
			 , '/'
			, Replace(Coalesce(f.feedername,f.feedercode),'/','-')
			, '/'
			,  Replace(Coalesce(dt.dtname,dt.dtcode),'/','-')
			, '/') as network_hierarchy_name
	, now() as metering_mode_date
	, now() as payment_mode_date
	, now() as relay_status_date
	, santionedload as santioned_load
	,  case when i.instltype ilike '%feeder%' then  SPLIT_PART(nwdvccode::text, '/'::text, 2)
		 when i.instltype ilike '%dt%' then SPLIT_PART(nwdvccode::text, '/'::text, 3)
		 else consumno end as consumer_no
	, consumername as consumer_name
	, createddate as asset_install_date,tariffcode as tariff_code
	, nop, mf, i.latitude,i.longitude
	, case when i.instltype ilike '%feeder%' then f.feedercapacity::numeric 
			when i.instltype ilike '%dt%' then dt.dtcapacity::numeric
			else i.santionedload::numeric end as capacity,i.meter_role_id, i.uan,i.ofclhrchy,i.nethrchy
    FROM installed_meters i
    LEFT JOIN master.view_substation_master s
        ON s.substationcode = i.substationcode
    LEFT JOIN master.view_feeder_master f
        ON f.feedercode = i.feedercode
    LEFT JOIN master.view_dt_master dt
        ON dt.dtcode = i.dtcode 
		),
        meter_modes_add as (INSERT INTO master.meter_modes(
            meter_id,
            metering_mode,
            metering_mode_date,
            operating_mode,
            operating_mode_date,
            relay_mode,
            relay_mode_date,
            updated_date
        )
        SELECT
            mtrno AS meter_id,

            CASE
                WHEN coalesce(mtrngmode,'') ILIKE '%n%'
                THEN 'net metering'
                ELSE 'forwarded'
            END,

            instldate,

            CASE
                WHEN isprepaid = true
                THEN 'prepaid'
                ELSE 'postpaid'
            END,

            instldate,

            'connected',
            instldate,
            now()

        FROM installed_meters

        ON CONFLICT (meter_id)
        DO NOTHING
		),
    

    master_meters_add as ( INSERT INTO master.meters(
        meter_id, phase_type, meter_type, config_id, is_active, meter_category
	, created_date, client_id
	, official_hierarchy, network_hierarchy, substation_code
	, feeder_code, dt_code, installation_type, communication_mode
	, installation_date, installation_status, metering_mode
	, payment_mode
	, relay_status, official_hierarchy_name
	, network_hierarchy_name, metering_mode_date, payment_mode_date
	, relay_status_date, santioned_load, consumer_no, consumer_name
	, asset_install_date, tariff_code, nop, mf, latitude,longitude,capacity,meter_role_id, uan,ofclhrchy,nethrchy
    )
    SELECT
       *
    FROM installed_meters_all i
WHERE NOT (
       ((v_hierarchy_name ilike '%puvvnl%' or v_hierarchy_name ilike '%kesco%' or v_hierarchy_name ilike '%dvvnl%') AND i.meter_role_id = 8)
    OR ((v_hierarchy_name ilike '%jdvvnl%' or v_hierarchy_name ilike '%avvnl%' or v_hierarchy_name ilike '%jvvnl%')  AND i.meter_role_id = 2)
)
    ON CONFLICT (meter_id)
    DO NOTHING
	)

	 INSERT INTO master.miscellaneous_meters(
        meter_id, phase_type, meter_type, config_id, is_active, meter_category
	, created_date, client_id
	, official_hierarchy, network_hierarchy, substation_code
	, feeder_code, dt_code, installation_type, communication_mode
	, installation_date, installation_status, metering_mode
	, payment_mode
	, relay_status, official_hierarchy_name
	, network_hierarchy_name, metering_mode_date, payment_mode_date
	, relay_status_date, santioned_load, consumer_no, consumer_name
	, asset_install_date, tariff_code, nop, mf, latitude,longitude,capacity,meter_role_id, uan,ofclhrchy,nethrchy
    )
	
   
   SELECT
       *
    FROM installed_meters_all i
WHERE (
	((v_hierarchy_name ilike '%puvvnl%' or v_hierarchy_name ilike '%kesco%' or v_hierarchy_name ilike '%dvvnl%') AND i.meter_role_id = 8)
    OR ((v_hierarchy_name ilike '%jdvvnl%' or v_hierarchy_name ilike '%avvnl%' or v_hierarchy_name ilike '%jvvnl%')  AND i.meter_role_id = 2)
	)
    ON CONFLICT (meter_id)
    DO NOTHING;

    COMMIT;

    RAISE NOTICE 'Install Sync End ... %', now();

    /*
        Update sync status table
    */
    UPDATE asm.crawler_sync_jobs
    SET
        last_run_at = v_now,
        next_run_at = v_now + (schedule_interval_minutes * interval '1 minute')
    WHERE function_name = 'bulk_insert_mi_sync_mdm';

    COMMIT;

    RAISE NOTICE 'Job timestamps updated ... %', now();

    /*
        Update from nameplates
    */
    RAISE NOTICE 'Update Sync Start ... %', now();

    UPDATE master.meters AS me
    SET
        is_active = true,
        updated_date = now(),
        client_id = concat(me.client_id,'N'),
        meter_type = cnm.meter_type,
        meter_category = cnm.meter_category
    FROM profile.current_nameplates AS cnm
    WHERE me.meter_id = cnm.meter_id
      AND me.is_active = false;

    COMMIT;

    RAISE NOTICE 'Update Sync End ... %', now();

END;
$BODY$;