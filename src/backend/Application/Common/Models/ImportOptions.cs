namespace HighVolumeDataImport.Application.Common.Models;

/// <summary>Tunable processing limits. Bound from configuration by both API and Worker.</summary>
public sealed class ImportOptions
{
    public const string SectionName = "ImportProcessing";

    public int BatchSize { get; set; } = 5000;

    public int MaxConcurrentImports { get; set; } = 4;

    public long MaxFileSizeBytes { get; set; } = 512L * 1024 * 1024;

    public string[] AllowedExtensions { get; set; } = [".csv"];

    /// <summary>Age after which a pending import with no job id is re-enqueued by reconciliation.</summary>
    public int StalePendingMinutes { get; set; } = 5;
}
