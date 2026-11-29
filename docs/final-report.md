# Final Report — HighVolumeDataImport

All figures below come from actual local runs on 2026-11-28/29. Nothing is estimated. Later additions (management frontend, aggregate stats endpoint and list filters) are called out explicitly where they changed the original measurements.

## 1. Project architecture

14-project .NET 10 solution following Clean Architecture (including the Aspire AppHost and one-shot migration service):

```text
Web (API) ─┐
Worker ────┼──▶ Infrastructure ──▶ Application ──▶ Domain
Tests ─────┘                     └──────────────▶ Shared
```

`Domain` owns state transitions and validation-independent rules; `Application` owns CQRS handlers, ports, and the streaming processor; `Infrastructure` implements ports with EF Core/Npgsql, CsvHelper, filesystem, Hangfire client, and PostgreSQL COPY writers; `Web` maps minimal APIs; `Worker` is an independent executable hosting Hangfire Server. `ServiceDefaults` provides health/OpenTelemetry defaults; `Shared` holds constant names.

## 2. Technologies

.NET 10 (LTS), C# minimal APIs, EF Core 10 + Npgsql, PostgreSQL 16, Hangfire 1.8.25 with Hangfire.PostgreSql 1.21.1, CsvHelper 34.1.0, MediatR, FluentValidation, Serilog.AspNetCore 11.0.0, Scalar/OpenAPI, NUnit + Shouldly + Moq + Testcontainers + Respawn + WebApplicationFactory, .NET Aspire 13.6.5 AppHost, Docker Compose, GitHub Actions.

No Redis was added (no real requirement). The bonus management UI was subsequently implemented with Next.js App Router, Expo Router, Tamagui, Solito navigation, TanStack Query, React Hook Form and Zod (see section 21).

## 3. API / Worker separation

- API registers Hangfire **client** (`IBackgroundJobScheduler`) only; it never consumes jobs.
- Worker registers Hangfire **Server** only; it exposes health endpoints but no import API.
- Integration test `ApiHost_DoesNotRegisterHangfireServer` asserts the API host has no `IBackgroundProcessingServer`.
- Only the `ImportId` crosses the queue; CSV bytes stay in the shared `import-storage` volume.

## 4. Hangfire Client / Server configuration

Shared PostgreSQL storage is registered in `Infrastructure.DependencyInjection`; server registration is exclusively in `src/backend/Worker/Program.cs`. The API enqueues a `Pending` import and persists the Hangfire JobId. An `ImportReconciliationService` recurring job (1-minute interval) requeues stale `Pending` imports if the enqueue failed after commit, so no orphaned job remains. Domain status (`ImportJob.Status`) is authoritative; Hangfire state is an execution detail.

## 5. Queue and concurrency approach

Queues: `imports` (bulk CSV jobs) and `default`, both configurable. Worker settings: `WorkerCount` (default 4), `PollingIntervalSeconds` (5), `MaxConcurrentImports` (4), `InvisibilityTimeoutMinutes` (30). Multiple worker containers share the same storage and can be scaled without restarting the API. Graceful shutdown uses a bounded `ShutdownTimeoutSeconds` and a propagated `CancellationToken`.

## 6. Worker scaling results (measured)

100,000 rows **per worker**, batch size 5,000, one shared PostgreSQL 16 container in Docker Desktop (3.83 GB RAM):

| Workers | Total rows | Total time | Aggregate records/sec | Speedup | Efficiency |
| ------: | ---------: | ---------: | --------------------: | ------: | ---------: |
|       1 |    100,000 |     6.45 s |                15,510 |   1.00× |       100% |
|       2 |    200,000 |     7.34 s |                27,250 |   1.76× |      87.8% |
|       4 |    400,000 |     9.30 s |                43,030 |   2.78× |      69.4% |
|       8 |    800,000 |    15.94 s |                50,175 |   3.24× |      40.4% |

Scaling is sublinear: the shared database/Disk/WAL and connection pool become the bottleneck. Per-worker times stayed within ~0.4 s of each other at 8 workers. Raw JSON: `artifacts/benchmarks/results-100k-w{1,2,4,8}.json`.

## 7. Database design

Tables: `import_jobs` (aggregate root + counters + version token), `import_batches` (unique `(import_job_id, batch_number)`, `start_row`/`end_row` for resume), `import_errors` (unique `(import_job_id, row_number, error_code)`), `customers` (unique `customer_id`, `national_id`, `normalized_email`), plus the Hangfire schema. Foreign keys, purpose-specific indexes, and EF migration `20261128214549_InitialCreate` are in place. Email comparison uses the derived normalized column.

