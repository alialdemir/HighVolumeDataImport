# Local orchestration with .NET Aspire

The repository includes a C# AppHost under `src/backend/AppHost`. It starts the
same three pieces as `docker compose`, but as developer processes plus a
containerized PostgreSQL instance:

| Aspire resource | Implementation | Endpoint |
| --- | --- | --- |
| `postgres` | PostgreSQL 16 (`postgres:16-alpine`) with the `highvolume-aspire-data` volume | dynamic (dashboard) |
| `migrations` | `src/backend/MigrationService`, one-shot EF Core migration runner | none |
| `web` | `src/backend/Web` API | dynamic (dashboard; Scalar at `/scalar`) |
| `worker` | `src/backend/Worker` Hangfire Server | dynamic (dashboard; `/health`) |

All endpoints are allocated dynamically by Aspire. The dashboard prints the
live Web and Worker URLs, so two AppHost sessions (for example a CLI run and an
F5 debug run) cannot collide on fixed ports. The PostgreSQL image is pinned to
the same `16-alpine` tag used by `docker-compose.yml`; no registry pull is
needed when that image is already cached locally.

`web` and `worker` both call `WaitForCompletion(migrations)`, so the database
schema exists before any upload or job can be processed. Both receive the
AppHost-generated `ConnectionStrings__HighVolumeDataImportDb` and a shared
`artifacts/aspire-uploads` directory through `ImportStorage__BasePath`.

## Prerequisites

- .NET 10 SDK (see `global.json`)
- Docker (Aspire starts PostgreSQL as a container)
- Aspire CLI — already pinned by `Aspire.AppHost.Sdk/13.6.5` in the AppHost project;
  `aspire --version` should report 13.6.5 or later. The AppHost package is the
  patched 13.6.5 release (CVE-2026-120006).

## Run from the CLI

The root `aspire.config.json` points at the AppHost, so either of these works:

```bash
aspire run

dotnet run --project src/backend/AppHost/HighVolumeDataImport.AppHost.csproj \
  --launch-profile http
```

Open the dashboard URL printed in the terminal. Wait until `migrations` shows
**Finished** and `web`/`worker` are healthy, then copy the Web and Worker URLs
from the dashboard resource table.

## Run/debug from VS Code

1. Install the recommended **C# Dev Kit** and **Aspire** extensions (see
   `.vscode/extensions.json`; the dev container installs them automatically).
2. Press <kbd>F5</kbd> with the **Aspire AppHost (http)** configuration selected.
   The build task compiles the AppHost and its referenced projects first.
3. The dashboard opens automatically. Breakpoints in `Web`, `Worker`, and
   `MigrationService` are hit through the Aspire/C# debug integration.

The launch configuration uses the `http` profile with
`ASPIRE_ALLOW_UNSECURED_TRANSPORT=true`, so no HTTPS developer certificate is
required for local debugging. The AppHost and dashboard also use dynamic ports.

## Smoke test

Substitute the Web and Worker URLs shown in the dashboard:

```bash
curl "$WEB_URL/health"
curl "$WORKER_URL/health"

curl -F "file=@customers.csv" "$WEB_URL/api/imports"
curl "$WEB_URL/api/imports/{importId}/summary"
```

Standalone `dotnet run --project src/backend/Web` and
`dotnet run --project src/backend/Worker` still use the fixed development ports
`5145` and `8081` from their own launch profiles. Those profiles are ignored by
the AppHost, which is why Aspire runs are conflict-free.

## Relationship to Docker Compose

`docker compose up --build` remains the deployment-shaped path: it builds the
API and Worker images, shares the `import-storage` volume, and expects
migrations to be applied beforehand. Aspire is the developer loop: one command
starts the database, applies migrations, and launches both processes with
matching configuration. Stop the Aspire session before starting Compose so the
two systems do not compete for the same PostgreSQL volume.
