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
            .NotEmpty().WithMessage("Dosya adı zorunludur.")
            .Must(name => !name.Contains("..") && !name.Contains('/') && !name.Contains('\\'))
            .WithMessage("Dosya adı geçersiz.")
            .Must(name => limits.AllowedExtensions.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Sadece .csv dosyaları kabul edilir.");

        RuleFor(c => c.Length)
            .GreaterThan(0).WithMessage("Dosya boş olamaz.")
            .LessThanOrEqualTo(limits.MaxFileSizeBytes)
            .WithMessage($"Dosya boyutu en fazla {limits.MaxFileSizeBytes / (1024 * 1024)} MB olabilir.");

        RuleFor(c => c.Content).NotNull().WithMessage("Dosya içeriği zorunludur.");
    }
}
