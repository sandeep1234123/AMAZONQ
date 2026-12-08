-- PostgreSQL Database Setup Script
-- Database: amazondemo
-- Host: localhost
-- Port: 5432
-- User: postgres
-- Password: root

-- Create database (run this as postgres superuser)
-- CREATE DATABASE amazondemo;

-- Connect to amazondemo database and run the following:

-- Create products table (this will be created by EF Core migrations)
-- But here's the manual version for reference:

CREATE TABLE IF NOT EXISTS products (
    id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    price DECIMAL(18,2) NOT NULL,
    description VARCHAR(500),
    is_active BOOLEAN NOT NULL DEFAULT true,
    category VARCHAR(50),
    stock INTEGER NOT NULL DEFAULT 0,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP
);

-- Create indexes for better performance
CREATE INDEX IF NOT EXISTS idx_products_name ON products(name);
CREATE INDEX IF NOT EXISTS idx_products_category ON products(category);
CREATE INDEX IF NOT EXISTS idx_products_is_active ON products(is_active);
CREATE INDEX IF NOT EXISTS idx_products_created_at ON products(created_at);

-- Insert sample data
INSERT INTO products (name, price, description, category, stock, is_active) VALUES
('Laptop Pro 15"', 1299.99, 'High-performance laptop with 16GB RAM and 512GB SSD', 'Electronics', 25, true),
('Wireless Mouse', 29.99, 'Ergonomic wireless mouse with long battery life', 'Electronics', 150, true),
('Office Chair', 199.99, 'Comfortable ergonomic office chair with lumbar support', 'Furniture', 45, true),
('Coffee Mug', 12.99, 'Ceramic coffee mug with company logo', 'Office Supplies', 200, true),
('Smartphone Case', 24.99, 'Protective case for latest smartphone models', 'Electronics', 75, true),
('Desk Lamp', 39.99, 'LED desk lamp with adjustable brightness', 'Furniture', 30, true),
('Notebook Set', 15.99, 'Set of 3 premium notebooks for note-taking', 'Office Supplies', 100, true),
('Bluetooth Speaker', 79.99, 'Portable Bluetooth speaker with excellent sound quality', 'Electronics', 60, true),
('Standing Desk', 299.99, 'Height-adjustable standing desk for better posture', 'Furniture', 15, true),
('Pen Set', 8.99, 'Set of premium ballpoint pens', 'Office Supplies', 250, true);

-- Verify data
SELECT COUNT(*) as total_products FROM products;
SELECT * FROM products ORDER BY created_at DESC LIMIT 5;