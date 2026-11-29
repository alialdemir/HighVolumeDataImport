using FluentValidation;
using HighVolumeDataImport.Application.Common.Models;
using Microsoft.Extensions.Options;

namespace HighVolumeDataImport.Application.Imports.Commands.UploadImport;

public sealed class UploadImportCommandValidator : AbstractValidator<UploadImportCommand>
{
    public UploadImportCommandValidator(IOptions<ImportOptions> options)
    {
        var limits = options.Value;

        RuleFor(c => c.FileName)
            .NotEmpty().WithMessage("File name is required.")
            .Must(name => !name.Contains("..") && !name.Contains('/') && !name.Contains('\\'))
            .WithMessage("File name is invalid.")
            .Must(name => limits.AllowedExtensions.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Only .csv files are accepted.");

        RuleFor(c => c.Length)
            .GreaterThan(0).WithMessage("File cannot be empty.")
            .LessThanOrEqualTo(limits.MaxFileSizeBytes)
            .WithMessage($"File size can be at most {limits.MaxFileSizeBytes / (1024 * 1024)} MB.");

        RuleFor(c => c.Content).NotNull().WithMessage("File content is required.");
    }
}
