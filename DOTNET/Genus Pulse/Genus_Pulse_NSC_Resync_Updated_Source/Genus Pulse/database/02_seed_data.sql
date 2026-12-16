-- Genus Pulse static reference data (roles and permissions only).
-- Run after database/01_schema_and_functions.sql.
-- User accounts/passwords are intentionally not inserted here.

BEGIN;

INSERT INTO assetpulse.roles (role_name, description, is_active, is_system, created_date)
VALUES
    ('Administrator', 'Full read and write access', TRUE, TRUE, NOW()),
    ('Viewer', 'Read-only access', TRUE, FALSE, NOW())
ON CONFLICT (role_name) DO UPDATE
SET is_system = EXCLUDED.is_system;

INSERT INTO assetpulse.permissions (key, menu_key, label, description)
VALUES
    ('dashboard:read', 'dashboard', 'Read', 'View dashboard'),
    ('metertracker:read', 'metertracker', 'Read', 'View meter number tracker'),
    ('metertracker:export', 'metertracker', 'Export', 'Export meter tracker data'),
    ('metertracker:execute', 'metertracker', 'Execute', 'Retry meter installation synchronization'),
    ('consumersearch:read', 'metertracker', 'Consumer Search', 'Search consumers in tracker'),
    ('users:read', 'users', 'Read', 'View users'),
    ('users:create', 'users', 'Create', 'Create users'),
    ('users:update', 'users', 'Update', 'Update users'),
    ('users:deactivate', 'users', 'Deactivate', 'Deactivate users'),
    ('roles:read', 'roles', 'Read', 'View roles and permissions'),
    ('roles:manage', 'roles', 'Manage', 'Create/edit/delete roles and assign permissions'),
    ('nsc:resync:read', 'nscresync', 'Read', 'Search NSC applications for WFM resync'),
    ('nsc:resync:execute', 'nscresync', 'Execute', 'Reset NSC sync state for WFM resynchronization'),
    ('nsc:ubs:read', 'nscubs', 'Read', 'Search meter installation records for UBS repush'),
    ('nsc:ubs:execute', 'nscubs', 'Execute', 'Reset UBS synchronization fields'),
    ('meterinventory:read', 'meterinventory', 'Read', 'Inspect meter asset and related records'),
    ('meterinventory:execute', 'meterinventory', 'Execute', 'Change selected meter status to Inventory'),
    ('reports:read', 'reports', 'Read', 'View consumer exception reports'),
    ('reports:sync', 'reports', 'Execute', 'Push missing consumers and fill missing portal mobile, name, and address fields'),
    ('reports:schedule', 'reports', 'Schedule', 'Configure automatic consumer sync jobs'),
    ('audit:read', 'audit', 'Read', 'View audit events'),
    ('logs:read', 'logs', 'Read', 'View centralized system logs'),
    ('bulkupdate:read', 'bulkupdate', 'Read', 'View bulk update types, batches, and reports'),
    ('bulkupdate:upload', 'bulkupdate', 'Upload', 'Upload and validate bulk update files'),
    ('bulkupdate:execute', 'bulkupdate', 'Execute', 'Execute approved non-production bulk updates'),
    ('bulkupdate:rollback', 'bulkupdate', 'Rollback', 'Roll back bulk update batches')
ON CONFLICT (key) DO UPDATE
SET menu_key = EXCLUDED.menu_key,
    label = EXCLUDED.label,
    description = EXCLUDED.description;

INSERT INTO assetpulse.bulk_update_type (update_type_id, display_name, description)
VALUES
    ('tariff-category', 'Tariff Category Update', 'Update an existing tariff code by consumer or meter number.'),
    ('kno', 'KNO Update', 'Update the meter installation consumer number and linked Consumer KNO by meter number.'),
    ('consumer-number', 'Consumer Number Update', 'Update a consumer number by current consumer or meter number.'),
    ('generic-field', 'Generic Field Update', 'Update fields registered in bulk_update_master by an authorized DBA.')
ON CONFLICT (update_type_id) DO UPDATE
SET display_name = EXCLUDED.display_name,
    description = EXCLUDED.description,
    is_active = TRUE;