## 8. Concurrency and data consistency

- Atomic claim: conditional `ExecuteUpdateAsync` `Pending → Processing` with a `Version` concurrency token — two workers cannot claim the same import.
- Set-based merge: `NOT EXISTS` on CustomerId / NationalId / normalized Email plus `ON CONFLICT DO NOTHING`; unique constraints are the final authority.
- Idempotent batches and errors via unique keys; replay after crash is safe. Resume skips rows through the last completed batch's `EndRow`.
- Batch transaction covers staging COPY + merge + counters; cancellation is checked before every commit.
- Rejected: global advisory locks (would serialize independent imports) and per-row EF inserts (too slow).

## 9. Unit test results

| Project               | Passed | Failed |
| --------------------- | -----: | -----: |
| Domain.UnitTests      |     46 |      0 |
| Application.UnitTests |     51 |      0 |

**97 unit tests passed.** `dotnet build HighVolumeDataImport.sln` → 0 warnings, 0 errors.

## 10. Integration test results

| Project                                                                              | Passed | Failed |
| ------------------------------------------------------------------------------------ | -----: | -----: |
| Infrastructure.IntegrationTests (real PostgreSQL/Testcontainers/Respawn)             |     15 |      0 |
| Web.IntegrationTests (WebApplicationFactory + Testcontainers, API↔Worker end-to-end) |     13 |      0 |

The three additional Web tests cover the real-PostgreSQL `/api/imports/stats` aggregates, import `search`/`status`/`from`/`to` filters, and customer `search`. **28 integration tests passed. Total: 125/125 passed, 0 failed, 0 skipped.**

## 11. Test coverage (measured)

The coverage snapshot below was captured before the aggregate-stats/list-filter and management-frontend additions; it was not re-measured in this pass.

| Package         |       Line |     Branch |
| --------------- | ---------: | ---------: |
| Application     |     88.75% |     83.70% |
| Domain          |     92.14% |     66.88% |
| Infrastructure  |     89.27% |     56.52% |
| ServiceDefaults |     77.78% |     25.00% |
| Web             |     32.65% |     13.49% |
| Worker          |     94.92% |     50.00% |
| **Total**       | **78.04%** | **47.77%** |

The ≥80% business-rule target is met by Domain (92.14%) and Application (88.75%).

## 12. Row-count performance (measured, 1 worker, batch 5,000)

|      Rows |    Time | Records/sec | Peak working set |  Inserted | Failed | Duplicates |
| --------: | ------: | ----------: | ---------------: | --------: | -----: | ---------: |
|    10,000 |  1.03 s |       9,738 |         151.2 MB |    10,000 |      0 |          0 |
|   100,000 |  6.45 s |      15,510 |         151.1 MB |   100,000 |      0 |          0 |
|   500,000 | 29.41 s |      17,000 |         154.0 MB |   500,000 |      0 |          0 |
| 1,000,000 | 60.27 s |      16,591 |         154.3 MB | 1,000,000 |      0 |          0 |

## 13. Memory usage and processing time

1M rows took **60.27 s** at **16,591 records/sec**. Peak working set rose only 151.2 → 154.3 MB (+2%) for a 100× larger file, confirming that live memory is bounded by the 5,000-row batch. Cumulative managed allocations were 24.3 MB (10K) → 2,024.8 MB (1M) and were reclaimed by GC between batches. CPU utilization and per-batch timing were **not measured**.

## 14. Worker-instance benchmark

See section 6. 1→8 workers raised aggregate throughput from 15,510 to 50,175 records/sec (3.24×) while total processed rows grew from 100K to 800K.

## 15. Security measures

- Upload extension/size/header validation; server-generated storage names; no path traversal from user input.
- Parameterized SQL and binary COPY only; error export escapes CSV fields.
- RFC 7807 ProblemDetails with `application/problem+json`; no stack traces to clients.
- Optional `Security:ApiKey` header check with fixed-time comparison; health endpoints exempt.
- Secrets supplied via environment variables; no credentials in tracked files.
- Verification: repository contains no committed secret and `readme.md` is untracked/ignored.

## 16. Docker and CI/CD status

