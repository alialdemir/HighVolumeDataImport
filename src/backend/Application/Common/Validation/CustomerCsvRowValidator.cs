using FluentValidation;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Application.Common.Validation;
using HighVolumeDataImport.Domain.ValueObjects;

namespace HighVolumeDataImport.Application.Common.Validation;

public static class ValidationCodes
{
    public const string RequiredField = "REQUIRED_FIELD";
    public const string InvalidCustomerId = "INVALID_CUSTOMER_ID";
    public const string InvalidNationalId = "INVALID_NATIONAL_ID";
    public const string InvalidEmail = "INVALID_EMAIL";
    public const string InvalidPhone = "INVALID_PHONE";
    public const string InvalidBirthDate = "INVALID_BIRTH_DATE";
    public const string InvalidCreatedDate = "INVALID_CREATED_DATE";
    public const string DuplicateInFile = "DUPLICATE_IN_FILE";
    public const string DuplicateInDatabase = "DUPLICATE_IN_DATABASE";
    public const string ParseError = "PARSE_ERROR";
}

public sealed class CustomerCsvRowValidator : AbstractValidator<CustomerCsvRow>, ICsvRowValidator
{
    public CustomerCsvRowValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Continue;

        RuleFor(r => r.CustomerId)
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("Customer ID zorunludur.")
            .MaximumLength(64).WithErrorCode(ValidationCodes.InvalidCustomerId).WithMessage("Customer ID en fazla 64 karakter olabilir.")
            .Matches(@"^[A-Za-z0-9._-]+$").WithErrorCode(ValidationCodes.InvalidCustomerId).WithMessage("Customer ID geçersiz karakter içeriyor.");

        RuleFor(r => r.FirstName)
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("First Name zorunludur.")
            .MaximumLength(100).WithErrorCode(ValidationCodes.RequiredField).WithMessage("First Name en fazla 100 karakter olabilir.");

        RuleFor(r => r.LastName)
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("Last Name zorunludur.")
            .MaximumLength(100).WithErrorCode(ValidationCodes.RequiredField).WithMessage("Last Name en fazla 100 karakter olabilir.");

        RuleFor(r => r.NationalId)
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("National ID zorunludur.")
            .Must(TurkishNationalId.IsValid)
            .WithErrorCode(ValidationCodes.InvalidNationalId).WithMessage("National ID 11 haneli ve geçerli bir T.C. kimlik numarası olmalıdır.");

        RuleFor(r => r.Email)
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("Email zorunludur.")
            .EmailAddress().WithErrorCode(ValidationCodes.InvalidEmail).WithMessage("Email formatı geçersiz.")
            .MaximumLength(256).WithErrorCode(ValidationCodes.InvalidEmail).WithMessage("Email en fazla 256 karakter olabilir.");

        RuleFor(r => r.Phone)
            .Must(phone => string.IsNullOrWhiteSpace(phone) || phone.Trim().Length is >= 10 and <= 20)
            .WithErrorCode(ValidationCodes.InvalidPhone).WithMessage("Telefon 10-20 karakter arasında olmalıdır.")
            .Must(phone => string.IsNullOrWhiteSpace(phone) || phone.All(c => char.IsAsciiDigit(c) || c is ' ' or '+' or '(' or ')' or '-'))
            .WithErrorCode(ValidationCodes.InvalidPhone).WithMessage("Telefon formatı geçersiz.");

        RuleFor(r => r.BirthDate)
            .Must(value => string.IsNullOrWhiteSpace(value) || RowValueParser.TryParseBirthDate(value, out _))
            .WithErrorCode(ValidationCodes.InvalidBirthDate).WithMessage("Birth Date yyyy-MM-dd formatında olmalıdır.");

        RuleFor(r => r.CreatedDate)
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("Created Date zorunludur.")
            .Must(value => RowValueParser.TryParseCreatedDate(value, out _))
            .WithErrorCode(ValidationCodes.InvalidCreatedDate).WithMessage("Created Date geçerli bir tarih olmalıdır.");
    }

    IReadOnlyList<RowValidationError> ICsvRowValidator.Validate(CustomerCsvRow row) =>
        Validate(new ValidationContext<CustomerCsvRow>(row))
            .Errors
            .Select(f => new RowValidationError(f.ErrorCode, f.ErrorMessage))
            .DistinctBy(e => (e.Code, e.Message))
            .ToArray();
}