INSERT INTO assetpulse.bulk_update_master
(
    update_type_id, match_type, match_label, target_connection_kind,
    target_schema, target_table, match_column, update_column, target_key_column,
    validation_rule, allow_multiple_matches,
    input_match_aliases, input_new_value_aliases, input_remarks_aliases
)
VALUES
(
    'tariff-category', 'consumer-number', 'Consumer Number', 'MDMS',
    'public', 'meterinstallation', 'consumno', 'trffctgry', 'mtrno',
    'ExistingTariffCode', TRUE,
    ARRAY['consumno', 'consumer number', 'consumer no', 'consumer_number'],
    ARRAY['correct tariff code', 'tariff code', 'tariff category', 'ubs tariff code', 'new value'],
    ARRAY['remarks', 'remark', 'comments']
),
(
    'tariff-category', 'meter-number', 'Meter Number', 'MDMS',
    'public', 'meterinstallation', 'mtrno', 'trffctgry', 'mtrno',
    'ExistingTariffCode', FALSE,
    ARRAY['meter', 'meter id', 'meter no', 'meter number', 'mtrno', 'meter_number'],
    ARRAY['correct tariff code', 'tariff code', 'tariff category', 'ubs tariff code', 'new value'],
    ARRAY['remarks', 'remark', 'comments']
),
(
    'kno', 'meter-number', 'Meter Number', 'MDMS',
    'public', 'meterinstallation', 'mtrno', 'consumno', 'mtrno',
    'UniqueNewValue', FALSE,
    ARRAY['meter no', 'meter no.', 'meter number', 'meter_number', 'mtrno'],
    ARRAY['kno', 'new kno', 'wm kno ned to be updated in mm', 'new value'],
    ARRAY['remarks', 'remark', 'comments']
),
(
    'consumer-number', 'consumer-number', 'Consumer Number', 'MDMS',
    'public', 'meterinstallation', 'consumno', 'consumno', 'mtrno',
    'UniqueNewValue', FALSE,
    ARRAY['consumno', 'consumer number', 'consumer no', 'consumer_number', 'existing value'],
    ARRAY['new consumer number', 'consumer number new', 'new value'],
    ARRAY['remarks', 'remark', 'comments']
),
(
    'consumer-number', 'meter-number', 'Meter Number', 'MDMS',
    'public', 'meterinstallation', 'mtrno', 'consumno', 'mtrno',
    'UniqueNewValue', FALSE,
    ARRAY['meter', 'meter id', 'meter no', 'meter no.', 'meter number', 'meter_number', 'mtrno'],
    ARRAY['new consumer number', 'consumer number', 'new value'],
    ARRAY['remarks', 'remark', 'comments']
)
ON CONFLICT (update_type_id, match_type) DO UPDATE
SET match_label = EXCLUDED.match_label,
    target_connection_kind = EXCLUDED.target_connection_kind,
    target_schema = EXCLUDED.target_schema,
    target_table = EXCLUDED.target_table,
    match_column = EXCLUDED.match_column,
    update_column = EXCLUDED.update_column,
    target_key_column = EXCLUDED.target_key_column,
    validation_rule = EXCLUDED.validation_rule,
    allow_multiple_matches = EXCLUDED.allow_multiple_matches,
    input_match_aliases = EXCLUDED.input_match_aliases,
    input_new_value_aliases = EXCLUDED.input_new_value_aliases,
    input_remarks_aliases = EXCLUDED.input_remarks_aliases,
    is_active = TRUE;

UPDATE assetpulse.bulk_update_master
SET secondary_connection_kind = 'Consumer',
    secondary_schema = 'public',
    secondary_table = 'consumer',
    secondary_match_column = 'kno',
    secondary_update_column = 'kno',
    secondary_key_column = 'kno',
    secondary_match_source = 'PrimaryOldValue'
WHERE update_type_id = 'kno'
  AND match_type = 'meter-number';

INSERT INTO assetpulse.role_permissions (role_id, permission_id)
SELECT r.id, p.id
FROM assetpulse.roles r
CROSS JOIN assetpulse.permissions p
WHERE r.role_name = 'Administrator'
ON CONFLICT (role_id, permission_id) DO NOTHING;

INSERT INTO assetpulse.role_permissions (role_id, permission_id)
SELECT r.id, p.id
FROM assetpulse.roles r
JOIN assetpulse.permissions p
  ON p.key LIKE '%:read'
 AND p.key NOT IN ('audit:read', 'logs:read')
WHERE r.role_name = 'Viewer'
ON CONFLICT (role_id, permission_id) DO NOTHING;

COMMIT;
