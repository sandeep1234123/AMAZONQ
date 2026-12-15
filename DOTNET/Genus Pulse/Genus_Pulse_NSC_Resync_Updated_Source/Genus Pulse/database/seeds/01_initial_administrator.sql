SELECT
    u.id,
    u.user_name,
    u.first_name,
    u.last_name,
    u.email,
    u.is_active,
    r.role_name
FROM assetpulse.users u
JOIN assetpulse.user_roles ur
    ON u.id = ur.user_id
JOIN assetpulse.roles r
    ON ur.role_id = r.id
WHERE u.user_name = 'admin';


BEGIN;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM assetpulse.roles
        WHERE role_name = 'Administrator'
    ) THEN
        RAISE EXCEPTION
        'Administrator role is missing; run database/02_seed_data.sql first.';
    END IF;
END
$$;

WITH administrator AS (
    SELECT id
    FROM assetpulse.roles
    WHERE role_name = 'Administrator'
),
created_user AS (
    INSERT INTO assetpulse.users (
        user_name,
        login_password,
        first_name,
        last_name,
        email,
        is_active,
        is_deleted,
        must_change_password,
        created_date
    )
    SELECT
        'admin',
        'admin@123',
        'Admin',
        'Genus',
        'admin.genus@gmail.com',
        TRUE,
        FALSE,
        TRUE,
        NOW()
    FROM administrator
    RETURNING id
)
INSERT INTO assetpulse.user_roles (
    user_id,
    role_id,
    is_deleted,
    created_at
)
SELECT
    created_user.id,
    administrator.id,
    FALSE,
    NOW()
FROM created_user
CROSS JOIN administrator;

COMMIT;