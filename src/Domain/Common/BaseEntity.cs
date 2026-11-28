namespace HighVolumeDataImport.Domain.Common;

/// <summary>
/// Base class for entities with a database-generated integer key.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
}
