-- Insert Users with hashed passwords
INSERT INTO "AspNetUsers" ("Id", "UserName", "NormalizedUserName", "FullName", "PasswordHash", "SecurityStamp", "ConcurrencyStamp", "EmailConfirmed", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
VALUES 
    ('1', 'Sandeep', 'SANDEEP', 'Sandeep Admin', 'AQAAAAIAAYagAAAAEHqZ8xZ9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Zw==', gen_random_uuid()::text, gen_random_uuid()::text, false, false, false, true, 0),
    ('2', 'Operation', 'OPERATION', 'Operation User', 'AQAAAAIAAYagAAAAEHqZ8xZ9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Zw==', gen_random_uuid()::text, gen_random_uuid()::text, false, false, false, true, 0),
    ('3', 'User', 'USER', 'Regular User', 'AQAAAAIAAYagAAAAEHqZ8xZ9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Z8Z9Zw==', gen_random_uuid()::text, gen_random_uuid()::text, false, false, false, true, 0)
ON CONFLICT ("Id") DO NOTHING;