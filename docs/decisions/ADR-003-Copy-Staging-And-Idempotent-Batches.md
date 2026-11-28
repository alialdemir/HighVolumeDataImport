# ADR-003: COPY into Staging with Idempotent Batch Commits

## Status

Accepted

## Date

2026-11-29

## Context

A million-row CSV cannot be inserted with EF Core `Add`/`SaveChangesAsync` without excessive change tracking, round trips, and memory use. Retries and worker crashes can also replay part of a file, so writes must be safe to repeat.

## Decision

Each batch is written by a dedicated PostgreSQL writer:

```text
connection + transaction
→ CREATE TEMP TABLE customer_staging ... ON COMMIT DROP
→ binary COPY rows into staging
→ INSERT INTO customers ... SELECT ... FROM staging
   WHERE NOT EXISTS (...) ON CONFLICT DO NOTHING
→ COMMIT
```

Error rows use the same COPY path with a unique `(import_job_id, row_number, error_code)` key. `ImportBatch` has a unique `(import_job_id, batch_number)` key, and resume uses the maximum completed `EndRow`.

## Rationale

- COPY avoids per-row INSERT statements and keeps EF change tracking out of the hot path.
- The temporary staging table is connection-local, so concurrent batches cannot see each other's rows.
- A transaction makes COPY + merge + counters atomic; a crash cannot leave half a batch.
- Unique constraints and `ON CONFLICT DO NOTHING` make replay safe without distributed locks.
- Skipped rows are reported as duplicates rather than silently lost.

## Consequences

**Easier:**
- Predictable memory: bounded by batch size.
- Safe retries and worker restarts.
- Duplicate detection is enforced by the database, not only by application code.

**Harder:**
- Bulk writer is PostgreSQL-specific; that is intentional for this project.
- Staging/merge SQL must be kept in sync with the `customers` schema when migrations change it.

Rejected alternatives: per-row EF inserts (too slow), raw multi-row INSERT strings (no COPY performance, injection risk), and a permanent shared staging table (requires cleanup and locking).
