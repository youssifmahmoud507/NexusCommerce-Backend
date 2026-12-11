using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Application.Abstractions.Validation;

public sealed class ValidationResult(IReadOnlyList<ValidationFailure> failures)
{
    public static readonly ValidationResult Valid = new([]);

    public IReadOnlyList<ValidationFailure> Failures { get; } = failures;

    public bool IsValid => Failures.Count == 0;

    /// <summary>Common.ValidationFailed with Details = field -> codes.</summary>
    public Error ToError()
    {
        var details = Failures
            .GroupBy(f => f.Field)
            .ToDictionary(g => g.Key, g => g.Select(f => f.Code).Distinct().ToArray());

        return Error.Validation("Common.ValidationFailed", "One or more fields are invalid.", details);
    }

    public Result ToResult() => IsValid ? Result.Success() : Result.Failure(ToError());
}
