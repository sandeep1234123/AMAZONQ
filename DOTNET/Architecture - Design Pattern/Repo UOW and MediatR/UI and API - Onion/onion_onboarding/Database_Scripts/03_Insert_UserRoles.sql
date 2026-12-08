-- Assign roles to users
INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
VALUES 
    ('1', '1'), -- Sandeep -> Admin
    ('2', '2'), -- Operation -> Operation
    ('3', '3')  -- User -> User
ON CONFLICT ("UserId", "RoleId") DO NOTHING;