-- Genus Pulse initial PostgreSQL schema
-- Run only against a newly created Genus Pulse application database.
-- Review with the DBA before applying outside local development.
-- Never insert plaintext passwords or production credentials here.

CREATE SCHEMA IF NOT EXISTS app;

CREATE TABLE IF NOT EXISTS app.users (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    username varchar(120) NOT NULL,
    normalized_username varchar(120) NOT NULL UNIQUE,
    email varchar(320) NOT NULL,
    normalized_email varchar(320) NOT NULL UNIQUE,
    password_hash text NOT NULL,
    is_active boolean NOT NULL DEFAULT true,
    must_change_password boolean NOT NULL DEFAULT true,
    failed_login_count integer NOT NULL DEFAULT 0 CHECK (failed_login_count >= 0),
    lockout_until timestamptz NULL,
    last_login_at timestamptz NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    created_by uuid NULL,
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by uuid NULL
);

CREATE TABLE IF NOT EXISTS app.roles (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name varchar(80) NOT NULL UNIQUE,
    description varchar(250) NULL,
    is_system_role boolean NOT NULL DEFAULT false,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS app.permissions (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    code varchar(120) NOT NULL UNIQUE,
    resource varchar(80) NOT NULL,
    action varchar(40) NOT NULL,
    description varchar(250) NULL,
    UNIQUE (resource, action)
);

CREATE TABLE IF NOT EXISTS app.user_roles (
    user_id uuid NOT NULL REFERENCES app.users(id) ON DELETE CASCADE,
    role_id uuid NOT NULL REFERENCES app.roles(id) ON DELETE RESTRICT,
    assigned_at timestamptz NOT NULL DEFAULT now(),
    assigned_by uuid NULL,
    PRIMARY KEY (user_id, role_id)
);

CREATE TABLE IF NOT EXISTS app.role_permissions (
    role_id uuid NOT NULL REFERENCES app.roles(id) ON DELETE CASCADE,
    permission_id uuid NOT NULL REFERENCES app.permissions(id) ON DELETE CASCADE,
    PRIMARY KEY (role_id, permission_id)
);

CREATE TABLE IF NOT EXISTS app.password_reset_tokens (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id uuid NOT NULL REFERENCES app.users(id) ON DELETE CASCADE,
    token_hash text NOT NULL UNIQUE,
    expires_at timestamptz NOT NULL,
    used_at timestamptz NULL,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS app.audit_logs (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    actor_user_id uuid NULL REFERENCES app.users(id) ON DELETE SET NULL,
    event_type varchar(100) NOT NULL,
    target_type varchar(80) NULL,
    target_id varchar(120) NULL,
    outcome varchar(30) NOT NULL,
    ip_address inet NULL,
    user_agent text NULL,
    metadata jsonb NOT NULL DEFAULT '{}'::jsonb,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS ix_users_is_active ON app.users(is_active);
CREATE INDEX IF NOT EXISTS ix_users_last_login_at ON app.users(last_login_at);
CREATE INDEX IF NOT EXISTS ix_user_roles_role_id ON app.user_roles(role_id);
CREATE INDEX IF NOT EXISTS ix_audit_logs_created_at ON app.audit_logs(created_at DESC);
CREATE INDEX IF NOT EXISTS ix_audit_logs_actor_created ON app.audit_logs(actor_user_id, created_at DESC);

-- Seed role names only. Permission assignments should be applied by a versioned
-- migration or application seeder. Admin receives every defined permission.
INSERT INTO app.roles (name, description, is_system_role)
VALUES
    ('Admin', 'Full application administration', true),
    ('Manager', 'Manage permitted operational records', true),
    ('ReadOnly', 'Read-only access to permitted pages and records', true)
ON CONFLICT (name) DO NOTHING;

-- Example permission seed. Add permissions through migrations as features grow.
INSERT INTO app.permissions (code, resource, action, description)
VALUES
    ('users:read', 'users', 'read', 'View users'),
    ('users:create', 'users', 'create', 'Create users'),
    ('users:update', 'users', 'update', 'Update users'),
    ('users:deactivate', 'users', 'deactivate', 'Deactivate users'),
    ('roles:read', 'roles', 'read', 'View roles and permissions'),
    ('roles:manage', 'roles', 'manage', 'Create roles and manage permission assignments'),
    ('audit:read', 'audit', 'read', 'View security audit events')
ON CONFLICT (code) DO NOTHING;

-- Do not create the initial administrator with a hard-coded password here.
-- Use the API's secure bootstrap command/workflow to generate a password hash.
