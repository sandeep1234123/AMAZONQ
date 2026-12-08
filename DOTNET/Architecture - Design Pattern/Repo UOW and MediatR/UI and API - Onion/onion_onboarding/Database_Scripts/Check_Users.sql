-- Check if users and roles exist
SELECT 'Roles' as TableName, COUNT(*) as Count FROM "AspNetRoles";
SELECT 'Users' as TableName, COUNT(*) as Count FROM "AspNetUsers";
SELECT 'UserRoles' as TableName, COUNT(*) as Count FROM "AspNetUserRoles";

-- Show actual data
SELECT r."Name" as RoleName FROM "AspNetRoles" r;
SELECT u."UserName", u."FullName" FROM "AspNetUsers" u;
SELECT u."UserName", r."Name" as RoleName 
FROM "AspNetUsers" u 
JOIN "AspNetUserRoles" ur ON u."Id" = ur."UserId"
JOIN "AspNetRoles" r ON ur."RoleId" = r."Id";