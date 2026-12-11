namespace NexusCommerce.Application.Abstractions.Diagnostics;

/// <summary>Written once per request by the correlation middleware. Services read ICorrelationContext instead.</summary>
public interface ICorrelationIdSetter
{
    void Set(string correlationId);
}
