-- Insert Roles
INSERT INTO "AspNetRoles" ("Id", "Name", "NormalizedName", "ConcurrencyStamp")
VALUES 
    ('1', 'Admin', 'ADMIN', gen_random_uuid()::text),
    ('2', 'Operation', 'OPERATION', gen_random_uuid()::text),
    ('3', 'User', 'USER', gen_random_uuid()::text)
ON CONFLICT ("Id") DO NOTHING;