-- ==========================================
-- StoreAutomatization PostgreSQL Schema
-- ==========================================

-- Product categories lookup table
CREATE TABLE IF NOT EXISTS categories (
    id SERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL UNIQUE
);

-- Retail store branches
CREATE TABLE IF NOT EXISTS shops (
    id SERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL,
    address VARCHAR(255) NOT NULL
);

-- Registered customers
CREATE TABLE IF NOT EXISTS customers (
    id SERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL,
    phone VARCHAR(30) NOT NULL
);

-- Warehouse product catalog with stock and price constraints
CREATE TABLE IF NOT EXISTS products (
    id SERIAL PRIMARY KEY,
    category_id INT NOT NULL REFERENCES categories(id) ON DELETE RESTRICT,
    name VARCHAR(200) NOT NULL,
    count INT NOT NULL DEFAULT 0 CHECK (count >= 0),
    price NUMERIC(10, 2) NOT NULL CHECK (price >= 0)
);

-- 1-to-1 extended product metadata (composition, calories, storage conditions)
CREATE TABLE IF NOT EXISTS product_infos (
    id SERIAL PRIMARY KEY,
    product_id INT NOT NULL UNIQUE REFERENCES products(id) ON DELETE CASCADE,
    compositions TEXT NOT NULL DEFAULT '',
    calories INT NOT NULL DEFAULT 0,
    storage_conditions VARCHAR(255) NOT NULL DEFAULT ''
);

-- Customer receipts header table (1: Open, 2: Paid, 3: Canceled)
CREATE TABLE IF NOT EXISTS receipts (
    id SERIAL PRIMARY KEY,
    customer_id INT NOT NULL REFERENCES customers(id),
    shop_id INT NOT NULL REFERENCES shops(id),
    state INT NOT NULL DEFAULT 1, -- 1: Open, 2: Paid, 3: Canceled
    time TIMESTAMP NOT NULL DEFAULT NOW()
);

-- Receipt line items linking receipts to purchased products
CREATE TABLE IF NOT EXISTS receipt_items (
    id SERIAL PRIMARY KEY,
    receipt_id INT NOT NULL REFERENCES receipts(id) ON DELETE CASCADE,
    product_id INT NOT NULL REFERENCES products(id),
    count INT NOT NULL CHECK (count > 0),
    price NUMERIC(10, 2) NOT NULL
);