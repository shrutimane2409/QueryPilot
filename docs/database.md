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

## Separate query-reader role (required)

The memory store uses `Database__ConnectionString`. Query execution uses
`Database__ReadOnlyConnectionString` and rejects missing configuration or the
same username. The API still sets a read-only transaction and a statement timeout.

For **local synthetic data only**, Docker Compose applies `database/demo-reader.sql`
on fresh volumes. Existing demo volumes can be upgraded without deleting data:

```bash
docker compose exec -T postgres psql -U querypilot -d querypilot < database/demo-reader.sql
docker compose up -d api
```

For a deployment, provision a dedicated login with a unique secret through your
database administrator. Grant only the intended tables or views (not `database_memory`,
not the entire schema, and no default grants for future tables). Review inherited
role memberships and PUBLIC grants, then set the reader connection string via a
secret manager or environment configuration. Never reuse the demo credentials.

The application checks the connection configuration, not the effective privileges
of an arbitrary deployment role. Verify permissions in the target database; this
is not authentication, tenant isolation or parser-level SQL validation.
