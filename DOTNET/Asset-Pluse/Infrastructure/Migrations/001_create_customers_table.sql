-- Sample SQL migration: create customers table
CREATE TABLE IF NOT EXISTS Customers
(
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    ConsumerName NVARCHAR(250) NOT NULL,
    MobileNumber NVARCHAR(20) NULL
);
