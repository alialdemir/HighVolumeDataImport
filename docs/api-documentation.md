# API documentation

Interactive OpenAPI UI is available at `/scalar` and the document at `/openapi/v1.json` when the API is running. The Hangfire dashboard is at `/hangfire`; local loopback requests can browse it, and proxied/non-local requests need the configured `Security:ApiKey` in `X-Api-Key`. The Web host remains a Hangfire client only — jobs are executed by the Worker.

## Conventions

- All `/api/*` routes require `X-Api-Key` when `Security:ApiKey` is configured. Health and docs routes remain public.
- Errors use RFC 7807 ProblemDetails with `application/problem+json`.
- Paginated endpoints accept `page` (default 1) and `pageSize` (default 50) and return `{ items, totalCount, page, pageSize }`.
- `X-Correlation-Id` is echoed on every response; send one to correlate logs.

## Imports

### `POST /api/imports`

`multipart/form-data` field: `file` (.csv, ≤ 512 MiB by default).

```bash
curl -F "file=@customers.csv" http://localhost:8080/api/imports
```

`202 Accepted`:

```json
{
  "importId": "3f7193ae-9391-4ccb-a7ae-97c2c3882167",
  "fileName": "customers.csv",
  "fileSize": 12345,
  "status": "Pending",
  "message": "Import işlemi kuyruğa alındı."
}
```

`Location: /api/imports/{importId}`. `400` returns a validation ProblemDetails with per-field errors.

### `GET /api/imports`

Query: `page`, `pageSize`, optional `status` (`0=Pending`, `1=Processing`, `2=Completed`, `3=PartiallyCompleted`, `4=Failed`, `5=Cancelled` — serialized values follow the `ImportStatus` enum).

### `GET /api/imports/stats`

Returns the dashboard counters from the persisted per-user `import_statistics` row (`totalImports`, `completedImports`, `activeImports`, `partiallyCompletedImports`, `failedImports`, `cancelledImports`, plus total/processed/successful/failed/duplicate record counts). There is no authentication yet, so all traffic uses the single `local-user` row. The endpoint does not scan `import_jobs`; counters are updated when imports are created, batched, completed, cancelled or retried.

### `GET /api/imports/{id}`

Returns the full `ImportDto`. `404` when unknown.

### `GET /api/imports/{id}/summary`

Returns `ImportSummaryDto` including `durationSeconds`, `recordsPerSecond`, and `progressPercent`.

### `GET /api/imports/{id}/errors`

Query: `page`, `pageSize`. Returns `ImportErrorDto` rows sorted by physical row number.

### `GET /api/imports/{id}/errors/export`

Streams `text/csv` with header:

```text
RowNumber,ErrorType,ErrorCode,ErrorMessage,RawData,CreatedAt
```

Fields containing commas, quotes, or newlines are quoted and escaped.

### `POST /api/imports/{id}/retry`

Allowed from `Failed`, `Cancelled`, or `PartiallyCompleted`. Requeues the import with `Pending` status; processing resumes after the last committed batch.

### `POST /api/imports/{id}/cancel`

Marks the import `Cancelled`. An in-flight batch is not committed after cancellation.

## Customers

### `GET /api/customers`

Query: `page`, `pageSize`, optional `importJobId`.

### `GET /api/customers/{customerId}`

Looks up by business `CustomerId` (not the numeric surrogate id). `404` when unknown.

Customer responses return the KVKK-safe display columns persisted at import time: `NationalId`, `Email`, and `Phone` contain the masked `Display*` values (for example `as***@example.com` and `+90••••••••67`). Raw values never leave the API. Search and duplicate detection still run against the stored unmasked values.

## Health

- API: `GET /health`, `GET /health/ready`
- Worker: `GET http://worker:8081/health`, `GET http://worker:8081/health/ready`

Worker readiness checks database connectivity and Hangfire storage availability.
