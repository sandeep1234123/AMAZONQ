-- Genus Pulse indexes (standalone, intentionally outside an explicit transaction).
-- Run after database/01_schema_and_functions.sql.
-- PostgreSQL does not allow CREATE INDEX CONCURRENTLY inside a transaction block.
-- When executing this file, do not wrap it in BEGIN/COMMIT or a migration transaction.

CREATE INDEX IF NOT EXISTS idx_mi_meter_no
    ON assetpulse.meter_installation (meter_no);

CREATE INDEX IF NOT EXISTS idx_mi_consumer_no
    ON assetpulse.meter_installation (consumer_no);

CREATE INDEX IF NOT EXISTS idx_mi_lifecycle
    ON assetpulse.meter_installation (lifecycle_stage);

CREATE INDEX IF NOT EXISTS idx_mi_sync_status
    ON assetpulse.meter_installation (overall_sync_status);

CREATE INDEX IF NOT EXISTS idx_mi_installed_on
    ON assetpulse.meter_installation (installed_on);

CREATE INDEX IF NOT EXISTS idx_cl_mi_id
    ON assetpulse.communication_log (meter_installation_id);

CREATE INDEX IF NOT EXISTS idx_cl_status
    ON assetpulse.communication_log (status);

CREATE INDEX IF NOT EXISTS idx_rl_mi_id
    ON assetpulse.retry_log (meter_installation_id);

CREATE INDEX IF NOT EXISTS ix_nsc_wfm_resync_audit_applicationid_requested_on
    ON assetpulse.nsc_wfm_resync_audit (applicationid, requested_on DESC);

CREATE INDEX IF NOT EXISTS ix_nsc_ubs_audit_request
    ON assetpulse.nsc_ubs_repush_audit (request_id);

CREATE INDEX IF NOT EXISTS ix_nsc_ubs_audit_meter
    ON assetpulse.nsc_ubs_repush_audit (mtrno, requested_on DESC);

CREATE INDEX IF NOT EXISTS ix_nsc_ubs_audit_consumer
    ON assetpulse.nsc_ubs_repush_audit (consumno, requested_on DESC);

CREATE INDEX IF NOT EXISTS ix_meter_inventory_audit_request
    ON assetpulse.meter_inventory_audit (request_id);

CREATE INDEX IF NOT EXISTS ix_meter_inventory_audit_meter
    ON assetpulse.meter_inventory_audit (meter_no, requested_on DESC);

CREATE INDEX IF NOT EXISTS ix_audit_missing_data_cp_consumer_occurred
    ON assetpulse.audit_missing_data_CP (consumer_number, occurred_on DESC);

CREATE INDEX IF NOT EXISTS ix_audit_event_occurred_at
    ON assetpulse.audit_event (occurred_at_utc DESC, id DESC);

CREATE INDEX IF NOT EXISTS ix_audit_event_correlation_id
    ON assetpulse.audit_event (correlation_id)
    WHERE correlation_id IS NOT NULL;

CREATE INDEX IF NOT EXISTS ix_audit_event_user
    ON assetpulse.audit_event (user_id, occurred_at_utc DESC)
    WHERE user_id IS NOT NULL;

CREATE INDEX IF NOT EXISTS ix_audit_event_module
    ON assetpulse.audit_event (module_name, occurred_at_utc DESC);

CREATE INDEX IF NOT EXISTS ix_bulk_update_batch_uploaded_at
    ON assetpulse.bulk_update_batch (uploaded_at_utc DESC, batch_id);

CREATE INDEX IF NOT EXISTS ix_bulk_update_batch_status
    ON assetpulse.bulk_update_batch (status, uploaded_at_utc DESC);

CREATE INDEX IF NOT EXISTS ix_bulk_update_row_profile_status
    ON assetpulse.bulk_update_row (batch_id, profile_id, validation_status, row_number);

CREATE INDEX IF NOT EXISTS ix_bulk_update_audit_profile_date
    ON assetpulse.bulk_update_audit (profile_id, process_date DESC, id DESC);

CREATE INDEX IF NOT EXISTS ix_bulk_update_audit_batch_status
    ON assetpulse.bulk_update_audit (batch_id, status, row_number);

CREATE INDEX IF NOT EXISTS ix_bulk_update_change_rollback
    ON assetpulse.bulk_update_change (batch_id, profile_id, change_status, id);

CREATE INDEX CONCURRENTLY IF NOT EXISTS ix_meterinstallation_report_consumer_install_type
    ON public.meterinstallation ((LOWER(BTRIM(consumno::text))), (instltype::text))
    WHERE consumno IS NOT NULL
      AND BTRIM(consumno::text) <> '';

CREATE INDEX CONCURRENTLY IF NOT EXISTS ix_meterinstallation_consumer_meter_normalized
    ON public.meterinstallation
       ((LOWER(BTRIM(consumno::text))), (LOWER(BTRIM(mtrno::text))))
    WHERE consumno IS NOT NULL
      AND BTRIM(consumno::text) <> ''
      AND mtrno IS NOT NULL
      AND BTRIM(mtrno::text) <> '';

CREATE INDEX CONCURRENTLY IF NOT EXISTS ix_initialmastersyncrj_consumer_meter_normalized
    ON public.initialmastersyncrj
       ((LOWER(BTRIM(kno::text))), (LOWER(BTRIM(meterno::text))));

CREATE INDEX CONCURRENTLY IF NOT EXISTS ix_initialmastersync_consumer_meter_normalized
    ON public.initialmastersync
       ((LOWER(BTRIM(accountid::text))), (LOWER(BTRIM(metersrno::text))));
