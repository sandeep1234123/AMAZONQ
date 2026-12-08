-- PROCEDURE: asm.update_network_hierarchy_master_meter_sync_mdm()
 
-- DROP PROCEDURE IF EXISTS asm.update_network_hierarchy_master_meter_sync_mdm();

CREATE OR REPLACE PROCEDURE asm.update_network_hierarchy_master_meter_sync_mdm(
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
    WHERE function_name = 'update_network_hierarchy_master_meter_sync_mdm';

    /*
        Skip execution if next_run_at is in future
    */
    -- IF v_next_run_at IS NOT NULL
    --    AND v_now < v_next_run_at
    -- THEN
    --     RAISE NOTICE
    --         'Skipping execution. Current Time: %, Next Run At: %',
    --         v_now,
    --         v_next_run_at;
 
    --     RETURN;
    -- END IF;
 
           UPDATE master.meters mm
        SET
            network_hierarchy = CONCAT(replace(nhh.l1,'/','-'),'/',replace(nhh.l2,'/','-'),'/',replace(nhh.l3,'/','-')),
			network_hierarchy_name=CONCAT(replace(nhh.substationname,'/','-'),'/',replace(nhh.feedername,'/','-'),'/',replace(nhh.dtname,'/','-')),
            substation_code = nhh.l1,
            feeder_code     = nhh.l2,
            dt_code         = nhh.l3  ,       
            updated_date = CURRENT_TIMESTAMP

        FROM (
            select nh.id,nh.l1,nh.l2,nh.l3,s.substationname, f.feedername, dt.dtname
            FROM asm.network_hierarchy nh

			 LEFT JOIN ( SELECT DISTINCT ON (substation.substationcode) substation.substationcode,
            substation.substationname
           FROM asm.substation
          ORDER BY substation.substationcode, substation.id DESC) s ON nh.l1::text = s.substationcode::text
     LEFT JOIN ( SELECT DISTINCT ON (feedermaster.feedercode) feedermaster.feedercode,
            feedermaster.feedername
           FROM asm.feedermaster
          ORDER BY feedermaster.feedercode, feedermaster.id DESC) f ON nh.l2::text = f.feedercode::text
     LEFT JOIN ( SELECT DISTINCT ON (dtmaster.dtcode) dtmaster.dtcode,
            dtmaster.dtname
           FROM asm.dtmaster
          ORDER BY dtmaster.dtcode, dtmaster.id DESC) dt ON nh.l3::text = dt.dtcode::text

            WHERE nh.updated_at>v_last_run_at
        ) nhh
        WHERE mm.nethrchy = nhh.id;

        COMMIT;  

		 /*
        Update sync status table
    */
    UPDATE asm.crawler_sync_jobs
    SET
        last_run_at = v_now,
        next_run_at = v_now + (schedule_interval_minutes * interval '1 minute')
    WHERE function_name = 'update_network_hierarchy_master_meter_sync_mdm';
	 RAISE NOTICE 'Job timestamps updated ... %', now();

    COMMIT;

END;
$BODY$;