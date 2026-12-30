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
                 block + reasons        IQueryExecutionService.ExecuteAsync()
                                                    |
                                              separate reader role,
                                              read-only txn, row cap,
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

It approves remaining statements and attempts to add a default `LIMIT` when none is detected. This regex/statement-splitting approach is a heuristic, not exhaustive PostgreSQL syntax or semantic validation. The execution layer separately caps returned rows. `/api/query/ask` represents blocked queries as HTTP 200 with `Approved=false`; `/api/query/execute` returns 403 for blocked inputs.

`QueryRepository` (`Infrastructure/Database/QueryRepository.cs`) adds a second, independent layer
of defense at execution time: it opens an explicit `READ ONLY` transaction, sets a timeout,
caps returned rows, and rolls it back. A separate configured reader username is required;
there is no fallback to the connection used by the memory store. The demo reader can only
select from `customers` and `orders`. Verify effective privileges before connecting a deployment;
a distinct username alone does not establish least privilege or tenant isolation. See
[database setup](database.md).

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
