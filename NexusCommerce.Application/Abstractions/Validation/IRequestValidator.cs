using System;
using System.Collections.Generic;
using System.Text;

namespace NexusCommerce.Application.Abstractions.Validation;

public sealed record ValidationFailure(string Field, string Code, string Message);

public interface IRequestValidator<in TRequest>
{
    ValidationResult Validate(TRequest request);
}
