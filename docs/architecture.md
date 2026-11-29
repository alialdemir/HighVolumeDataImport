# Architecture

## Dependency direction

The solution keeps the Clean Architecture dependency arrow pointing inward:

```text
Web ──┐
Worker ├──▶ Infrastructure ──▶ Application ──▶ Domain
Tests ┘                      └───────────────▶ Shared
```

- **Domain** has no database, CSV, HTTP, or job-queue concerns. `ImportJob` owns its state transitions; invalid transitions throw domain exceptions.
- **Application** defines CQRS commands/queries and ports (`IFileStorage`, `ICsvReader`, `IImportRepository`, `ICustomerBulkImporter`, `IImportErrorWriter`, `IBackgroundJobScheduler`, `IApplicationDbContext`). `ImportProcessor` is the streaming orchestration service.
- **Infrastructure** implements those ports with EF Core/Npgsql, CsvHelper, local filesystem storage, and a Hangfire client. It also hosts the Hangfire job entry point that the Worker invokes.
- **Web** maps minimal API endpoints and configures ProblemDetails, API key, health, OpenAPI/Scalar.
- **Worker** is a separate executable that starts Hangfire Server, owns queue/concurrency configuration, registers the reconciliation recurring job, and exposes a health listener on its own port.

## Two executable hosts

| Host | Project | Hangfire role | Long-running CSV work |
| --- | --- | --- | --- |
| API | `src/backend/Web` | Client (`IBackgroundJobScheduler`) only | No |
| Worker | `src/backend/Worker` | Server (consumer) only | Yes |

`AddInfrastructureServices()` registers the shared storage/client. `AddHangfireServer()` is called exclusively from `src/backend/Worker/Program.cs`. This is verified by `ApiHost_DoesNotRegisterHangfireServer` in the Web integration tests.

Both hosts connect to the same PostgreSQL database for domain data and the Hangfire schema, and to the same persistent `ImportStorage:BasePath` volume for CSV files. Only the `ImportId` is passed as the Hangfire job argument — never file bytes.

## Runtime flow

1. `POST /api/imports` streams the multipart file to shared storage and creates a `Pending` `ImportJob`.
2. The handler calls `HangfireJobScheduler.EnqueueImportAsync`, persisting the Hangfire JobId on the import row.
3. A Worker's Hangfire Server dequeues `ImportProcessingJob.Execute(importId)`.
4. `ImportProcessor` claims the job atomically, streams the CSV, validates rows, accumulates a batch, and flushes through COPY + staging + set-based merge.
5. Progress counters are written once per batch. The API reads them through summary queries.

If enqueueing fails after the job row is committed, a recurring `ImportReconciliationService` finds stale `Pending` imports and requeues them, so no orphaned import remains.

## Cross-cutting concerns

- **Logging:** Serilog in both hosts with an `Application` property (`...API` / `...Worker`), correlation IDs on API requests, and log context enrichment for observability.
- **Health:** API and Worker expose separate `/health` and `/health/ready`; Worker readiness includes database and Hangfire storage checks.
- **Errors:** known exceptions map to RFC 7807 ProblemDetails with the `application/problem+json` media type; unexpected exceptions are logged and returned as a generic 500.
- **Configuration:** `appsettings.json` plus standard environment-variable overrides; no secrets are stored in source control.
- **OpenAPI:** `/openapi/v1.json` and Scalar UI at `/scalar`.

See [worker-architecture.md](worker-architecture.md), [import-flow.md](import-flow.md), and [database-design.md](database-design.md) for details.
