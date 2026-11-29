# HighVolumeDataImport

High-volume CSV import platform built with .NET 10, Clean Architecture, ASP.NET Core minimal APIs, PostgreSQL, and an independent Hangfire worker. The API only accepts uploads, records jobs, enqueues Hangfire work, and exposes progress/error queries. All CSV parsing and database writes happen in a separately deployable worker process.

## Architecture at a glance

```text
Client ──POST /api/imports──▶ API ──enqueue ImportId──▶ PostgreSQL (Hangfire storage)
                                │                              │
                                └──ImportJob + file──▶ shared   │
                                    storage volume              ▼
                                                          Worker process(es)
                                                          CSV stream → validate →
                                                          batch → COPY → staging →
                                                          set-based merge → customers
```

Projects:

| Project                        | Responsibility                                                                 |
| ------------------------------ | ------------------------------------------------------------------------------ |
| `src/backend/Domain`           | Entities, enums, state machine, validation-independent business rules.         |
| `src/backend/Application`      | CQRS commands/queries, streaming processor, port interfaces.                   |
| `src/backend/Infrastructure`   | EF Core, PostgreSQL COPY writer, CSV/file adapters, Hangfire client.           |
| `src/backend/Web`              | HTTP API, ProblemDetails, OpenAPI/Scalar, optional API key.                    |
| `src/backend/Worker`           | Executable Hangfire Server, queues, concurrency, health endpoints.             |
| `src/backend/MigrationService` | One-shot EF Core migration runner used by Aspire before Web/Worker start.      |
| `src/backend/AppHost`          | Aspire orchestrator for PostgreSQL, migrations, Web, and Worker.               |
| `src/backend/ServiceDefaults`  | OpenTelemetry and health/resilience defaults.                                  |
| `src/backend/Shared`           | Shared constant names.                                                         |
| `src/clients`                  | Reserved for future client applications (currently empty).                     |
| `tests/*`                      | Domain/application unit tests and real PostgreSQL/WebApplicationFactory tests. |
| `benchmarks/*`                 | CSV generator and measured throughput/scaling harness.                         |

All backend projects live under `src/backend/`; client applications will live under `src/clients/`.

The Hangfire **Server** is registered only in `src/backend/Worker/Program.cs`. The API registers a Hangfire **client** through `IBackgroundJobScheduler` and never consumes jobs.

## Prerequisites

- .NET 10 SDK (see `global.json`)
- Docker with Compose v2 (for PostgreSQL and integration tests)
- `dotnet-ef` for applying migrations locally:
  ```bash
  dotnet tool install --global dotnet-ef --version 10.*
  ```

## Local development with Aspire (recommended)

```bash
aspire run
# or: dotnet run --project src/backend/AppHost/HighVolumeDataImport.AppHost.csproj --launch-profile http
```

Aspire starts PostgreSQL, applies migrations, then starts the API at
`http://localhost:64430` and the Worker (URL shown in the dashboard). The
dashboard opens at `http://localhost:15888`. VS Code users can press F5 with the
committed **Aspire AppHost (http)** configuration. See [docs/aspire.md](aspire.md)
for resource details and the dashboard workflow.

## Local development (without Aspire or Docker Compose)

```bash
dotnet restore HighVolumeDataImport.sln
dotnet build HighVolumeDataImport.sln --nologo -v minimal

# Point both apps at your PostgreSQL instance.
export ConnectionStrings__HighVolumeDataImportDb="Host=localhost;Port=5432;Database=highvolume;Username=postgres;Password=postgres;Maximum Pool Size=20"

dotnet ef database update \
  --project src/backend/Infrastructure/Infrastructure.csproj \
  --startup-project src/backend/Web/Web.csproj

dotnet run --project src/backend/Web         # http://localhost:64430 (API + Scalar at /scalar)
dotnet run --project src/backend/Worker      # http://localhost:8081 (health only)
```

Run more workers with different concurrency/queue settings via environment variables:

```bash
Hangfire__WorkerCount=8 Hangfire__Queues__0=imports dotnet run --project src/backend/Worker
```

## Docker Compose

```bash
# Apply migrations first (the apps do not implicitly migrate on startup).
dotnet ef database update \
  --project src/backend/Infrastructure/Infrastructure.csproj \
  --startup-project src/backend/Web/Web.csproj

docker compose up --build
docker compose up --build --scale worker=4
```

Services:

- `api` on `http://localhost:8080`, Scalar UI at `/scalar`
- `worker` health on an ephemeral host port (`docker compose port worker 8081`)
- `postgres` on `localhost:5432`
- `import-storage` named volume shared by API and Worker at `/uploads`

Set `API_KEY` in the environment to require `X-Api-Key` on `/api/*` routes. Health endpoints remain unauthenticated for probes.

## API

