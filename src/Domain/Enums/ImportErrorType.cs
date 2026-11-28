namespace HighVolumeDataImport.Domain.Enums;

public enum ImportErrorType
{
    Validation = 0,
    Duplicate = 1,
    Parse = 2,
    Database = 3,
    Unexpected = 4
}
