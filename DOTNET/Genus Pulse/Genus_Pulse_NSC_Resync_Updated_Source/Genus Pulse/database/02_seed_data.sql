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
    ('reports:sync', 'reports', 'Execute', 'Push missing consumers to Consumer Portal'),
    ('reports:schedule', 'reports', 'Schedule', 'Configure automatic consumer sync jobs'),
    ('audit:read', 'audit', 'Read', 'View audit events'),
    ('logs:read', 'logs', 'Read', 'View centralized system logs')
ON CONFLICT (key) DO UPDATE
SET menu_key = EXCLUDED.menu_key,
    label = EXCLUDED.label,
    description = EXCLUDED.description;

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
