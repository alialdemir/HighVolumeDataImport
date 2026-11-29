# Worker architecture

## Separate executable

`src/backend/Worker` builds `HighVolumeDataImport.Worker.dll`, an independent executable. It references the same Application and Infrastructure assemblies as the API, but it is the **only** host that calls `AddHangfireServer()`.

Responsibilities:

- Start a Hangfire Server with a unique `ServerName` per process.
- Listen on configured queues (`imports`, `default` by default).
- Execute `ImportProcessingJob.Execute(Guid importId)` → `ProcessImportCommand` → `ImportProcessor`.
- Enforce `ImportProcessing:MaxConcurrentImports` with an in-process `ImportConcurrencyLimiter`.
- Register the `reconcile-stale-imports` recurring job (every minute) to recover orphaned `Pending` imports.
- Expose `/health` and `/health/ready` on a separate port (8081 by default). Readiness checks database and Hangfire storage.
- Shut down gracefully within `Worker:ShutdownTimeoutSeconds`, propagating `IHostApplicationLifetime.ApplicationStopping` into the processing pipeline.

The API has no server registration and no long-running CSV code; this is asserted by an integration test.

## Queues

`Hangfire:QueueName` is used when enqueueing and for the reconciliation job. `Hangfire:Queues` is the list consumed by the Worker. Deployments can run specialized workers by narrowing their queue list, e.g.

```bash
Hangfire__Queues__0=imports  # import-only worker
Hangfire__Queues__0=default  # general worker
```

All workers share the same PostgreSQL Hangfire storage, so jobs are distributed without application-level coordination.

## Concurrency and multiple instances

```text
API instances: 1        Worker instances: N     Hangfire threads per worker: WorkerCount
Max parallel imports ≈ N × WorkerCount (further capped by MaxConcurrentImports per process)
```

Because claim, batch numbering, and bulk writes are idempotent, workers can be added or removed without restarting the API. Scaling down lets in-flight batches finish or be requeued through Hangfire's invisibility timeout plus domain reconciliation.

Set `Maximum Pool Size` in the connection string with care: total possible connections ≈ workers × `WorkerCount` × active operations. Start conservatively and raise it only when measurements justify it.

## Job lifecycle

1. API creates the Hangfire job in state `Enqueued` (queue `imports`) and stores its id.
2. Worker fetches it; `ImportProcessor` claims the domain job with an atomic status update.
3. Each committed batch writes an `ImportBatch` row before counters advance.
4. Exceptions are logged and the domain job is requeued from the last committed row; Hangfire may also retry according to its automatic retry policy.
5. Completion sets a terminal domain status. Hangfire state and `ImportJob.Status` are separate: the domain row is the source of truth for business state.

## Reliability notes

- Only the `ImportId` crosses the queue boundary; files stay in the shared volume.
- Duplicate job execution is harmless: claim fails for a second worker, and batch/error writes are conflict-safe.
- Cancellation is checked immediately before each batch commit, so a cancelled job never commits another batch.
- Serilog tags every entry with `Application=HighVolumeDataImport.Worker`; Hangfire/MediatR correlation is available through job ids and import ids in the message templates.
