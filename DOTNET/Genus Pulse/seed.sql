-- =============================================================
-- AssetPulse Seed Script
-- Schema  : assetpulse
-- Users   : admin / admin@123  (Administrator — read + write)
--           user  / user@123   (Viewer        — read only)
-- Run     : psql -U postgres -d <your_db> -f seed.sql
-- =============================================================

-- ── Schema ────────────────────────────────────────────────────
CREATE SCHEMA IF NOT EXISTS assetpulse;

-- ── Roles table ───────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS assetpulse.roles (
    id           BIGSERIAL    PRIMARY KEY,
    role_name    VARCHAR(100) NOT NULL UNIQUE,
    description  VARCHAR(500) NOT NULL DEFAULT '',
    is_active    BOOLEAN      NOT NULL DEFAULT true,
    is_system    BOOLEAN      NOT NULL DEFAULT false,
    created_date TIMESTAMP,
    updated_date TIMESTAMP
);
`
-- ── Users table ───────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS assetpulse.users (
    id                   BIGSERIAL    PRIMARY KEY,
    user_name            VARCHAR(100) NOT NULL UNIQUE,
    login_password       VARCHAR(255) NOT NULL,
    first_name           VARCHAR(100),
    last_name            VARCHAR(100),
    email                VARCHAR(200),
    is_active            BOOLEAN      NOT NULL DEFAULT true,
    is_deleted           BOOLEAN      NOT NULL DEFAULT false,
    must_change_password BOOLEAN      NOT NULL DEFAULT true,
    last_login           TIMESTAMP,
    created_date         TIMESTAMP    NOT NULL DEFAULT NOW(),
    updated_date         TIMESTAMP
);

-- ── User-Roles join table ─────────────────────────────────────
CREATE TABLE IF NOT EXISTS assetpulse.user_roles (
    id         BIGSERIAL PRIMARY KEY,
    user_id    BIGINT    NOT NULL REFERENCES assetpulse.users(id),
    role_id    BIGINT    NOT NULL REFERENCES assetpulse.roles(id),
    is_deleted BOOLEAN   NOT NULL DEFAULT false,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    UNIQUE(user_id, role_id)
);

-- ── Permissions table ─────────────────────────────────────────
CREATE TABLE IF NOT EXISTS assetpulse.permissions (
    id          BIGSERIAL    PRIMARY KEY,
    key         VARCHAR(100) NOT NULL UNIQUE,
    menu_key    VARCHAR(100) NOT NULL,
    label       VARCHAR(200) NOT NULL,
    description VARCHAR(500) NOT NULL DEFAULT ''
);

-- ── Role-Permissions join table ───────────────────────────────
CREATE TABLE IF NOT EXISTS assetpulse.role_permissions (
    id            BIGSERIAL PRIMARY KEY,
    role_id       BIGINT NOT NULL REFERENCES assetpulse.roles(id),
    permission_id BIGINT NOT NULL REFERENCES assetpulse.permissions(id),
    UNIQUE(role_id, permission_id)
);

-- ── Role audit log ────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS assetpulse.role_audit_log (
    id            BIGSERIAL    PRIMARY KEY,
    actor_user_id BIGINT       NOT NULL,
    action        VARCHAR(100) NOT NULL,
    details       TEXT         NOT NULL DEFAULT '',
    occurred_on   TIMESTAMP    NOT NULL DEFAULT NOW()
);

-- =============================================================
-- INSERT ROLES
-- Administrator : full read + write
-- Viewer        : read only
-- =============================================================
INSERT INTO assetpulse.roles (role_name, description, is_active, is_system, created_date)
VALUES
    ('Administrator', 'Full read and write access', true, true,  NOW()),
    ('Viewer',        'Read-only access',           true, false, NOW())
ON CONFLICT (role_name) DO NOTHING;

-- =============================================================
-- INSERT PERMISSIONS
-- =============================================================
INSERT INTO assetpulse.permissions (key, menu_key, label, description)
VALUES
    ('dashboard:read',      'dashboard',    'Read',           'View dashboard'),
    ('metertracker:read',   'metertracker', 'Read',           'View meter number tracker'),
    ('metertracker:export', 'metertracker', 'Export',         'Export meter tracker data'),
    ('consumersearch:read', 'metertracker', 'Consumer Search','Search consumers in tracker'),
    ('users:read',          'users',        'Read',           'View users'),
    ('users:create',        'users',        'Create',         'Create users'),
    ('users:update',        'users',        'Update',         'Update users'),
    ('users:deactivate',    'users',        'Deactivate',     'Deactivate users'),
    ('roles:read',          'roles',        'Read',           'View roles and permissions'),
    ('roles:manage',        'roles',        'Manage',         'Create/edit/delete roles and assign permissions')
ON CONFLICT (key) DO NOTHING;

-- =============================================================
-- ASSIGN PERMISSIONS TO ROLES
-- Administrator → all permissions (read + write)
-- Viewer        → only *:read permissions
-- =============================================================
INSERT INTO assetpulse.role_permissions (role_id, permission_id)
SELECT r.id, p.id
FROM assetpulse.roles r
CROSS JOIN assetpulse.permissions p
WHERE r.role_name = 'Administrator'
ON CONFLICT DO NOTHING;

INSERT INTO assetpulse.role_permissions (role_id, permission_id)
SELECT r.id, p.id
FROM assetpulse.roles r
JOIN assetpulse.permissions p ON p.key LIKE '%:read'
WHERE r.role_name = 'Viewer'
ON CONFLICT DO NOTHING;

-- =============================================================
-- INSERT USERS
-- admin / admin@123  → Administrator
-- user  / user@123   → Viewer
-- =============================================================
INSERT INTO assetpulse.users
    (user_name, login_password, first_name, last_name, email,
     is_active, is_deleted, must_change_password, created_date)
VALUES
    ('admin', 'admin@123', 'Admin',  'User', 'admin@assetpulse.local', true, false, false, NOW()),
    ('user',  'user@123',  'System', 'User', 'user@assetpulse.local',  true, false, false, NOW())
ON CONFLICT (user_name) DO UPDATE
    SET login_password = EXCLUDED.login_password;

-- =============================================================
-- ASSIGN USERS TO ROLES
-- =============================================================
INSERT INTO assetpulse.user_roles (user_id, role_id, is_deleted, created_at)
SELECT u.id, r.id, false, NOW()
FROM assetpulse.users u
JOIN assetpulse.roles r ON r.role_name = 'Administrator'
WHERE u.user_name = 'admin'
ON CONFLICT (user_id, role_id) DO NOTHING;

INSERT INTO assetpulse.user_roles (user_id, role_id, is_deleted, created_at)
SELECT u.id, r.id, false, NOW()
FROM assetpulse.users u
JOIN assetpulse.roles r ON r.role_name = 'Viewer'
WHERE u.user_name = 'user'
ON CONFLICT (user_id, role_id) DO NOTHING;

-- =============================================================
-- VERIFY
-- =============================================================
SELECT u.user_name, u.login_password, r.role_name,
       ARRAY_AGG(p.key ORDER BY p.key) AS permissions
FROM assetpulse.users u
JOIN assetpulse.user_roles  ur ON ur.user_id = u.id AND ur.is_deleted = false
JOIN assetpulse.roles        r ON r.id = ur.role_id
JOIN assetpulse.role_permissions rp ON rp.role_id = r.id
JOIN assetpulse.permissions  p ON p.id = rp.permission_id
GROUP BY u.user_name, u.login_password, r.role_name
ORDER BY u.user_name;
`