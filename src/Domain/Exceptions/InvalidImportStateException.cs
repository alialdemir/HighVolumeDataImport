namespace HighVolumeDataImport.Domain.Exceptions;

/// <summary>
/// Raised when a domain rule forbids the requested import state transition.
/// </summary>
public sealed class InvalidImportStateException : InvalidOperationException
{
    public InvalidImportStateException(ImportStatus current, ImportStatus requested, string operation)
        : base($"'{operation}' is not allowed while the import is in state '{current}' (requested state: '{requested}').")
    {
        CurrentStatus = current;
        RequestedStatus = requested;
        Operation = operation;
    }

    public ImportStatus CurrentStatus { get; }

    public ImportStatus RequestedStatus { get; }

    public string Operation { get; }
}
