using HighVolumeDataImport.Application.Common.Models;

namespace HighVolumeDataImport.Application.Common.Interfaces;

public interface ICsvRowValidator
{
    IReadOnlyList<RowValidationError> Validate(CustomerCsvRow row);
}
