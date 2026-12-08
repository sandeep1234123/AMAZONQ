----------------------------------ASM-Meter_Master_Insert
 
DO $$
DECLARE
    jid integer;
    scid integer;
BEGIN
-- Creating a new job
INSERT INTO pgagent.pga_job(
    jobjclid, jobname, jobdesc, jobhostagent, jobenabled
) VALUES (
    1::integer, 'ASM-Meter_Master_Insert'::text, ''::text, ''::text, true
) RETURNING jobid INTO jid;

-- Steps
-- Inserting a step (jobid: NULL)
INSERT INTO pgagent.pga_jobstep (
    jstjobid, jstname, jstenabled, jstkind,
    jstconnstr, jstdbname, jstonerror,
    jstcode, jstdesc
) VALUES (
    jid, '1. Push Net Hierarchy'::text, true, 's'::character(1),
    ''::text, 'assetmanagement'::name, 'f'::character(1),
    'select public.patch_nethrchy_meterinstallation();'::text, ''::text
) ;-- Inserting a step (jobid: NULL)
INSERT INTO pgagent.pga_jobstep (
    jstjobid, jstname, jstenabled, jstkind,
    jstconnstr, jstdbname, jstonerror,
    jstcode, jstdesc
) VALUES (
    jid, '2. Meter master insert'::text, true, 's'::character(1),
    ''::text, 'mdm_app_db'::name, 'f'::character(1),
    'call asm.bulk_insert_mi_sync_mdm();'::text, ''::text
) ;-- Inserting a step (jobid: NULL)
INSERT INTO pgagent.pga_jobstep (
    jstjobid, jstname, jstenabled, jstkind,
    jstconnstr, jstdbname, jstonerror,
    jstcode, jstdesc
) VALUES (
    jid, '3. Meter Master Delete'::text, true, 's'::character(1),
    ''::text, 'mdm_app_db'::name, 'f'::character(1),
    'call asm.bulk_delete_mi_sync_mdm();'::text, ''::text
) ;

-- Schedules
-- Inserting a schedule
INSERT INTO pgagent.pga_schedule(
    jscjobid, jscname, jscdesc, jscenabled,
    jscstart, jscend,    jscminutes, jschours, jscweekdays, jscmonthdays, jscmonths
) VALUES (
    jid, 'master_meter_insert_job'::text, ''::text, true,
    '2026-06-01 00:00:00+05:30'::timestamp with time zone, '2050-06-01 00:00:00+05:30'::timestamp with time zone,
    -- Minutes
    '{t,f,f,f,f,t,f,f,f,f,t,f,f,f,f,t,f,f,f,f,t,f,f,f,f,t,f,f,f,f,t,f,f,f,f,t,f,f,f,f,t,f,f,f,f,t,f,f,f,f,t,f,f,f,f,t,f,f,f,f}'::bool[]::boolean[],
    -- Hours
    '{t,t,t,t,t,t,t,t,t,t,t,t,t,t,t,t,t,t,t,t,t,t,t,t}'::bool[]::boolean[],
    -- Week days
    '{t,t,t,t,t,t,t}'::bool[]::boolean[],
    -- Month days
    '{f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f}'::bool[]::boolean[],
    -- Months
    '{f,f,f,f,f,f,f,f,f,f,f,f}'::bool[]::boolean[]
) RETURNING jscid INTO scid;
END
$$; 


----------------------------------ASM-Meter_Master_update_Refersh_views


DO $$

DECLARE

    jid integer;

    scid integer;

BEGIN

-- Creating a new job

INSERT INTO pgagent.pga_job(

    jobjclid, jobname, jobdesc, jobhostagent, jobenabled

) VALUES (

    1::integer, 'ASM-Meter_Master_update_Refersh_views'::text, ''::text, ''::text, true

) RETURNING jobid INTO jid;
 
-- Steps

-- Inserting a step (jobid: NULL)

INSERT INTO pgagent.pga_jobstep (

    jstjobid, jstname, jstenabled, jstkind,

    jstconnstr, jstdbname, jstonerror,

    jstcode, jstdesc

) VALUES (

    jid, '1. Substation Master'::text, true, 's'::character(1),

    ''::text, 'mdm_app_db'::name, 'f'::character(1),

    'Refresh materialized view master.view_substation_master with data;'::text, ''::text

) ;-- Inserting a step (jobid: NULL)

