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
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("Customer ID is required.")
            .MaximumLength(64).WithErrorCode(ValidationCodes.InvalidCustomerId).WithMessage("Customer ID can be at most 64 characters.")
            .Matches(@"^[A-Za-z0-9._-]+$").WithErrorCode(ValidationCodes.InvalidCustomerId).WithMessage("Customer ID contains invalid characters.");

        RuleFor(r => r.FirstName)
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("First Name is required.")
            .MaximumLength(100).WithErrorCode(ValidationCodes.RequiredField).WithMessage("First Name can be at most 100 characters.");

        RuleFor(r => r.LastName)
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("Last Name is required.")
            .MaximumLength(100).WithErrorCode(ValidationCodes.RequiredField).WithMessage("Last Name can be at most 100 characters.");

        RuleFor(r => r.NationalId)
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("National ID is required.")
            .Must(TurkishNationalId.IsValid)
            .WithErrorCode(ValidationCodes.InvalidNationalId).WithMessage("National ID must be 11 digits and a valid Turkish national ID.");

        RuleFor(r => r.Email)
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("Email is required.")
            .EmailAddress().WithErrorCode(ValidationCodes.InvalidEmail).WithMessage("Invalid email format.")
            .MaximumLength(256).WithErrorCode(ValidationCodes.InvalidEmail).WithMessage("Email can be at most 256 characters.");

        RuleFor(r => r.Phone)
            .Must(phone => string.IsNullOrWhiteSpace(phone) || phone.Trim().Length is >= 10 and <= 20)
            .WithErrorCode(ValidationCodes.InvalidPhone).WithMessage("Phone must be between 10 and 20 characters.")
            .Must(phone => string.IsNullOrWhiteSpace(phone) || phone.All(c => char.IsAsciiDigit(c) || c is ' ' or '+' or '(' or ')' or '-'))
            .WithErrorCode(ValidationCodes.InvalidPhone).WithMessage("Invalid phone format.");

        RuleFor(r => r.BirthDate)
            .Must(value => string.IsNullOrWhiteSpace(value) || RowValueParser.TryParseBirthDate(value, out _))
            .WithErrorCode(ValidationCodes.InvalidBirthDate).WithMessage("Birth Date must be in yyyy-MM-dd format.");

        RuleFor(r => r.CreatedDate)
            .NotEmpty().WithErrorCode(ValidationCodes.RequiredField).WithMessage("Created Date is required.")
            .Must(value => RowValueParser.TryParseCreatedDate(value, out _))
            .WithErrorCode(ValidationCodes.InvalidCreatedDate).WithMessage("Created Date must be a valid date.");
    }

    IReadOnlyList<RowValidationError> ICsvRowValidator.Validate(CustomerCsvRow row) =>
        Validate(new ValidationContext<CustomerCsvRow>(row))
            .Errors
            .Select(f => new RowValidationError(f.ErrorCode, f.ErrorMessage))
            .DistinctBy(e => (e.Code, e.Message))
            .ToArray();
}
