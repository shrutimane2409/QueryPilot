# QueryPilot

[![.NET CI](https://github.com/shrutimane2409/QueryPilot/actions/workflows/dotnet.yml/badge.svg)](https://github.com/shrutimane2409/QueryPilot/actions/workflows/dotnet.yml)

**AI-powered natural language → SQL assistant for PostgreSQL, with a safety-validated
execution pipeline.**

Ask a question in plain English, get back SQL that has passed a deterministic safety
gate before it's ever allowed to touch your database - plus explanations of existing
queries and plain-English diagnosis of PostgreSQL errors.

```
Natural language --> Ollama (Llama 3.2, local) --> SQL --> Safety Validator --> Approved?
                                                                  |
                                                        NO -> blocked, nothing runs
                                                        YES -> PostgreSQL (read-only) -> Results
```

## Why this exists

Anyone can wire an LLM up to `SELECT * FROM ...`. The interesting engineering problem -
and the one this project is actually built to demonstrate - is: **you cannot trust
AI-generated SQL to run unsupervised.** `SqlSafetyValidator` is a deterministic, fully
unit-tested gate that every AI-generated statement must pass before execution; the
execution layer then adds a second, independent defense (`READ ONLY` transactions) on
top of it. See `docs/architecture.md` for the full breakdown.

## Safety boundaries

This is a portfolio prototype, not a production-ready SQL security sandbox. The current validator uses regex screening rather than a PostgreSQL parser. The execution layer uses read-only transactions, a statement timeout and a maximum returned-row count, but these controls do not establish tenant isolation or prevent all expensive queries or disclosure of accessible data. Configure a separate least-privilege database role through `Database__ReadOnlyConnectionString`; query execution now fails closed if that setting is missing or uses the memory-store username. Docker Compose provisions a demo-only reader restricted to `customers` and `orders`. Use synthetic data for demos. The public memory API remains shared and unauthenticated; its contents are included in model context, so do not store confidential data or treat it as user-specific. Outside the Development environment, public memory creation and deletion return HTTP 403, and the UI presents shared memory as read-only. Local Compose binds the API and Ollama ports to loopback; do not expose Development endpoints publicly. This prevents unauthenticated hosted context mutation through these endpoints, not all prompt injection or abuse. Authentication, per-user authorisation, parser-level validation and production abuse controls remain follow-up work. CI also builds the React frontend from the lockfile.

## Tech stack

| Layer | Technology |
|---|---|
| Language / runtime | C# / .NET 8 |
| API | ASP.NET Core Web API |
| AI | Ollama (Llama 3.2, local, default) or OpenAI |
| Database | PostgreSQL (Npgsql + Dapper) |
| Architecture | Clean Architecture (Domain / Application / Infrastructure / Api) |
| Testing | xUnit, Moq, FluentAssertions |
| Containers | Docker + Docker Compose (api + postgres + ollama) |
| CI | GitHub Actions |

## Project structure

```
QueryPilot/
├── src/
│   ├── QueryPilot.Api/              Controllers, middleware, DI wiring, Program.cs
│   ├── QueryPilot.Application/      Interfaces, DTOs, services (incl. SqlSafetyValidator)
│   ├── QueryPilot.Domain/           Entities, enums, exceptions - zero dependencies
│   └── QueryPilot.Infrastructure/   Ollama/OpenAI clients, Postgres access
├── tests/
│   ├── QueryPilot.UnitTests/
│   └── QueryPilot.IntegrationTests/
├── database/                        schema.sql, seed.sql
├── docs/                            architecture.md, api.md, database.md
├── frontend/                        React + TypeScript chat UI (see frontend/README.md)
├── .github/workflows/dotnet.yml
├── docker-compose.yml               postgres + ollama + api
└── QueryPilot.sln
```

## Running locally

### Option A: Docker Compose (everything)

```bash
docker compose up -d
# first run: pulls the llama3.2 model into the ollama container, can take a few minutes
```
API available at `http://localhost:8080`, Swagger at `http://localhost:8080/swagger`.

**Existing volumes:** the new role is initialized automatically only on a fresh PostgreSQL volume. Apply it non-destructively with `docker compose exec -T postgres psql -U querypilot -d querypilot < database/demo-reader.sql` before restarting the API. See [database setup](docs/database.md).

### Option B: API on the host, dependencies in Docker

```bash
docker compose up -d postgres ollama
docker compose exec ollama ollama pull llama3.2   # first time only

dotnet restore QueryPilot.sln
dotnet run --project src/QueryPilot.Api
```
API available at `http://localhost:5080`, Swagger opens automatically.

### Using OpenAI instead of Ollama

Set in `appsettings.Development.json` or environment variables:
```
AI__Provider=OpenAI
AI__OpenAI__ApiKey=sk-...
```

## Try it

```bash
curl -X POST http://localhost:5080/api/query/ask \
  -H "Content-Type: application/json" \
  -d '{"prompt": "Show me all customers from Ireland"}'
```

```bash
curl -X POST http://localhost:5080/api/query/ask \
  -H "Content-Type: application/json" \
  -d '{"prompt": "Delete all customers"}'
# -> { "approved": false, "blockReason": "Blocked keyword(s) detected: DELETE." }
```

## Tests

```bash
dotnet test tests/QueryPilot.UnitTests
docker compose up -d postgres
# If using an existing volume, apply the reader script as above.
# Explicit configuration for the local demo DB (CI supplies its own settings).
Database__ConnectionString='Host=localhost;Port=5432;Database=querypilot;Username=querypilot;Password=postgres' \
Database__ReadOnlyConnectionString='Host=localhost;Port=5432;Database=querypilot;Username=querypilot_reader;Password=querypilot_reader_demo' \
dotnet test tests/QueryPilot.IntegrationTests
```

## Roadmap

- [x] Phase 1 - Safe SQL execution (generation, validation, read-only execution)
- [ ] Phase 2 - React chat frontend wired to `/api/query/ask` (scaffold in `frontend/`)
- [ ] Phase 3 - Conversation memory across turns ("show their orders" referring to the
      previous result set)
- [ ] Phase 4 - Auth, per-user rate limiting, query history


