# QueryPilot API Reference

Base URL (local): `http://localhost:5080` (or `http://localhost:8080` via Docker).
Interactive docs at `/swagger` when running in Development.

## Query

### `POST /api/query/generate`
Generate SQL from a prompt. Does **not** execute it.

```json
// Request
{ "prompt": "Show customers who placed more than 5 orders last month", "tables": null }

// Response 200
{ "sql": "SELECT c.id, c.name, COUNT(o.id) ...", "warning": null, "generatedAt": "..." }
```

### `POST /api/query/ask`
The full safe pipeline: generate -> validate -> (if approved) execute -> return results.

```json
// Request
{ "prompt": "Show me all customers from Ireland", "dryRun": false }

// Response 200 (approved)
{
  "sql": "SELECT * FROM customers WHERE country = 'Ireland'\nLIMIT 500",
  "approved": true,
  "blockReason": null,
  "result": {
    "columns": ["id", "name", "email", "country", "created_at"],
    "rows": [ { "id": 1, "name": "Alice Johnson", "country": "Ireland", "...": "..." } ],
    "rowCount": 1,
    "truncated": false,
    "executionTimeMs": 4
  }
}

// Response 200 (blocked)
{
  "sql": "DROP TABLE customers",
  "approved": false,
  "blockReason": "Blocked keyword(s) detected: DROP.",
  "result": null
}
```

### `POST /api/query/execute`
Run a caller-supplied SQL string through the same safety pipeline (no AI call). Useful for a
frontend's "Execute" button after the user has reviewed/edited generated SQL.

```json
{ "sql": "SELECT * FROM customers WHERE country = 'Ireland'" }
```
Response shape matches `result` above.

### `POST /api/query/explain`
```json
// Request
{ "sql": "SELECT * FROM orders WHERE created_at > NOW() - INTERVAL '30 days';" }

// Response 200
{ "summary": "Retrieves all orders created in the last 30 days.", "steps": ["1. FROM orders ...", "2. WHERE ..."] }
```

### `POST /api/query/explain-error`
```json
// Request
{ "error": "column \"user_name\" does not exist", "sql": null }

// Response 200
{
  "explanation": "The query references a column that doesn't exist on the table.",
  "suggestedFixes": ["1. Check the table schema.", "2. Use the correct column name."],
  "suggestedSql": "SELECT column_name FROM information_schema.columns WHERE table_name = 'users';"
}
```

## Memory

This prototype's memory entries are shared across callers. These endpoints are not authenticated or tenant-scoped, and entries can be included in prompts sent to the configured AI provider. Only synthetic demo context belongs here. A public deployment with real data requires authentication, authorization and tenant-scoped memory before exposing these routes.

| Method | Path | Description |
|---|---|---|
| POST | `/api/memory` | Create a memory entry |
| GET | `/api/memory` | List all entries |
| GET | `/api/memory/search?term=...` | Search entries |
| DELETE | `/api/memory/{id}` | Delete an entry |

## Errors

All errors share a consistent JSON shape, set by `ExceptionHandlingMiddleware`:

```json
{ "error": "unsafe_sql", "message": "...", "details": { "reasons": ["..."] } }
```

| HTTP | `error` code | Cause |
|---|---|---|
| 400 | `query_pilot_error` | Validation failure, bad request shape |
| 403 | `unsafe_sql` | SQL blocked by the safety validator |
| 404 | `query_pilot_error` | Resource not found (e.g. memory entry) |
| 422 | `query_pilot_error` | PostgreSQL rejected an approved query |
| 502 | `query_pilot_error` | AI provider failed |
| 503 | `query_pilot_error` | Database unreachable |
| 500 | `internal_error` | Unexpected error |
