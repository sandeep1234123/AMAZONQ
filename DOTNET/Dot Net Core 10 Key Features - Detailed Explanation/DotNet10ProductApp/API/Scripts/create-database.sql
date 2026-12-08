-- Create PostgreSQL database and tables for ProductApp
-- Run this script in PostgreSQL to set up the database

-- Create database (run as postgres user)
-- CREATE DATABASE productmanager;

-- Connect to productmanager database and run the following:

-- Products table
CREATE TABLE IF NOT EXISTS "Products" (
    "Id" SERIAL PRIMARY KEY,
    "Name" VARCHAR(200) NOT NULL,
    "Description" VARCHAR(1000),
    "Price" DECIMAL(18,2) NOT NULL,
    "ImageUrl" VARCHAR(500),
    "ImageBase64" TEXT,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT NOW()
);

-- AppLogs table
CREATE TABLE IF NOT EXISTS "AppLogs" (
    "Id" SERIAL PRIMARY KEY,
    "Timestamp" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT NOW(),
    "Level" VARCHAR(50),
    "Message" TEXT,
    "Exception" TEXT,
    "RequestPath" VARCHAR(500),
    "RequestMethod" VARCHAR(10),
    "RequestPayload" TEXT,
    "ResponsePayload" TEXT,
    "UserId" VARCHAR(100),
    "StatusCode" INTEGER,
    "Duration" BIGINT
);

-- AppVersion table
CREATE TABLE IF NOT EXISTS "AppVersions" (
    "Id" SERIAL PRIMARY KEY,
    "Version" VARCHAR(20) NOT NULL,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT NOW(),
    "ReleaseNotes" VARCHAR(1000),
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE
);

-- Insert sample data
INSERT INTO "Products" ("Name", "Description", "Price", "ImageUrl", "CreatedAt") VALUES
('MacBook Pro 16"', 'Apple MacBook Pro with M3 chip', 2499.99, 'https://picsum.photos/400/300?random=1', NOW()),
('Dell XPS 13', 'Ultra-thin laptop with Intel i7', 1299.99, 'https://picsum.photos/400/300?random=2', NOW()),
('iPhone 15 Pro', 'Latest iPhone with titanium design', 999.99, 'https://picsum.photos/400/300?random=3', NOW()),
('Samsung Galaxy S24', 'Android flagship with AI features', 899.99, 'https://picsum.photos/400/300?random=4', NOW()),
('iPad Air', 'Powerful tablet for creativity', 599.99, 'https://picsum.photos/400/300?random=5', NOW()),
('AirPods Pro', 'Wireless earbuds with noise cancellation', 249.99, 'https://picsum.photos/400/300?random=6', NOW()),
('Sony WH-1000XM5', 'Premium noise-canceling headphones', 399.99, 'https://picsum.photos/400/300?random=7', NOW()),
('Nintendo Switch', 'Hybrid gaming console', 299.99, 'https://picsum.photos/400/300?random=8', NOW()),
('Apple Watch Series 9', 'Advanced smartwatch with health features', 399.99, 'https://picsum.photos/400/300?random=9', NOW()),
('Tesla Model Y', 'Electric SUV with autopilot', 52999.99, 'https://picsum.photos/400/300?random=10', NOW());

-- Insert initial version
INSERT INTO "AppVersions" ("Version", "ReleaseNotes", "IsActive") VALUES
('1.0.1', 'Initial release with PostgreSQL integration', TRUE);

-- Create indexes for better performance
CREATE INDEX IF NOT EXISTS "IX_Products_CreatedAt" ON "Products" ("CreatedAt");
CREATE INDEX IF NOT EXISTS "IX_AppLogs_Timestamp" ON "AppLogs" ("Timestamp");
CREATE INDEX IF NOT EXISTS "IX_AppLogs_Level" ON "AppLogs" ("Level");
CREATE INDEX IF NOT EXISTS "IX_AppVersions_Version" ON "AppVersions" ("Version");