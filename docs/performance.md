# Performance

## Measurement method

The harness in `benchmarks/HighVolumeDataImport.Benchmarks` runs the real `ImportProcessor`, real `CsvHelperReader`, real `PostgresCustomerBulkImporter`, and real `PostgresImportErrorWriter` against a disposable PostgreSQL 16 Testcontainers instance (or an externally supplied `--connection`). It records wall-clock time, records/sec, peak working set, inserted customers, failed rows, duplicate rows, and per-scenario timings, then writes JSON.

```bash
# Generate a 1M-row CSV (~100 MB). --rows is per worker scenario.
dotnet run --project benchmarks/HighVolumeDataImport.Benchmarks -- \
  generate --rows 1000000 --output artifacts/benchmarks/customers-1m.csv

# Run a scenario. Each --workers value is a separate measured run with the same row count.
dotnet run --project benchmarks/HighVolumeDataImport.Benchmarks -- \
  run --rows 100000 --workers 1 --batch-size 5000 \
      --output artifacts/benchmarks/results-w1.json
```

All scenarios use fresh databases and unique key prefixes, so duplicate suppression from earlier runs cannot distort results.

## Row-count scenarios (batch size 5,000, 1 worker)

| Rows | Total time | Records/sec | Peak working set | Inserted | Failed | Duplicates |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 10,000 | ölçüm bekleniyor | — | — | — | — | — |
| 100,000 | ölçüm bekleniyor | — | — | — | — | — |
| 500,000 | ölçüm bekleniyor | — | — | — | — | — |
| 1,000,000 | ölçüm bekleniyor | — | — | — | — | — |

## Worker scaling (same row count per worker)

| Workers | Rows/worker | Total time | Aggregate records/sec | Peak working set |
| ---: | ---: | ---: | ---: | ---: |
| 1 | ölçüm bekleniyor | — | — | — |
| 2 | ölçüm bekleniyor | — | — | — |
| 4 | ölçüm bekleniyor | — | — | — |
| 8 | ölçüm bekleniyor | — | — | — |

> Values are intentionally left unmeasured rather than estimated. This table is updated only from generated JSON output of actual runs.

## Coverage (measured)

Merged from four Cobertura runs (`dotnet test HighVolumeDataImport.sln --collect:"XPlat Code Coverage"`):

| Package | Line coverage | Branch coverage |
| --- | ---: | ---: |
| `HighVolumeDataImport.Application` | 88.75% | 83.70% |
| `HighVolumeDataImport.Domain` | 92.14% | 66.88% |
| `HighVolumeDataImport.Infrastructure` | 89.27% | 56.52% |
| `HighVolumeDataImport.ServiceDefaults` | 77.78% | 25.00% |
| `HighVolumeDataImport.Web` | 32.65% | 13.49% |
| `HighVolumeDataImport.Worker` | 94.92% | 50.00% |
| **Total** | **78.04%** | **47.77%** |

The ≥80% unit-test target applies to Domain and Application business rules; both exceed it on line coverage (92.14% / 88.75%). Lower Web coverage reflects endpoints intentionally exercised through HTTP integration tests rather than direct unit tests.

## What the harness measures

- `totalElapsedSeconds` — full scenario including CSV generation, migration, processing, and verification.
- `recordsPerSecond` — total processed rows divided by elapsed time.
- `peakWorkingSetMb` — process peak working set sampled during the run.
- `customersInDatabase` — final row count used to verify no silent losses.
- `elapsedByWorker` — per-import timings for scaling comparisons.

## Performance design decisions

- Streaming CSV reader materializes one row at a time.
- Batches are flushed at `BatchSize` (default 5,000), bounding memory.
- COPY + staging + set-based merge avoids per-row EF writes.
- Error export streams from the database instead of materializing a report.
- Worker and connection-pool limits are explicit so scaling cannot create unbounded database load.

Raw JSON results are stored under `artifacts/benchmarks/` (ignored by git) and summarized here.