- `docker build` succeeded for both `src/backend/Web/Dockerfile` (API image) and `src/backend/Worker/Dockerfile` (Worker image).
- `docker compose config` valid; full stack (postgres + api + worker) started successfully. Migrations applied, all four health endpoints returned 200.
- Live end-to-end check in Compose: uploaded a generated 100-row CSV → `202 Accepted` → Worker processed to `Completed` in 0.31 s with `successfulRecords=100`, `failedRecords=0`, `duplicateRecords=0`; `GET /api/customers` returned 100 rows; error export returned `200 text/csv`. Stack was then removed with `docker compose down -v`.
- GitHub Actions `ci.yml`: restore, build, all tests with coverage, test-artifact upload, and separate API/Worker Docker builds. **Verified remotely**: run [46201033909](https://github.com/alialdemir/HighVolumeDataImport/actions/runs/46201033909) completed with `success` on all three jobs (`build-and-test`, `docker (api)`, `docker (worker)`), and the runner logs show the same 46/51/15/10 test results as locally.
- A CodeQL workflow was initially included but removed: SARIF upload fails on a private personal repository because GitHub Advanced Security has not been purchased (API returns `422 Advanced security has not been purchased`). The required CI pipeline is unaffected.

## 17. Aspire local orchestration

- `src/backend/AppHost` starts PostgreSQL 16 (`postgres:16-alpine`, persistent volume), a one-shot `MigrationService`, the API, and the Worker. All process endpoints are dynamically allocated and shown in the Aspire dashboard, so two sessions cannot collide on fixed ports.
- Both app resources call `WaitForCompletion(migrations)`, so the schema is ready before any request or Hangfire job.
- The AppHost injects `ConnectionStrings__HighVolumeDataImportDb` and a shared `artifacts/aspire-uploads` path into Web and Worker. The Worker respects Aspire's `ASPNETCORE_URLS` unless `Worker:HealthUrls` is explicitly set.
- A live AppHost run reached healthy `web` and `worker` resources, applied migrations, and processed a generated 20-row CSV to completion through the dynamic Web URL.
- VS Code F5 uses the committed `.vscode/launch.json` / `tasks.json`; see `docs/aspire.md` and ADR-004. Docker Compose remains the deployment-shaped path.

## 18. Git commit history

16 meaningful commits at the time of writing (`git log --oneline`):

```text
96ab24f chore: initialize clean architecture solution
e9a9c00 feat: add import domain entities and business rules
2e02f74 feat: add application cqrs use cases and streaming processor
1055eae feat: add postgres persistence and csv bulk import infrastructure
18da2d4 feat: add api and independent hangfire worker console
756ee6e test: add domain business rule tests and benchmark harness
c76db5a test: cover application handlers and streaming processor
9ea902a test: verify PostgreSQL migration, claim and COPY writers
3184152 fix: correct CSV header validation and add web integration tests
1d564d4 chore: add docker compose and github actions pipeline
65fe366 docs: document architecture, concurrency, testing and performance
78c3f8d docs: restore source prompt file and scope readme.md ignore to root
fb07094 perf: isolate benchmark keys per worker and sample live working set
e366796 docs: record measured benchmark and coverage results
22482a9 docs: add final measured delivery report
bf073a2 ci: remove unusable codeql workflow and record verified pipeline results
```

A subsequent refactor moves all backend projects under `src/backend/` and adds `src/clients/` for future client applications. A later change adds the Aspire AppHost, one-shot migration service, dynamic ports, and VS Code debug configuration.

Remote: `https://github.com/alialdemir/HighVolumeDataImport.git` (private).

## 19. Self-assessment (88/100)

| Criterion                         | Score | Rationale                                                                                                                                                                                                     |
| --------------------------------- | ----: | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| A. Code quality / Clean Code (20) |    18 | 0 build warnings, no TODO/NotImplemented, consistent style, clear ports; a few long orchestration methods remain.                                                                                             |
| B. Architecture / SOLID (20)      |    18 | Clean Architecture and DIP respected, CQRS, verified API/Worker and Client/Server separation; Domain still references `MediatR.Contracts` (template legacy) and Worker uses the Web SDK for health endpoints. |
| C. SQL / DB optimization (15)     |    13 | COPY + staging + set-based merge, correct constraints/indexes, real migrations; no `EXPLAIN ANALYZE` or PostgreSQL-side timing captured.                                                                      |
| D. Concurrency / consistency (15) |    13 | Atomic claim, version token, unique constraints, idempotent batches, cancellation checks; no dedicated automated graceful-shutdown-in-flight test.                                                            |
| E. Performance / scalability (10) |     9 | Real 1M-row and 1/2/4/8-worker benchmarks; CPU and per-batch latency not measured, constrained local hardware.                                                                                                |
| F. Error handling / security (10) |     8 | ProblemDetails, validation, escaping, optional API key, env secrets; no full authentication/authorization model or container filesystem hardening.                                                            |
| G. Test quality (10)              |     9 | 122/122 passing, real PostgreSQL, concurrency and end-to-end coverage; Web direct line coverage 32.65% (exercised via HTTP tests instead).                                                                    |

## 20. Gaps and possible improvements

1. Native Expo binaries were type-checked and web-exported, but no iOS/Android simulator or device build was run in this environment. Browser E2E coverage is limited to build output and dev-server startup; no Playwright assertion runs against a live API.
2. CPU usage, per-batch duration, and PostgreSQL-side query timing not captured by the harness.
3. Graceful shutdown with an actually in-flight batch is implemented but not covered by an automated test.
4. Code scanning (CodeQL) is not active because GitHub Advanced Security is not licensed for this private personal repository; the analysis workflow was removed rather than left permanently failing.
5. Root `README.md` cannot coexist with the protected `readme.md` on this case-insensitive macOS volume; the project README is committed as `docs/README.md`. This is intentional to guarantee the requirement file is never committed.
6. Benchmarks ran in Docker Desktop with 3.83 GB RAM; production sizing needs re-measurement on target hardware.
7. Authentication is optional defense-in-depth only; a real identity/authorization model would be needed for multi-tenant exposure.

## 21. Frontend management panels

Both client apps now expose the same six management screens through shared code in `src/clients/packages/app`:

| Screen         | Next.js route          | Expo route             |
| -------------- | ---------------------- | ---------------------- |
| Dashboard      | `/`                    | `/`                    |
| CSV upload     | `/imports/upload`      | `/imports/upload`      |
| Import history | `/imports`             | `/imports`             |
| Import detail  | `/imports/[id]`        | `/imports/[id]`        |
| Error report   | `/imports/[id]/errors` | `/imports/[id]/errors` |
| Customers      | `/customers`           | `/customers`           |

Implementation details:

- UI is Tamagui (`@my/ui`) throughout; navigation uses the existing Solito/Expo Router/Next App Router setup. No Tailwind/NativeWind was added.
- A centralized `ApiClient` and TanStack Query hooks consume the real backend: aggregate stats, filtered import list, import detail/summary/errors, CSV error export, multipart upload (`file`), retry, cancel, customer list and customer detail. No mock data or invented counters are used.
- API URLs come from `NEXT_PUBLIC_API_URL` / `EXPO_PUBLIC_API_URL` with the standalone Web default `http://localhost:64430`; optional `NEXT_PUBLIC_API_KEY` / `EXPO_PUBLIC_API_KEY` are sent as `X-Api-Key`. Example files are committed for both apps.
- Uploads are validated client-side (`.csv`, non-empty, 512 MiB limit) and then posted as `FormData`. Web uses a file input plus drag/drop; native uses `expo-document-picker`.
- Error CSV export uses a browser object URL on web and `expo-file-system` + `expo-sharing` on native. Personal data is masked in the customer list and raw error rows are hidden behind an explicit toggle.
- Loading, success, empty and error states are implemented on every data screen; active imports poll every two seconds. Dark/light mode uses the existing Tamagui theme switch.
- The backend was extended with `GET /api/imports/stats` and `search`/`from`/`to` on `GET /api/imports` plus `search` on `GET /api/customers`, so the screens are backed by real aggregates and filters rather than frontend approximations.

Verification after these additions:

- `dotnet build HighVolumeDataImport.sln`: 0 warnings, 0 errors.
- `dotnet test HighVolumeDataImport.sln`: 125/125 passed (46 domain, 51 application, 15 infrastructure integration, 13 web integration).
- `yarn typecheck`: shared package, Next app and Expo app all passed.
- `yarn lint`: Biome check passed for 55 files.
- `yarn test`: 10/10 frontend tests passed (API client/helpers, Next build route assertions, Next dev-server startup).
- `yarn web:prod`: Next 16 production build passed with `typescript.ignoreBuildErrors: false`; all six management routes are present.
- `expo export --platform web`: succeeded; only informational Tamagui/Zeego warnings were emitted. Native simulator/device packaging was not run, as noted in section 20.
