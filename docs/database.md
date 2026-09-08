# Database

QueryPilot ships with a minimal `customers` / `orders` demo domain (see `database/schema.sql`
and `database/seed.sql`) plus its own `database_memory` table.

## Applying the schema

```bash
psql -h localhost -U querypilot -d querypilot -f database/schema.sql
psql -h localhost -U querypilot -d querypilot -f database/seed.sql
```

Or via Docker Compose - both files are mounted into Postgres's `docker-entrypoint-initdb.d`
and run automatically on first container start:

```bash
docker compose up -d postgres
```

## `database_memory`

| Column | Type | Notes |
|---|---|---|
| id | serial | PK |
| category | text | e.g. `schema`, `business-rule`, `convention` |
| key | text | short lookup key, e.g. a table name |
| value | text | the content injected into AI prompts |
| notes | text | optional, human-facing |
| created_at / updated_at | timestamptz | |

## Read-only execution role (recommended for production)

The Safe SQL Engine validates SQL in application code, but defense in depth means the database
itself shouldn't trust that validation either. Create a role that is physically incapable of
writing, and point `Database:ReadOnlyConnectionString` at it:

```sql
CREATE ROLE querypilot_reader LOGIN PASSWORD 'change-me';
GRANT CONNECT ON DATABASE querypilot TO querypilot_reader;
GRANT USAGE ON SCHEMA public TO querypilot_reader;
GRANT SELECT ON ALL TABLES IN SCHEMA public TO querypilot_reader;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT ON TABLES TO querypilot_reader;
```
