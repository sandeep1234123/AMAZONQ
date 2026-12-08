-- Insert default roles
INSERT INTO "Roles" ("Name", "Description", "CreatedAt") VALUES
('Admin', 'System Administrator with full access', NOW()),
('User', 'Regular user with limited access', NOW()),
('Manager', 'Manager with moderate access', NOW());

-- Insert default admin user (password: admin@123)
INSERT INTO "Users" ("Username", "PasswordHash", "Email", "IsActive", "CreatedAt", "UpdatedAt") VALUES
('admin', 'AQAAAAEAACcQAAAAEJ4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q4Q==', 'admin@productapp.com', true, NOW(), NOW());

-- Assign Admin role to admin user
INSERT INTO "UserRoles" ("UserId", "RoleId", "AssignedAt") VALUES
(1, 1, NOW());