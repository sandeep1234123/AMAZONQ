\prompt 'Initial administrator username: ' initial_username
\prompt 'Temporary administrator password: ' initial_password
\prompt 'First name: ' initial_first_name
\prompt 'Last name: ' initial_last_name
\prompt 'Email: ' initial_email

BEGIN;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM assetpulse.roles WHERE role_name = 'Administrator'
    ) THEN
        RAISE EXCEPTION 'Administrator role is missing; run database/02_seed_data.sql first.';
    END IF;
END
$$;

WITH administrator AS (
    SELECT id FROM assetpulse.roles WHERE role_name = 'Administrator'
),
created_user AS (
    INSERT INTO assetpulse.users
        (user_name, login_password, first_name, last_name, email,
         is_active, is_deleted, must_change_password, created_date)
    SELECT :'initial_username', :'initial_password', :'initial_first_name',
           :'initial_last_name', :'initial_email', TRUE, FALSE, TRUE, NOW()
    FROM administrator
    RETURNING id
)
INSERT INTO assetpulse.user_roles (user_id, role_id, is_deleted, created_at)
SELECT created_user.id, administrator.id, FALSE, NOW()
FROM created_user
CROSS JOIN administrator;

COMMIT;