INSERT INTO pgagent.pga_jobstep (

    jstjobid, jstname, jstenabled, jstkind,

    jstconnstr, jstdbname, jstonerror,

    jstcode, jstdesc

) VALUES (

    jid, '2. Feeder Master'::text, true, 's'::character(1),

    ''::text, 'mdm_app_db'::name, 'f'::character(1),

    'Refresh materialized view master.view_feeder_master with data;'::text, ''::text

) ;-- Inserting a step (jobid: NULL)

INSERT INTO pgagent.pga_jobstep (

    jstjobid, jstname, jstenabled, jstkind,

    jstconnstr, jstdbname, jstonerror,

    jstcode, jstdesc

) VALUES (

    jid, '3. DT Master'::text, true, 's'::character(1),

    ''::text, 'mdm_app_db'::name, 'f'::character(1),

    'Refresh materialized view master.view_dt_master with data;'::text, ''::text

) ;-- Inserting a step (jobid: NULL)

INSERT INTO pgagent.pga_jobstep (

    jstjobid, jstname, jstenabled, jstkind,

    jstconnstr, jstdbname, jstonerror,

    jstcode, jstdesc

) VALUES (

    jid, '4. Meter Update Sync'::text, true, 's'::character(1),

    ''::text, 'mdm_app_db'::name, 'f'::character(1),

    'call asm.bulk_update_master_meters_mdm_sync_new();'::text, ''::text

) ;-- Inserting a step (jobid: NULL)

INSERT INTO pgagent.pga_jobstep (

    jstjobid, jstname, jstenabled, jstkind,

    jstconnstr, jstdbname, jstonerror,

    jstcode, jstdesc

) VALUES (

    jid, '5. Miscellaneous Meter Update Sync'::text, true, 's'::character(1),

    ''::text, 'mdm_app_db'::name, 'f'::character(1),

    'call asm.bulk_update_miscellaneous_meter_mdm_sync_new();'::text, ''::text

) ;-- Inserting a step (jobid: NULL)

INSERT INTO pgagent.pga_jobstep (

    jstjobid, jstname, jstenabled, jstkind,

    jstconnstr, jstdbname, jstonerror,

    jstcode, jstdesc

) VALUES (

    jid, '6.Consumer Sync'::text, true, 's'::character(1),

    ''::text, 'mdm_app_db'::name, 'f'::character(1),

    'call master.sync_consumer_meters();'::text, ''::text

) ;-- Inserting a step (jobid: NULL)

INSERT INTO pgagent.pga_jobstep (

    jstjobid, jstname, jstenabled, jstkind,

    jstconnstr, jstdbname, jstonerror,

    jstcode, jstdesc

) VALUES (

    jid, 'Update Net Hierarchy'::text, true, 's'::character(1),

    ''::text, 'mdm_app_db'::name, 'f'::character(1),

    'call asm.update_network_hierarchy_master_meter_sync_mdm();'::text, ''::text

) ;-- Inserting a step (jobid: NULL)

INSERT INTO pgagent.pga_jobstep (

    jstjobid, jstname, jstenabled, jstkind,

    jstconnstr, jstdbname, jstonerror,

    jstcode, jstdesc

) VALUES (

    jid, 'Update Official Hierarchy'::text, true, 's'::character(1),

    ''::text, 'mdm_app_db'::name, 'f'::character(1),

    'call asm.update_office_hierarchy_master_meter_sync_mdm();'::text, ''::text

) ;
 
-- Schedules

-- Inserting a schedule

INSERT INTO pgagent.pga_schedule(

    jscjobid, jscname, jscdesc, jscenabled,

    jscstart, jscend,    jscminutes, jschours, jscweekdays, jscmonthdays, jscmonths

) VALUES (

    jid, 'Master_meter_update_refresh_views'::text, ''::text, true,

    '2026-06-01 00:00:00+05:30'::timestamp with time zone, '2050-06-01 00:00:00+05:30'::timestamp with time zone,

    -- Minutes

    '{f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,t,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f}'::bool[]::boolean[],

    -- Hours

    '{f,f,f,f,f,f,t,f,t,f,t,f,t,f,t,f,t,f,t,f,t,f,t,f}'::bool[]::boolean[],

    -- Week days

    '{t,t,t,t,t,t,t}'::bool[]::boolean[],

    -- Month days

    '{f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f,f}'::bool[]::boolean[],

    -- Months

    '{f,f,f,f,f,f,f,f,f,f,f,f}'::bool[]::boolean[]

) RETURNING jscid INTO scid;

END

$$;
 