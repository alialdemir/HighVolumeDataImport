# ADR-002: Separate Worker Process with Hangfire Server Only There

## Status

Accepted

## Date

2026-11-29

## Context

The system must process million-row CSV imports without degrading HTTP request latency, and API and consumer capacity must scale independently. Hangfire can host its Server inside an ASP.NET Core process, which would be the smallest deployment. However, doing so couples API scaling to CPU/memory-heavy parsing work and makes it impossible to add consumer capacity without also scaling the API.

## Decision

`src/backend/Worker` is a separate executable that starts Hangfire Server. `src/backend/Web` registers only the Hangfire client (`IBackgroundJobScheduler`) and never consumes jobs. Both share PostgreSQL storage and a persistent file volume. Only the `ImportId` is sent through the queue.

## Rationale

- API request latency is isolated from CSV parsing and COPY work.
- Worker replicas can be added or removed without restarting the API.
- Resource limits, queues, and concurrency can be tuned per process.
- An integration test asserts that the API host has no `IBackgroundProcessingServer`, preventing regressions.

The cost is one more deployable unit and a shared volume requirement, both of which are acceptable for the stated scaling requirement.

## Consequences

**Easier:**
- Independent scaling, restarts, and resource budgets.
- Clear ownership of graceful shutdown and health checks.

**Harder:**
- Both processes must share identical configuration for connection string, storage path, and queues.
- Local development runs two processes (or one `docker compose up`).

Rejected alternatives: in-process Hangfire Server in the API (couples scaling), and Azure Service Bus/RabbitMQ (adds infrastructure not requested; Hangfire PostgreSQL storage is sufficient).
