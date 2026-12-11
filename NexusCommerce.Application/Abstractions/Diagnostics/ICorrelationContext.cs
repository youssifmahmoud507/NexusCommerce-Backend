using System;
using System.Collections.Generic;
using System.Text;

namespace NexusCommerce.Application.Abstractions.Diagnostics;

public interface ICorrelationContext
{
    string CorrelationId { get; }
}
