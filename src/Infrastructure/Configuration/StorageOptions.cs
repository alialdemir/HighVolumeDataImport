namespace HighVolumeDataImport.Infrastructure.Configuration;

public sealed class StorageOptions
{
    public const string SectionName = "ImportStorage";

    /// <summary>Shared folder mounted by both API and Worker containers.</summary>
    public string BasePath { get; set; } = "uploads";
}
