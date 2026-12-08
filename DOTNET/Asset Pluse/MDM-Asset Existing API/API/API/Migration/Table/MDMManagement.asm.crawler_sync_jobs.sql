CREATE TABLE asm.crawler_sync_jobs
(
    id SMALLSERIAL PRIMARY KEY,

    job_code VARCHAR(100) UNIQUE NOT NULL,
    job_name VARCHAR(200) NOT NULL,

    function_name VARCHAR(200) NOT NULL,

    operation_type_id SMALLINT NOT NULL
REFERENCES asm.crawler_operation_types(id), 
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
INSERT INTO asm.crawler_sync_jobs (
    id, job_code, job_name, function_name, operation_type_id,
    payload_template, schedule_interval_minutes, priority,
    is_active, is_running, retry_count, max_retry_count,
    last_run_at, next_run_at, last_success_at, last_error,
    remarks, created_at, updated_at
)
VALUES
(
    1,
    'ASSET_MDM_MI_Insert',
    'Asset to MDM MI Sync',
    'bulk_insert_mi_sync_mdm',
    1,
    '{}'::jsonb,
    30,
    1,
    true,
    true,
    0,
    3,
    '2026-06-03 05:00:05.255321',
    '2026-06-03 05:30:05.255321',
    NULL,
    NULL,
    'Insert latest record',
    '2026-05-22 12:09:21.859603',
    '2026-05-22 12:09:21.859603'
),
(
    2,
    'ASSET_MDM_MI_Update',
    'Asset to MDM MI Sync',
    'bulk_update_master_meters_mdm_sync_new',
    2,
    '{}'::jsonb,
    30,
    1,
    true,
    true,
    0,
    3,
    '2026-06-02 12:22:37.655821',
    '2026-06-02 12:52:37.655821',
    NULL,
    NULL,
    'Update latest record',
    '2026-05-22 12:09:21.859603',
    '2026-05-22 12:09:21.859603'
),
(
    3,
    'ASSET_MDM_MI_Miscellaneous_Meter_Update',
    'Asset to MDM Meter Miscellaneous Update Sync',
    'bulk_update_miscellaneous_meter_mdm_sync_new',
    2,
    '{}'::jsonb,
    30,
    1,
    true,
    true,
    0,
    3,
    '2026-05-27 05:00:01.385897',
    '2026-05-27 05:30:01.385897',
    NULL,
    NULL,
    'Update latest record',
    '2026-05-22 12:09:21.859603',
    '2026-05-22 12:09:21.859603'
),
(
    4,
    'ASSET_MDM_MI_Delete',
    'Asset to MDM Meter Delete Sync',
    'bulk_delete_mi_sync_mdm',
    3,
    '{}'::jsonb,
    30,
    1,
    true,
    true,
    0,
    3,
    '2026-05-27 05:00:01.385897',
    '2026-05-27 05:30:01.385897',
    NULL,
    NULL,
    'Delete record',
    '2026-05-22 12:09:21.859603',
    '2026-05-22 12:09:21.859603'
),
(
    5,
    'ASSET_Network_Hierarchy_Update',
    'Asset to MDM Network Hierarchy Update Sync',
    'update_network_hierarchy_master_meter_sync_mdm',
    2,
    '{}'::jsonb,
    30,
    1,
    true,
    true,
    0,
    3,
    '2026-06-02 12:49:22.487562',
    '2026-06-02 13:19:22.487562',
    NULL,
    NULL,
    'Update network hierarchy record',
    '2026-05-22 12:09:21.859603',
    '2026-05-22 12:09:21.859603'
),
(
    6,
    'ASSET_Official_Hierarchy_Update',
    'Asset to MDM Official Hierarchy Update Sync',
    'update_office_hierarchy_master_meter_sync_mdm',
    2,
    '{}'::jsonb,
    30,
    1,
    true,
    true,
    0,
    3,
    '2026-06-02 15:25:43.613886',
    '2026-06-02 15:55:43.613886',
    NULL,
    NULL,
    'Update official hierarchy record',
    '2026-05-22 12:09:21.859603',
    '2026-05-22 12:09:21.859603'
); 
 

 