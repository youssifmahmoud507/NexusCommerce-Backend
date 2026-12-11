namespace NexusCommerce.Api.Errors;

/// <summary>Implemented by a response model that can say it is a replay of an earlier idempotent request.</summary>
public interface IReplayAware
{
    bool IsReplayed { get; }
}

