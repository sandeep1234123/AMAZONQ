CREATE TABLE crawler_sync_jobs
(
    id SMALLSERIAL PRIMARY KEY,

    job_code VARCHAR(100) UNIQUE NOT NULL,
    job_name VARCHAR(200) NOT NULL,

    function_name VARCHAR(200) NOT NULL,

    operation_type_id SMALLINT NOT NULL
REFERENCES crawler_operation_types(id), 
    -- INSERT / UPDATE / DELETE / UPSERT / FULL_SYNC

    payload_template JSONB DEFAULT '{}'::jsonb,

    schedule_interval_minutes INTEGER NOT NULL DEFAULT 30,

    priority SMALLINT NOT NULL DEFAULT 1,

    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    is_running BOOLEAN NOT NULL DEFAULT FALSE,

    retry_count SMALLINT NOT NULL DEFAULT 0,
    max_retry_count SMALLINT NOT NULL DEFAULT 3,

    last_run_at TIMESTAMP NULL,
    next_run_at TIMESTAMP NULL,
    last_success_at TIMESTAMP NULL,

    last_error TEXT NULL,

    remarks VARCHAR(500) NULL,

    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW()
);




ALTER TABLE meterinstallation

ADD COLUMN is_active BOOLEAN default TRUE;
 
ALTER TABLE meterinstallation

ADD COLUMN updated_at TIMESTAMP null;
 
ALTER TABLE hierarchy

ADD COLUMN is_active BOOLEAN default TRUE;
 
ALTER TABLE hierarchy

ADD COLUMN created_at TIMESTAMP default now();
 
ALTER TABLE hierarchy

ADD COLUMN updated_at TIMESTAMP null;
 
ALTER TABLE substation

ADD COLUMN is_active BOOLEAN default TRUE;
 
ALTER TABLE substation

ADD COLUMN created_at TIMESTAMP default now();
 
ALTER TABLE substation

ADD COLUMN updated_at TIMESTAMP null;
 
ALTER TABLE feedermaster

ADD COLUMN is_active BOOLEAN default TRUE;
 
ALTER TABLE feedermaster

ADD COLUMN created_at TIMESTAMP default now();
 
ALTER TABLE feedermaster

ADD COLUMN updated_at TIMESTAMP null;
 
ALTER TABLE dtmaster

ADD COLUMN is_active BOOLEAN default TRUE;
 
ALTER TABLE dtmaster

ADD COLUMN created_at TIMESTAMP default now();
 
ALTER TABLE dtmaster

ADD COLUMN updated_at TIMESTAMP null;
 
 ALTER TABLE oldmeterdetails

ADD COLUMN updated_at TIMESTAMP null;
 

--INSERT INTO crawler_sync_jobs
--(
--    job_code,
--    job_name,
--    function_name,
--    operation_type,
--    payload_template,
--    schedule_interval_minutes,
--    priority,
--    next_run_at,
--    remarks
--)
--VALUES
--
--(
--    'ASSET_MDM_MI_UPDATE',
--    'Asset to MDM MI Sync',
--    'bulk_update_mi_sync_mdm',
--    2,
--    '{"status":"Pending"}'::jsonb,
--    30,
--    1,
--    NOW(),
--    'Sync MI status'
--),
--
--(
--    'ASSET_MDM_MI_INSERT',
--    'Asset to MDM MI Sync',
--    'bulk_insert_mi_sync_mdm',
--    1,
--    '{"batchSize":500}'::jsonb,
--    60,
--    2,
--    NOW(),
--    'Insert latest products'
--),
--
--(
--    'ASSET_MDM_MI_DELETE',
--    'Inactive Customer Cleanup',
--    'delete_inactive_mi',
--    3,
--    '{}'::jsonb,
--    1440,
--    3,
--    NOW(),
--    'Delete inactive customers'
--); 