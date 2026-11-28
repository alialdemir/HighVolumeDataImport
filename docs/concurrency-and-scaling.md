# Concurrency and scaling

## Guarantees

| Scenario | Mechanism |
| --- | --- |
| Same `ImportId` claimed by two workers | Conditional `ExecuteUpdateAsync` claim (`Pending → Processing`) plus optimistic `Version` token. |
| Two workers process different imports | Independent claims; shared database constraints prevent key collisions. |
| Same `CustomerId`/`NationalId`/Email from two files | Unique indexes plus `NOT EXISTS` + `ON CONFLICT DO NOTHING` merge. |
| Replayed batch after crash | `(import_job_id, batch_number)` unique; resume skips rows up to the last completed batch's `EndRow`. |
| Replayed error rows | `(import_job_id, row_number, error_code)` unique; COPY writer is idempotent. |
| User cancels mid-import | Status checked before every batch commit; no partial batch is committed after cancellation. |
| Worker stops during batch | Transaction covers COPY + merge + batch/counter write; either all commit or none do. |
| Too many concurrent imports in one process | `ImportConcurrencyLimiter` with `MaxConcurrentImports`. |
| Connection pool exhaustion | Bounded worker count, one connection per bulk writer, and explicit `Maximum Pool Size`. |

No global database lock is used. Advisory locks were considered but rejected because the atomic claim plus unique constraints already cover the race conditions; a global lock would unnecessarily serialize independent imports.

## Scaling model

```text
throughput ≈ min(
    (worker_instances × WorkerCount) × per_job_rate,
    database COPY/merge capacity,
    connection pool size,
    shared storage I/O
)
```

Increasing workers is not automatically linear: PostgreSQL CPU, WAL/disk throughput, and lock contention on the customers indexes become the bottleneck. Measure before raising `WorkerCount` or replica count.

Recommended starting point:

- 1 API instance, 2–4 Worker instances.
- `WorkerCount = 4`, `MaxConcurrentImports = 4`, `BatchSize = 5000`.
- Connection `Maximum Pool Size = 20` per process; adjust to total available PostgreSQL connections.
- Separate queues when different import classes need isolated capacity.

## Safe scale-out/scale-in

- Scale out: start new Worker containers with the same connection string, storage volume, and queues. No API restart is required.
- Scale in: set `stop_grace_period` ≥ `Worker:ShutdownTimeoutSeconds`. In-flight batches finish or are requeued; Hangfire invisibility timeout plus reconciliation recovers work from a hard kill.

## Verification

Concurrency behaviour is covered by:

- Infrastructure integration tests with parallel COPY writers and replayed batches.
- Claim/reclaim tests against real PostgreSQL.
- Web integration test that boots the API and Worker hosts together and verifies `Completed` state plus exact row/batch counts.
- Benchmark harness scenarios with 1/2/4/8 parallel imports.

See [performance.md](performance.md) for measured scaling results.
