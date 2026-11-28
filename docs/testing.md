# Testing

## Test projects

| Project | Type | Tests | External dependency |
| --- | --- | ---: | --- |
| `tests/Domain.UnitTests` | NUnit + Shouldly | 46 | none |
| `tests/Application.UnitTests` | NUnit + Shouldly + Moq | 51 | none |
| `tests/Infrastructure.IntegrationTests` | NUnit + Testcontainers + Respawn | 15 | PostgreSQL 16 container |
| `tests/Web.IntegrationTests` | WebApplicationFactory + Testcontainers | 10 | PostgreSQL 16 container |

Total: **122 tests**, all passing in the latest local run.

## What is covered

- **Domain:** initial state, valid/invalid transitions, completion rules, retry/cancel, requeue after interruption, batch and error creation, Turkish national-id checksum.
- **Application:** upload/retry/cancel handlers, queries, validation rules, background scheduler abstraction, reconciliation, streaming processor (batch boundaries, mid-import cancellation, invalid header cleanup, counters).
- **Infrastructure (real PostgreSQL):** migration, atomic claim, resume row calculation, error streaming, cleanup, COPY insert, batch replay safety, duplicate conflict skipping, concurrent writers, idempotent error writer.
- **Web/Worker end-to-end:** upload → Hangfire enqueue → Worker server → `Completed` with exact customer/batch/error counts; ProblemDetails responses; API key enforcement; health endpoints; streaming error export; proof that the API host registers no Hangfire Server.

PostgreSQL-specific behaviour is never emulated with SQLite or an in-memory provider. Integration tests migrate a disposable real database and reset it between tests.

## Running

```bash
dotnet test HighVolumeDataImport.sln --nologo -v minimal
```

Individual projects can be run for faster feedback:

```bash
dotnet test tests/Domain.UnitTests/Domain.UnitTests.csproj
dotnet test tests/Application.UnitTests/Application.UnitTests.csproj
dotnet test tests/Infrastructure.IntegrationTests/Infrastructure.IntegrationTests.csproj
dotnet test tests/Web.IntegrationTests/HighVolumeDataImport.Web.IntegrationTests.csproj
```

Docker must be running for the integration suites.

## Coverage

Coverage is collected with `coverlet.collector` in CI:

```bash
dotnet test HighVolumeDataImport.sln --no-build \
  --collect:"XPlat Code Coverage" \
  --results-directory artifacts/coverage
```

The generated Cobertura files are uploaded as CI artifacts. Latest measured line coverage: Domain **92.14%**, Application **88.75%**, Infrastructure **89.27%**, Worker **94.92%**, total **78.04%**. Full per-package and branch figures are in [performance.md](performance.md).

## Test isolation notes

- Infrastructure tests use Respawn to reset the public schema while preserving migration history.
- Web tests truncate application tables and clear queued Hangfire jobs before each test; they do not recreate the Hangfire schema, avoiding installer races between hosts.
- CSV fixtures use generated valid Turkish national IDs and Turkish characters to exercise UTF-8 parsing.
