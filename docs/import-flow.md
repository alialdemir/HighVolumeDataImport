# Import flow

## Upload

`POST /api/imports` receives `multipart/form-data`:

1. Validate file presence, extension, and size.
2. Stream the request file to `IFileStorage` (no full-file buffering).
3. Validate the CSV header via `CsvHelperReader.HasValidHeaderAsync`. Invalid headers throw a validation exception and the stored file/job is removed.
4. Create an `ImportJob` in `Pending` state with the generated server-side storage path.
5. Enqueue only the `ImportId` through `IBackgroundJobScheduler` (Hangfire client).
6. Return `202 Accepted` with `Location: /api/imports/{id}`.

If enqueue fails, the job row remains `Pending`; the Worker's `ImportReconciliationService` detects it after `StalePendingMinutes` and enqueues it again.

## Processing

`ImportProcessor.ProcessAsync` is the streaming pipeline:

```text
claim job (atomic)
→ determine last completed row
→ for each CSV row:
    parse → validate → in-file duplicate check → buffer customer/error
    when buffer reaches BatchSize: status check → flush
→ final flush
→ SetTotalRecords → Complete(partiallyCompleted: failures or duplicates exist)
```

A batch flush:

1. Creates an `ImportBatch` with the physical row range.
2. COPYs valid customers — including the pre-masked `display_national_id`, `display_email`, and `display_phone` columns — into a connection-local staging table.
3. Merges staging into `customers` with `NOT EXISTS` + `ON CONFLICT DO NOTHING`.
4. Writes all errors with conflict-safe COPY.
5. Adds one duplicate-summary error if the database skipped any rows.
6. Updates `ImportBatch`, `ImportJob` counters, and `CurrentBatch` in one `SaveChangesAsync`.

Memory is bounded by `BatchSize` (default 5,000) plus the error buffer; the full CSV is never loaded.

## Resume and retry

- On interruption, `RequeueAfterInterruption` moves `Processing → Pending` but preserves counters and `CurrentBatch`.
- On restart, `GetLastCompletedRowAsync` returns the maximum `EndRow` of a completed batch. Rows up to that point are counted for `TotalRecords` but skipped for processing, so replaying a batch cannot duplicate inserts.
- `POST /api/imports/{id}/retry` allows `Failed`, `Cancelled`, or `PartiallyCompleted → Pending` and enqueues a fresh Hangfire job.
- `POST /api/imports/{id}/cancel` changes domain status before the next batch boundary; `IsStillProcessingAsync` prevents an in-flight batch from committing after cancellation.

## Statuses

```text
Pending ──▶ Processing ──▶ Completed
                       ├──▶ PartiallyCompleted   (failed or duplicate rows)
                       ├──▶ Failed               (pipeline error)
                       └──▶ Cancelled            (user request)

Failed | Cancelled | PartiallyCompleted ──retry──▶ Pending
Processing ──crash/shutdown──▶ Pending            (resume from last batch)
```

## Reporting

- `GET /api/imports/{id}/summary` returns counters, duration, records/sec, and progress percentage.
- `GET /api/imports/{id}/errors` is paginated; `.../errors/export` streams CSV directly from the database query to the response body.
- Each error carries physical row number, type (`Parse`, `Validation`, `Duplicate`), code, message, and optional raw row (truncated to 4,000 characters).