| Method | Route                                         | Purpose                                                       |
| ------ | --------------------------------------------- | ------------------------------------------------------------- |
| `POST` | `/api/imports`                                | Multipart CSV upload; returns `202 Accepted` with `importId`. |
| `GET`  | `/api/imports?page=1&pageSize=50&status=1`    | List imports.                                                 |
| `GET`  | `/api/imports/{id}`                           | Import details.                                               |
| `GET`  | `/api/imports/{id}/summary`                   | Counters, duration, records/sec, progress.                    |
| `GET`  | `/api/imports/{id}/errors?page=1&pageSize=50` | Paginated row errors.                                         |
| `GET`  | `/api/imports/{id}/errors/export`             | Streaming CSV error report.                                   |
| `POST` | `/api/imports/{id}/retry`                     | Requeue a failed/cancelled/partial import.                    |
| `POST` | `/api/imports/{id}/cancel`                    | Release the job and stop before the next batch commit.        |
| `GET`  | `/api/customers?page=1&pageSize=50`           | Imported customers.                                           |
| `GET`  | `/api/customers/{customerId}`                 | Customer by business key.                                     |
| `GET`  | `/health`, `/health/ready`                    | API liveness/readiness.                                       |
| `GET`  | `http://worker:8081/health`, `/health/ready`  | Worker liveness/readiness.                                    |

Example upload:

```bash
curl -i -F "file=@customers.csv" http://localhost:8080/api/imports
```

CSV columns (header names are normalized before validation, so e.g. `Customer ID` and `customerid` are equivalent):

```text
Customer ID,First Name,Last Name,National ID,Email,Phone,Birth Date,Created Date
```

Detailed endpoint contracts are in [docs/api-documentation.md](docs/api-documentation.md).

## Configuration

| Setting                                    | Default                                             | Notes                                                                                                |
| ------------------------------------------ | --------------------------------------------------- | ---------------------------------------------------------------------------------------------------- |
| `ConnectionStrings:HighVolumeDataImportDb` | Docker host                                         | Shared by API and Worker; also holds Hangfire schema.                                                |
| `ImportStorage:BasePath`                   | `uploads`                                           | Shared, persistent volume visible to both processes.                                                 |
| `ImportProcessing:BatchSize`               | `5000`                                              | Rows per COPY/merge transaction.                                                                     |
| `ImportProcessing:MaxConcurrentImports`    | `4`                                                 | In-process import concurrency cap.                                                                   |
| `ImportProcessing:MaxFileSizeBytes`        | `536870912`                                         | Upload limit (512 MiB).                                                                              |
| `Hangfire:QueueName`                       | `imports`                                           | Queue used for enqueue and reconciliation.                                                           |
| `Hangfire:Queues`                          | `imports`, `default`                                | Queues consumed by the Worker.                                                                       |
| `Hangfire:WorkerCount`                     | `4`                                                 | Hangfire worker threads per process.                                                                 |
| `Hangfire:PollingIntervalSeconds`          | `5`                                                 | Queue poll interval.                                                                                 |
| `Hangfire:InvisibilityTimeoutMinutes`      | `30`                                                | Timeout before an interrupted job is requeued.                                                       |
| `Worker:HealthUrls`                        | unset (launch profile uses `http://localhost:8081`) | Optional override for the separate worker health listener; Aspire injects `ASPNETCORE_URLS` instead. |
| `Worker:ShutdownTimeoutSeconds`            | `30`                                                | Grace period for in-flight batches.                                                                  |
| `Security:ApiKey`                          | unset                                               | When set, API requests require `X-Api-Key`.                                                          |

Every setting can be overridden with the standard `Section__Key` environment variable form.

## Testing

```bash
dotnet test HighVolumeDataImport.sln --nologo -v minimal
```

Unit tests use NUnit/Shouldly/Moq. Infrastructure and Web integration tests start real PostgreSQL Testcontainers and use Respawn or explicit reset between tests; no PostgreSQL behaviour is simulated with SQLite. Detailed scope and measured results are in [docs/testing.md](docs/testing.md).

## Benchmarks

```bash
dotnet run --project benchmarks/HighVolumeDataImport.Benchmarks -- \
  generate --rows 1000000 --output artifacts/benchmarks/customers-1m.csv

dotnet run --project benchmarks/HighVolumeDataImport.Benchmarks -- \
  run --rows 100000 --workers 4 --batch-size 5000 \
      --output artifacts/benchmarks/results-4w.json
```

`--rows` is the row count **per worker scenario**; `--workers N` runs N independent imports concurrently. Measurements are written as JSON. See [docs/performance.md](docs/performance.md) for the recorded runs.

## Documentation

- [Architecture](docs/architecture.md)
- [Database design](docs/database-design.md)
- [Import flow](docs/import-flow.md)
- [Worker architecture](docs/worker-architecture.md)
- [Concurrency and scaling](docs/concurrency-and-scaling.md)
- [Performance](docs/performance.md)
- [Testing](docs/testing.md)
- [API documentation](docs/api-documentation.md)
- [Architecture decisions](docs/decisions/)

## Security notes

- Uploads are validated by extension, size, and CSV header; stored names are generated server-side.
- Error export escapes CSV fields; SQL is parameterized and bulk writes use binary COPY, never string concatenation.
- Exceptions are translated to RFC 7807 ProblemDetails; unexpected errors are logged but never returned with stack traces.
- Secrets are supplied through environment variables and are not committed.
- The optional API key check uses a fixed-time comparison and does not protect health probes.
