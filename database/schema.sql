-- QueryPilot demo schema: a minimal customers/orders domain, plus the
-- database_memory table QueryPilot itself uses to store AI context.

CREATE TABLE IF NOT EXISTS customers (
    id          SERIAL PRIMARY KEY,
    name        TEXT NOT NULL,
    email       TEXT NOT NULL UNIQUE,
    country     TEXT NOT NULL,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS orders (
    id          SERIAL PRIMARY KEY,
    customer_id INTEGER NOT NULL REFERENCES customers(id) ON DELETE CASCADE,
    total       NUMERIC(10, 2) NOT NULL,
    status      TEXT NOT NULL DEFAULT 'pending',
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_orders_customer_id ON orders(customer_id);
CREATE INDEX IF NOT EXISTS idx_orders_created_at ON orders(created_at);
CREATE INDEX IF NOT EXISTS idx_customers_country ON customers(country);

CREATE TABLE IF NOT EXISTS database_memory (
    id          SERIAL PRIMARY KEY,
    category    TEXT NOT NULL,
    key         TEXT NOT NULL,
    value       TEXT NOT NULL,
    notes       TEXT,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_database_memory_category ON database_memory(category);

-- Recommended (production): a role QueryPilot's execution engine connects as,
-- which physically cannot run anything but SELECT - a second layer of defense
-- behind the application-level SQL safety validator.
--
-- CREATE ROLE querypilot_reader LOGIN PASSWORD 'change-me';
-- GRANT CONNECT ON DATABASE querypilot TO querypilot_reader;
-- GRANT USAGE ON SCHEMA public TO querypilot_reader;
-- GRANT SELECT ON ALL TABLES IN SCHEMA public TO querypilot_reader;
-- ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT ON TABLES TO querypilot_reader;
