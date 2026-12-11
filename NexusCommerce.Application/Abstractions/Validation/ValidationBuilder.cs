using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Application.Abstractions.Validation;

/// <summary>Collects cheap, syntactic rules. Business rules live in services and SQL.</summary>
public sealed class ValidationBuilder
{
    private readonly List<ValidationFailure> _failures = [];

    public ValidationBuilder Required(string? value, string field) =>
        string.IsNullOrWhiteSpace(value) ? Add(field, "Required", "A value is required.") : this;

    public ValidationBuilder MaxLength(string? value, int maxLength, string field) =>
        value is not null && value.Length > maxLength
            ? Add(field, "MaxLength", $"The value is longer than {maxLength} characters.")
            : this;

    public ValidationBuilder Range<T>(T value, T min, T max, string field)
        where T : IComparable<T> =>
        value.CompareTo(min) < 0 || value.CompareTo(max) > 0
            ? Add(field, "Range", "The value is out of range.")
            : this;

    public ValidationBuilder NotEmptyGuid(Guid value, string field) =>
        value == Guid.Empty ? Add(field, "NotEmpty", "A non-empty id is required.") : this;

    public ValidationBuilder Money(decimal value, string field) =>
        MoneyRules.IsValid(value) ? this : Add(field, "Money", "The amount is not a valid money value.");

    public ValidationBuilder Quantity(int value, string field) =>
        QuantityRules.IsValid(value)
            ? this
            : Add(field, "Quantity", $"The quantity must be between {QuantityRules.MinPerLine} and {QuantityRules.MaxPerLine}.");

    public ValidationBuilder UtcDateTime(DateTime value, string field) =>
        UtcTime.IsUtc(value) ? this : Add(field, "UtcRequired", "A UTC timestamp is required.");

    public ValidationBuilder Add(string field, string code, string message)
    {
        _failures.Add(new ValidationFailure(field, code, message));
        return this;
    }

    public ValidationResult Build() =>
        _failures.Count == 0 ? ValidationResult.Valid : new ValidationResult([.. _failures]);
}
