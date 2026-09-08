-- Sample data for local development / demos.

INSERT INTO customers (name, email, country) VALUES
    ('Alice Johnson', 'alice.johnson@example.com', 'Ireland'),
    ('Bob Smith', 'bob.smith@example.com', 'United Kingdom'),
    ('Carla Reyes', 'carla.reyes@example.com', 'Spain'),
    ('David Kim', 'david.kim@example.com', 'South Korea'),
    ('Eve Martins', 'eve.martins@example.com', 'Ireland')
ON CONFLICT (email) DO NOTHING;

INSERT INTO orders (customer_id, total, status, created_at)
SELECT c.id, (random() * 200 + 10)::numeric(10,2),
       (ARRAY['pending', 'completed', 'cancelled'])[floor(random() * 3 + 1)],
       now() - (random() * interval '90 days')
FROM customers c, generate_series(1, 7)
ON CONFLICT DO NOTHING;

INSERT INTO database_memory (category, key, value, notes) VALUES
    ('schema', 'customers', 'Stores customer account information.', 'Primary key is id; email is unique.'),
    ('schema', 'orders', 'Stores customer orders.', 'Primary key is id; customer_id references customers(id).'),
    ('business-rule', 'active_order', 'An order is considered active when status is ''pending'' or ''completed''.', 'Excludes cancelled orders from most reporting queries.')
ON CONFLICT DO NOTHING;
