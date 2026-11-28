namespace HighVolumeDataImport.Domain.Enums;

/// <summary>
/// Business state of an import job. This is the authoritative import state;
/// Hangfire job state is only an execution detail.
/// </summary>
public enum ImportStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    PartiallyCompleted = 3,
    Failed = 4,
    Cancelled = 5
}
