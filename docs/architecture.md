# QueryPilot Architecture

## Layers (Clean Architecture)

```
QueryPilot.Domain          <- entities, enums, exceptions. No dependencies.
QueryPilot.Application     <- interfaces, DTOs, orchestration/business logic. Depends on Domain only.
QueryPilot.Infrastructure  <- AI providers, PostgreSQL access. Depends on Application.
QueryPilot.Api             <- controllers, DI wiring, HTTP concerns. Depends on Application + Infrastructure.
```

Dependencies only ever point inward. `Application` never references `Infrastructure` or `Api` -
it depends purely on the interfaces it defines (`IAIService`, `IDatabaseService`,
`IMemoryRepository`, ...), which `Infrastructure` implements. This is what lets the AI
provider be swapped (Ollama <-> OpenAI) or the persistence swapped (Postgres <-> anything else)
without touching business logic.

## The Safe SQL Engine (Phase 1)

The whole point of Phase 1 is: **AI-generated SQL is never trusted blindly.**

```
prompt --> IQueryService (AI) --> raw SQL
                                     |
                                     v
                          ISqlSafetyValidator.Validate()
                                     |
                        +------------+------------+
                        |                         |
                    Blocked                    Approved
                        |                         |
                 403 + reasons          IQueryExecutionService.ExecuteAsync()
                                                    |
                                              read-only txn, row limit,
                                              statement timeout
                                                    |
                                                 results
```

`SafeQueryOrchestrationService` (`Application/Services/SafeQueryOrchestrationService.cs`) wires
this together and is the only thing the API's `/api/query/ask` endpoint calls.

`SqlSafetyValidator` (`Application/Services/SqlSafetyValidator.cs`) is pure, synchronous, and has
no I/O - it can be unit tested exhaustively (see `tests/QueryPilot.UnitTests/SqlSafetyValidatorTests.cs`).
It rejects anything that:
- isn't a single statement (blocks statement stacking via `;`),
- contains SQL comments (a common obfuscation vector),
- doesn't start with `SELECT` or `WITH`,
- contains any DDL/DML/administrative keyword, anywhere in the statement.

It approves everything else, but auto-appends a `LIMIT` if the query doesn't already have one.

`QueryRepository` (`Infrastructure/Database/QueryRepository.cs`) adds a second, independent layer
of defense at execution time: it opens an explicit `READ ONLY` transaction and always rolls it
back, so even a statement that somehow slipped past the validator cannot commit a mutation.
In production, point `Database:ReadOnlyConnectionString` at a Postgres role that only has
`SELECT` grants (see the commented-out role setup at the bottom of `database/schema.sql`) for a
third, database-enforced layer.

## AI providers

`AIServiceFactory` (`Infrastructure/AI/AIServiceFactory.cs`) resolves `IAIService` at request
time based on `AI:Provider` in configuration:

- **Ollama** (default): calls a local Ollama instance's `/api/generate` endpoint. No API key,
  no external network call, works fully offline once the model is pulled.
- **OpenAI**: calls the Chat Completions API. Requires `AI:OpenAI:ApiKey`.

Adding a third provider means implementing `IAIService` and adding one case to the factory -
nothing else in the app changes.

## Request flow example

```
POST /api/query/ask
{ "prompt": "Show me all customers from Ireland" }

  -> QueryService.GenerateSqlAsync
       -> DatabaseService.GetSchemaDescriptionAsync (reads information_schema)
       -> MemoryService.GetAllAsync (stored context)
       -> IAIService.CompleteAsync (Ollama or OpenAI)
     = "SELECT * FROM customers WHERE country = 'Ireland'"

  -> SqlSafetyValidator.Validate
     = Approved, LIMIT 500 appended

  -> QueryRepository.ExecuteAsync (read-only transaction, row-limited, timed out)
     = { columns: [...], rows: [...], rowCount: 1 }
```
