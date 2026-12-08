using System;
using System.Collections.Generic;
using System.Text;

namespace NexusCommerce.Domain.SharedKernel;

public enum ErrorType
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    BusinessRule,
    Unavailable,
    Unexpected
}
