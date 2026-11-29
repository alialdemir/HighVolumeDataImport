# ADR-004: Aspire AppHost for Local Orchestration

## Status

Accepted

## Date

2026-11-29

## Context

A complete local run requires PostgreSQL, an applied EF Core migration, the API, and the independent Hangfire Worker with a shared upload directory. `docker compose` models deployment well, but it requires manual migration execution and separate image builds. Developers also need a single F5/debug entry point in VS Code that keeps configuration consistent across all processes.

## Decision

Add `src/backend/AppHost` using `Aspire.AppHost.Sdk/13.6.5`. The AppHost registers:

1. a persistent PostgreSQL container as `HighVolumeDataImportDb`;
2. `src/backend/MigrationService`, a one-shot EF Core migration executable;
3. `src/backend/Web` and `src/backend/Worker`, both waiting for migration completion.

The database connection string and a shared `artifacts/aspire-uploads` path are injected by the AppHost. The PostgreSQL image is pinned to `16-alpine` (the Compose version) instead of Aspire's default PostgreSQL 18 tag, so startup does not depend on a registry pull. Project launch profiles are deliberately bypassed with `launchProfileName: null`. The dashboard address and its internal OTLP/resource-service endpoints are fixed in the AppHost `http` launch profile, and the Web host port is fixed to `64430` with `WithHttpEndpoint`; PostgreSQL and Worker keep dynamic host ports published in the dashboard. VS Code launch/task settings start the AppHost through that same `http` profile. `docker compose` remains the deployment-shaped path and is not replaced.

## Rationale

- One command starts the whole system and guarantees schema-before-startup.
- Configuration is defined once in the AppHost instead of duplicated shell exports.
- Breakpoints in all three executables are reachable from one VS Code debug session.
- The separate migration executable avoids implicit migration on every API/Worker start and keeps the documented production behaviour unchanged.

Alternatives considered: relying only on `docker compose` (manual migrations, no unified debugger), implicit `Database.MigrateAsync()` in Web/Worker (concurrent migration races and hidden production behaviour), and Aspire's `AddEFMigrations` CLI integration (requires `dotnet ef` on every developer machine). The one-shot project is deterministic and self-contained.

## Consequences

**Easier:**
- `aspire run` or F5 starts everything with matching configuration.
- Migration failures surface as a failed resource before API/Worker start.
- The API URL is stable (`http://localhost:64430`) for clients and smoke tests.
- The pinned PostgreSQL image matches Compose and works with a pre-populated local Docker cache.

**Harder:**
- Only one AppHost session (and no standalone Web instance on `64430`) can run at a time.
- Developers need Docker and an Aspire CLI compatible with 13.6.5.
- AppHost pins a patched Aspire 13 SDK; upgrading to a new major requires updating the CLI and launch settings together.
