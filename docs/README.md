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

All backend projects live under `src/backend/` and client applications under `src/clients/`.

The Hangfire **Server** is registered only in `src/backend/Worker/Program.cs`. The API registers a Hangfire **client** through `IBackgroundJobScheduler` and never consumes jobs.

## Design decisions

### Domain-driven design and process boundaries

Business rules — import state transitions, customer masking and statistics deltas — live in the framework-independent [Domain](https://github.com/alialdemir/HighVolumeDataImport/tree/main/src/backend/Domain). Use cases and ports live in [Application](https://github.com/alialdemir/HighVolumeDataImport/tree/main/src/backend/Application); EF Core/Npgsql, CsvHelper, Hangfire and PostgreSQL COPY adapters live in [Infrastructure](https://github.com/alialdemir/HighVolumeDataImport/tree/main/src/backend/Infrastructure). [Web](https://github.com/alialdemir/HighVolumeDataImport/tree/main/src/backend/Web) is a thin HTTP API and [Worker](https://github.com/alialdemir/HighVolumeDataImport/tree/main/src/backend/Worker) is a separate executable hosting the Hangfire server. Domain tables and Hangfire storage share PostgreSQL, while uploaded CSVs stay in a volume mounted by both processes ([ADR-002](https://github.com/alialdemir/HighVolumeDataImport/blob/main/docs/decisions/ADR-002-Separate-Worker-Process.md)). This keeps rules independent of frameworks and lets the API and workers scale independently.

### Dashboard statistics written during import

The dashboard reads a single per-user row in `import_statistics` instead of aggregating `import_jobs` on every request. A fixed `local-user` id models the logged-in user until real authentication is added. [ImportStatisticsWriter](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Infrastructure/Data/ImportStatisticsWriter.cs) applies counter deltas on upload, on every 5,000-row batch commit, on completion, retry and cancellation; a `SemaphoreSlim` serializes the read-modify-write and the [migration](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Infrastructure/Data/Migrations/20261129111340_AddImportStatistics.cs) backfills existing data. See also the [entity](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Domain/Entities/ImportStatistics.cs), [processor](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Application/Imports/Services/ImportProcessor.cs) and [query](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Application/Imports/Queries/GetImportStats/GetImportStatsQuery.cs).

### KVKK-safe customer fields stored at import time

[Customer.Create](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Domain/Entities/Customer.cs) computes `DisplayNationalId`, `DisplayEmail` and `DisplayPhone` while CSV rows are imported and persists them with the record. The API returns those stored values ([mapping](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Application/Imports/ImportMappings.cs)) instead of masking on every request; raw values remain only for uniqueness and search. The [migration](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Infrastructure/Data/Migrations/20261129104848_AddCustomerDisplayColumns.cs) backfills existing rows.

### Streaming CSV and bounded memory

[ICsvReader](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Application/Common/Interfaces/ICsvReader.cs) and [CsvHelperReader](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Infrastructure/Csv/CsvHelperReader.cs) yield one row at a time via `IAsyncEnumerable`; [ImportProcessor](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Application/Imports/Services/ImportProcessor.cs) flushes 5,000-row batches through PostgreSQL binary `COPY` into a staging table and a set-based merge ([writer](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Infrastructure/Data/BulkImport/PostgresCustomerBulkImporter.cs)), so live memory is bounded by the batch size. Measured: 1M rows in 60.27 s at 16,591 records/s, with peak working set rising only from 151.2 to 154.3 MB (+2% for a 100× larger file); 1 → 8 workers raised throughput from 15,510 to 50,175 records/s (3.24×), with the shared database/WAL/connection pool as the bottleneck ([results](https://github.com/alialdemir/HighVolumeDataImport/blob/main/docs/performance.md)).

Atomic `Pending → Processing` claims with a version token, unique keys for idempotent batches and errors, resume from the last committed batch, cancellation before each commit and RFC 7807 ProblemDetails keep concurrent imports consistent ([details](https://github.com/alialdemir/HighVolumeDataImport/blob/main/docs/concurrency-and-scaling.md)). The solution builds with 0 warnings and 125/125 tests pass.

### Hangfire worker as a separate console app

The API only enqueues jobs; the Hangfire server lives exclusively in a standalone console-hosted [worker](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Worker/Program.cs). Because the consumer is a small executable with its own health endpoints and graceful shutdown, it starts quickly and scales as extra Kubernetes pods without restarting or scaling the API. Pods coordinate through shared PostgreSQL Hangfire storage and the `imports` queue ([scheduler](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Infrastructure/Jobs/HangfireJobScheduler.cs), [job entry point](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Infrastructure/Jobs/ImportProcessingJob.cs)); `docker compose up --build --scale worker=4` demonstrates the same model locally ([Dockerfile](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Worker/Dockerfile)).

### One Tamagui codebase for web, Android and iOS

Shared screens and components in [packages/app](https://github.com/alialdemir/HighVolumeDataImport/tree/main/src/clients/packages/app) and [packages/ui](https://github.com/alialdemir/HighVolumeDataImport/tree/main/src/clients/packages/ui) are rendered by the Next.js [web app](https://github.com/alialdemir/HighVolumeDataImport/tree/main/src/clients/apps/next) and the Expo [iOS/Android app](https://github.com/alialdemir/HighVolumeDataImport/tree/main/src/clients/apps/expo) with a single [Tamagui config](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/clients/packages/config/src/tamagui.config.ts). Thin route layers call the same screens, while `.web` / `.native` files isolate platform-specific upload and file sharing. Dashboard, CSV upload, import history, import detail, error report and customers are implemented once for all three platforms.

## Screenshots

| Web | Mobile |
| --- | --- |
| [![Web: CSV upload](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/web/01-csv-upload.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/web/01-csv-upload.jpeg)<br>CSV upload | [![Mobile: CSV upload (Turkish)](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/mobile/01-csv-upload-turkish.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/mobile/01-csv-upload-turkish.jpeg)<br>CSV upload (Turkish) |
| [![Web: dashboard summary](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/web/02-dashboard-summary.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/web/02-dashboard-summary.jpeg)<br>Dashboard summary | [![Mobile: dashboard summary](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/mobile/02-dashboard-summary.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/mobile/02-dashboard-summary.jpeg)<br>Dashboard summary |
| [![Web: import history](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/web/03-import-history.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/web/03-import-history.jpeg)<br>Import history | [![Mobile: CSV upload (English)](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/mobile/03-csv-upload-english.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/mobile/03-csv-upload-english.jpeg)<br>CSV upload (English) |
| [![Web: customers list](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/web/04-customers-list.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/web/04-customers-list.jpeg)<br>Customers list | [![Mobile: import history](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/mobile/04-import-history.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/mobile/04-import-history.jpeg)<br>Import history |
| [![Web: customer details](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/web/05-customer-details.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/web/05-customer-details.jpeg)<br>Customer details | [![Mobile: customers list](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/mobile/05-customers-list.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/mobile/05-customers-list.jpeg)<br>Customers list |
| [![Web: import details](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/web/06-import-details.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/web/06-import-details.jpeg)<br>Import details | [![Mobile: customer details](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/mobile/06-customer-details.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/mobile/06-customer-details.jpeg)<br>Customer details |
| [![Web: error report](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/web/07-error-report.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/web/07-error-report.jpeg)<br>Error report | [![Mobile: import details](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/mobile/07-import-details.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/mobile/07-import-details.jpeg)<br>Import details |
|  | [![Mobile: error report](https://raw.githubusercontent.com/alialdemir/HighVolumeDataImport/main/screenshot/mobile/08-error-report.jpeg)](https://github.com/alialdemir/HighVolumeDataImport/blob/main/screenshot/mobile/08-error-report.jpeg)<br>Error report |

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

## CI/CD and versioning

[ci.yml](https://github.com/alialdemir/HighVolumeDataImport/blob/main/.github/workflows/ci.yml) detects changed projects and runs only the relevant quality gates: Gitleaks secret scanning, Release build, tests with coverage and `dotnet format` for .NET, plus Tamagui check, Biome lint, type checking, Vitest, Next production build and Expo web export for clients. A Trivy scan checks both images before they are pushed to `ghcr.io` as `highvolume-data-import-api` and `highvolume-data-import-worker`. Versions are semantic patch bumps from the highest `v*` tag (starting at `1.0.0`); pushes publish the git tag, `<version>` and `latest`. Migrations are applied by Aspire or manually, not by CI ([API Dockerfile](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Web/Dockerfile), [Worker Dockerfile](https://github.com/alialdemir/HighVolumeDataImport/blob/main/src/backend/Worker/Dockerfile)).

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
- [Sample CSV files](https://github.com/alialdemir/HighVolumeDataImport/tree/main/docs/samples) — valid and error-scenario fixtures; see the [scenario table](https://github.com/alialdemir/HighVolumeDataImport/blob/main/docs/samples/README.md).

## Security notes

- Uploads are validated by extension, size, and CSV header; stored names are generated server-side.
- Error export escapes CSV fields; SQL is parameterized and bulk writes use binary COPY, never string concatenation.
- Exceptions are translated to RFC 7807 ProblemDetails; unexpected errors are logged but never returned with stack traces.
- Secrets are supplied through environment variables and are not committed.
- The optional API key check uses a fixed-time comparison and does not protect health probes.
