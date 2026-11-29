namespace HighVolumeDataImport.Domain.Entities;

/// <summary>
/// One job's contribution to the dashboard counters, also used as an additive delta.
/// The boolean counters are 0/1 so the same shape works for a single import and a whole user.
/// </summary>
public sealed record ImportStatisticsValues(
    int TotalImports,
    int CompletedImports,
    int ActiveImports,
    int PartiallyCompletedImports,
    int FailedImports,
    int CancelledImports,
    long TotalRecords,
    long ProcessedRecords,
    long SuccessfulRecords,
    long FailedRecords,
    long DuplicateRecords)
{
    public static ImportStatisticsValues Zero { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    public bool IsZero => this == Zero;

    public ImportStatisticsValues Plus(ImportStatisticsValues other) => new(
        TotalImports + other.TotalImports,
        CompletedImports + other.CompletedImports,
        ActiveImports + other.ActiveImports,
        PartiallyCompletedImports + other.PartiallyCompletedImports,
        FailedImports + other.FailedImports,
        CancelledImports + other.CancelledImports,
        TotalRecords + other.TotalRecords,
        ProcessedRecords + other.ProcessedRecords,
        SuccessfulRecords + other.SuccessfulRecords,
        FailedRecords + other.FailedRecords,
        DuplicateRecords + other.DuplicateRecords);

    /// <summary>Deltas may be negative (e.g. Active -> Completed); clamping happens in Apply.</summary>
    public ImportStatisticsValues Minus(ImportStatisticsValues other) => new(
        TotalImports - other.TotalImports,
        CompletedImports - other.CompletedImports,
        ActiveImports - other.ActiveImports,
        PartiallyCompletedImports - other.PartiallyCompletedImports,
        FailedImports - other.FailedImports,
        CancelledImports - other.CancelledImports,
        TotalRecords - other.TotalRecords,
        ProcessedRecords - other.ProcessedRecords,
        SuccessfulRecords - other.SuccessfulRecords,
        FailedRecords - other.FailedRecords,
        DuplicateRecords - other.DuplicateRecords);
}

/// <summary>
/// Per-user dashboard counters. Persisted once and maintained incrementally by import events,
/// so reading the dashboard never scans <c>import_jobs</c>.
/// </summary>
public sealed class ImportStatistics
{
    /// <summary>
    /// There is no authentication yet; every request and import is attributed to this single
    /// local user. The key is deliberately a user id so real users can be added later.
    /// </summary>
    public const string LocalUserId = "local-user";

    public string UserId { get; private set; } = null!;

    public DateTimeOffset UpdatedAt { get; private set; }

    public int TotalImports { get; private set; }

    public int CompletedImports { get; private set; }

    public int ActiveImports { get; private set; }

    public int PartiallyCompletedImports { get; private set; }

    public int FailedImports { get; private set; }

    public int CancelledImports { get; private set; }

    public long TotalRecords { get; private set; }

    public long ProcessedRecords { get; private set; }

    public long SuccessfulRecords { get; private set; }

    public long FailedRecords { get; private set; }

    public long DuplicateRecords { get; private set; }

    public static ImportStatistics Create(string userId) => new()
    {
        UserId = userId,
        UpdatedAt = DateTimeOffset.UtcNow
    };

    /// <summary>Adds a delta produced from tracked ImportJob status/counter changes.</summary>
    public void Apply(ImportStatisticsValues delta)
    {
        if (delta.IsZero) return;

        TotalImports = Math.Max(0, TotalImports + delta.TotalImports);
        CompletedImports = Math.Max(0, CompletedImports + delta.CompletedImports);
        ActiveImports = Math.Max(0, ActiveImports + delta.ActiveImports);
        PartiallyCompletedImports = Math.Max(0, PartiallyCompletedImports + delta.PartiallyCompletedImports);
        FailedImports = Math.Max(0, FailedImports + delta.FailedImports);
        CancelledImports = Math.Max(0, CancelledImports + delta.CancelledImports);
        TotalRecords = Math.Max(0, TotalRecords + delta.TotalRecords);
        ProcessedRecords = Math.Max(0, ProcessedRecords + delta.ProcessedRecords);
        SuccessfulRecords = Math.Max(0, SuccessfulRecords + delta.SuccessfulRecords);
        FailedRecords = Math.Max(0, FailedRecords + delta.FailedRecords);
        DuplicateRecords = Math.Max(0, DuplicateRecords + delta.DuplicateRecords);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public ImportStatisticsValues Snapshot() => new(
        TotalImports,
        CompletedImports,
        ActiveImports,
        PartiallyCompletedImports,
        FailedImports,
        CancelledImports,
        TotalRecords,
        ProcessedRecords,
        SuccessfulRecords,
        FailedRecords,
        DuplicateRecords);
}
