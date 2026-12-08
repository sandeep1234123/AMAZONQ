CREATE OR REPLACE PROCEDURE asm.update_office_hierarchy_master_meter_sync_mdm(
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
    WHERE function_name = 'update_office_hierarchy_master_meter_sync_mdm';
 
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
            official_hierarchy = CONCAT(replace(hrr.l1,'/','-'),'/',replace(hrr.l2,'/','-'),'/',replace(hrr.l3,'/','-'),'/',replace(hrr.l4,'/','-'),'/'),
			official_hierarchy_name=CONCAT(replace(hrr.l1_name,'/','-'),'/',replace(hrr.l2_name,'/','-'),'/',replace(hrr.l3_name,'/','-'),'/',replace(hrr.l4_name,'/','-'),'/'),
            updated_date = CURRENT_TIMESTAMP
        FROM (
            select hr.id,hr.l1,hr.l2,hr.l3,hr.l4,hr.l1_name, hr.l2_name,hr.l3_name,hr.l4_name
            FROM asm.hierarchy hr
            WHERE hr.updated_at>v_last_run_at
        ) hrr
        WHERE mm.ofclhrchy = hrr.id;
 
        COMMIT;  
 
		 /*
        Update sync status table
    */
    UPDATE asm.crawler_sync_jobs
    SET
        last_run_at = v_now,
        next_run_at = v_now + (schedule_interval_minutes * interval '1 minute')
    WHERE function_name = 'update_office_hierarchy_master_meter_sync_mdm';
	 RAISE NOTICE 'Job timestamps updated ... %', now();
 
    COMMIT;
 
END;
$BODY$;
 