# Database design

All domain tables are created by the EF Core migration `20261128214549_InitialCreate`. Hangfire owns its own schema (`hangfire`) in the same PostgreSQL database and installs it through `Hangfire.PostgreSql`.

## Tables

### `import_jobs`

Aggregate root for one uploaded CSV. Stores file metadata, state, counters, `hangfire_job_id`, `version` (optimistic concurrency token), and timestamps. Indexes on `status`, `created_at`, and `(status, hangfire_job_id)` support list/reconciliation queries.

### `import_batches`

One committed batch. `(import_job_id, batch_number)` is unique, which makes a replayed batch detectable/idempotent. `start_row` / `end_row` delimit the physical CSV range and drive resume logic. `status`, `started_at`, and `completed_at` record execution.

### `import_errors`

One row per reported problem: `row_number`, `error_type`, `error_code`, `error_message`, optional `raw_data`, and `created_at`. The unique index `(import_job_id, row_number, error_code)` prevents duplicate diagnostics when a batch is replayed.

### `customers`

Imported customer rows. `customer_id`, `national_id`, and `normalized_email` are all unique. `import_job_id` and `row_number` trace a row back to its source. Indexes exist on each unique key plus `import_job_id`, `imported_at`.

The KVKK-sensitive fields are stored twice: raw `national_id`, `email`, `phone` for search/uniqueness, and `display_national_id`, `display_email`, `display_phone` for reads. Display values are masked once when the entity is created and written through the same COPY/merge path; the API responds with the display values only. Existing rows are backfilled by the `AddCustomerDisplayColumns` migration.

### `import_statistics`

One row per user (`user_id` primary key) holding the dashboard counters. There is no login system yet, so `ImportStatistics.LocalUserId` (`local-user`) is the single key; the schema is ready for real users later.

Two approaches were used for the dashboard counters:

1. **Previous (read-time aggregation):** `GetStatsAsync` ran a `GROUP BY` over `import_jobs` on every dashboard request. It was correct but rescanned the whole table each time. The old query is kept as a comment in `ImportRepository.GetStatsAsync` to make the difference explicit.
2. **Current (write-time persistence):** `ImportStatisticsWriter` compares original and current values of tracked `ImportJob` entities, computes a delta (created/removed job, status change, batch counters), and applies it to the user's row in the same `SaveChangesAsync` as the job. `Pending` and `Processing` both count as active, so claiming a job produces no delta. `GetStatsAsync` now only reads that row; `import_jobs` is never aggregated on read. The `AddImportStatistics` migration backfills the row from existing jobs once.

## Duplicate policy

1. **Within a file:** `CustomerId` → `NationalId` → normalized `Email` priority. The first key already seen in the current import rejects the row as `DuplicateInFile`.
2. **Against the database:** the set-based merge uses `NOT EXISTS` on the same three keys and `ON CONFLICT DO NOTHING`. Rows skipped by the database are reported as `DuplicateInDatabase`; no row is updated.
3. **Final guarantee:** PostgreSQL unique constraints remain authoritative. Concurrent writers cannot create two customers with the same key.

Email normalization is lowercasing plus trimming (Turkish-invariant via the application validator); the derived `normalized_email` column is what is compared and constrained.

## Bulk write transaction

`PostgresCustomerBulkImporter` per batch:

```text
open connection → BEGIN → CREATE TEMP TABLE customer_staging (ON COMMIT DROP)
→ binary COPY rows into staging → INSERT ... SELECT ... WHERE NOT EXISTS ... ON CONFLICT DO NOTHING
→ COMMIT
```

This keeps EF Core change tracking out of the million-row path: only the small batch list is materialized in memory. `PostgresImportErrorWriter` uses the same COPY approach with conflict-safe error rows.

## Claim and counters

`IImportRepository.TryClaimAsync` performs a conditional `ExecuteUpdateAsync`: `Pending → Processing` only when the current version still matches. Two workers racing for the same import cannot both claim it. `ImportJob.Version` is the concurrency token for subsequent counter updates.

Counters are updated **once per batch**, not per row. `ImportBatch` rows make the commit boundary explicit and let `GetLastCompletedRowAsync` skip already committed ranges on resume.

## Applying migrations

```bash
dotnet ef database update \
  --project src/backend/Infrastructure/Infrastructure.csproj \
  --startup-project src/backend/Web/Web.csproj
```

Integration tests call `Database.MigrateAsync()` against a disposable Testcontainers PostgreSQL instance, so no migration is faked with an in-memory provider.

## Local connection (VS Code / psql)

The Aspire AppHost pins both the host port and the credentials so external tools see the same database as the API, Worker and MigrationService:

| Setting | Value |
| --- | --- |
| Host | `localhost` |
| Port | `5432` |
| Database | `HighVolumeDataImportDb` |
| User | `postgres` |
| Password | `postgres` |
| SSL | disabled (the local container has no TLS configured) |

In a VS Code PostgreSQL extension use those values directly and turn **SSL off**; `sslmode=require` will be rejected by the server. The equivalent CLI check is:

```bash
PGPASSWORD=postgres psql -h localhost -p 5432 -U postgres -d HighVolumeDataImportDb -c 'select 1'
```

The credentials are declared as Aspire parameters in `src/backend/AppHost/AppHost.cs`. They are local-development defaults only; production must supply real secrets. The data lives in the `highvolume-aspire-data` Docker volume, so the role password is persisted with the cluster — keep the AppHost parameter and the stored role password in sync when resetting the volume.
