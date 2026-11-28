# Performance

## Measurement method

The harness in `benchmarks/HighVolumeDataImport.Benchmarks` runs the real `ImportProcessor`, `CsvHelperReader`, `PostgresCustomerBulkImporter`, and `PostgresImportErrorWriter` against a disposable PostgreSQL 16 Testcontainers instance (or an externally supplied `--connection`). Each scenario migrates a fresh database, creates one `ImportJob` per simulated worker, generates a per-worker CSV, processes all imports in parallel, then verifies the resulting row count. Timing covers the processing phase only; container startup, migration, CSV generation, and verification are excluded from `totalElapsedSeconds`.

```bash
# Generate a standalone 1M-row CSV (~100 MB).
dotnet run --project benchmarks/HighVolumeDataImport.Benchmarks -- \
  generate --rows 1000000 --output artifacts/benchmarks/customers-1m.csv

# Run a scenario. --rows is per worker; --workers N runs N independent imports in parallel.
dotnet run --project benchmarks/HighVolumeDataImport.Benchmarks -- \
  run --rows 100000 --workers 4 --batch-size 5000 \
      --output artifacts/benchmarks/results-100k-w4.json
```

Every scenario uses a fresh database and a disjoint `NationalId` range per worker, so the set-based merge cannot suppress legitimate rows as duplicates. All runs below were executed on macOS with Docker Desktop 29.8.0 (3.83 GB RAM available to Docker), PostgreSQL 16 Alpine, batch size 5,000, on 2026-11-28/29.

## Row-count scenarios (batch size 5,000, 1 worker)

| Rows | Total time | Records/sec | Peak working set | Allocated during run | Inserted | Failed | Duplicates |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 10,000 | 1.03 s | 9,738 | 151.2 MB | 24.3 MB | 10,000 | 0 | 0 |
| 100,000 | 6.45 s | 15,510 | 151.1 MB | 208.3 MB | 100,000 | 0 | 0 |
| 500,000 | 29.41 s | 17,000 | 154.0 MB | 1,008.0 MB | 500,000 | 0 | 0 |
| 1,000,000 | 60.27 s | 16,591 | 154.3 MB | 2,024.8 MB | 1,000,000 | 0 | 0 |

**1,000,000 rows processed in 60.27 s with zero failed or duplicate rows.** Peak working set grew only from 151.2 MB to 154.3 MB (+2%) while the file grew 100× — evidence that live memory is bounded by the 5,000-row batch, not by file size. Cumulative allocations grow roughly linearly (~2 KB/row) but are reclaimed by GC between batches.

The lower 10K rate reflects fixed per-batch/connection setup amortized over too few rows; throughput stabilizes around 16,500–17,000 records/sec from 100K upward.

## Worker scaling (100,000 rows per worker, batch size 5,000)

| Workers | Total rows | Total time | Aggregate records/sec | Speedup vs 1 worker | Scaling efficiency | Peak working set |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 100,000 | 6.45 s | 15,510 | 1.00× | 100% | 151.1 MB |
| 2 | 200,000 | 7.34 s | 27,250 | 1.76× | 87.8% | 153.4 MB |
| 4 | 400,000 | 9.30 s | 43,030 | 2.78× | 69.4% | 153.9 MB |
| 8 | 800,000 | 15.94 s | 50,175 | 3.24× | 40.4% | 155.7 MB |

Scaling is sublinear, as expected: all workers share one PostgreSQL container and one Docker Desktop VM with 3.83 GB RAM. The database, WAL/disk throughput, and connection pool become the bottleneck well before the CPU does. Adding workers still increases aggregate throughput, but the marginal gain drops sharply past 4. Per-worker timings within each run stayed tightly grouped (e.g. 15.52–15.94 s at 8 workers), so no single import was starved.

These numbers are measurements of one environment, not a universal capacity promise. Production sizing must be re-measured against the real database hardware.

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

- `totalElapsedSeconds` — maximum per-worker processing time for the scenario.
- `recordsPerSecond` — `rows × workers / totalElapsedSeconds`.
- `peakWorkingSetMb` — live working set sampled every 20 ms during processing (`Process.PeakWorkingSet64` returns 0 on macOS, so a sampler is used instead).
- `allocatedMb` — cumulative managed bytes allocated during the scenario.
- `customersInDatabase` — final row count used to verify no silent losses.
- `failedJobs`, `duplicateGroups` — integrity checks; both were 0 in every scenario above.
- `elapsedByWorker` — per-import timings for scaling comparisons.

## Performance design decisions

- Streaming CSV reader materializes one row at a time.
- Batches are flushed at `BatchSize` (default 5,000), bounding live memory.
- COPY + staging + set-based merge avoids per-row EF writes.
- Error export streams from the database instead of materializing a report.
- Worker and connection-pool limits are explicit so scaling cannot create unbounded database load.

Raw JSON results for every scenario are stored under `artifacts/benchmarks/results-*.json` (gitignored); the tables above are transcribed directly from those files.
