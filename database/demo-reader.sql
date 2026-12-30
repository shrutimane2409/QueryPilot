-- Local demo/CI only, after schema.sql. Do not use this password in a deployment.
-- This role is not the memory-store owner and may read only the demo tables.
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'querypilot_reader') THEN
        CREATE ROLE querypilot_reader LOGIN PASSWORD 'querypilot_reader_demo';
    END IF;
END
$$;
GRANT CONNECT ON DATABASE querypilot TO querypilot_reader;
GRANT USAGE ON SCHEMA public TO querypilot_reader;
REVOKE ALL ON TABLE public.customers, public.orders, public.database_memory FROM querypilot_reader;
GRANT SELECT ON TABLE public.customers, public.orders TO querypilot_reader;
