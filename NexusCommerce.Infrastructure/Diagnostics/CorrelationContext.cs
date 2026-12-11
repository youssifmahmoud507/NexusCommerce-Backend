using System;
using System.Collections.Generic;
using System.Text;
using NexusCommerce.Application.Abstractions.Diagnostics;

namespace NexusCommerce.Infrastructure.Diagnostics;

/// <summary>Scoped holder of the request's correlation id. Read through ICorrelationContext, written through ICorrelationIdSetter.</summary>
public sealed class CorrelationContext : ICorrelationContext, ICorrelationIdSetter
{
    public string CorrelationId { get; private set; } = string.Empty;

    public void Set(string correlationId) => CorrelationId = correlationId;
}


