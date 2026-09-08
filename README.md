# QueryPilot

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
docker compose up -d postgres && dotnet test tests/QueryPilot.IntegrationTests
```

## Roadmap

- [x] Phase 1 - Safe SQL execution (generation, validation, read-only execution)
- [ ] Phase 2 - React chat frontend wired to `/api/query/ask` (scaffold in `frontend/`)
- [ ] Phase 3 - Conversation memory across turns ("show their orders" referring to the
      previous result set)
- [ ] Phase 4 - Auth, per-user rate limiting, query history

## Attribution

Architecture and feature set inspired by
[AjinkyaTaranekar/ai_toolkit](https://github.com/AjinkyaTaranekar/ai_toolkit) (C++ /
PostgreSQL extension). QueryPilot is an independent reimplementation in C#/.NET with its
own architecture, API design, safety layer, and test suite - not a direct port.
