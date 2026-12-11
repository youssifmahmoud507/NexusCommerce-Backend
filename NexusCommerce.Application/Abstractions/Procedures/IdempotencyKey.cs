using System;
using System.Collections.Generic;
using System.Text;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Application.Abstractions.Procedures;

/// <summary>
/// A caller-supplied idempotency key. Pattern: [A-Za-z0-9._:-], 16..maxLength characters.
/// maxLength is per use case (100 for most scopes, 56 for usp_CancelOrderLine @RequestKey).
/// </summary>
public sealed record IdempotencyKey
{
    public const int MinLength = 16;
    public const int DefaultMaxLength = 100;

    private IdempotencyKey(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<IdempotencyKey> Parse(string? raw, int maxLength = DefaultMaxLength)
    {
        if (maxLength < MinLength || maxLength > DefaultMaxLength)
        {
            return Result.Failure<IdempotencyKey>(Error.Unexpected("Common.Unexpected", "The idempotency key length limit is misconfigured."));
        }

        if (string.IsNullOrEmpty(raw))
        {
            return Result.Failure<IdempotencyKey>(Error.Validation("Idempotency.KeyRequired", "The Idempotency-Key is required."));
        }

        if (raw.Length < MinLength || raw.Length > maxLength || !AllCharactersAllowed(raw))
        {
            return Result.Failure<IdempotencyKey>(Error.Validation("Idempotency.KeyInvalid", "The Idempotency-Key is invalid."));
        }

        return Result.Success(new IdempotencyKey(raw));
    }

    /// <summary>Does not print the key.</summary>
    public override string ToString() => nameof(IdempotencyKey);

    private static bool AllCharactersAllowed(string value)
    {
        foreach (var c in value)
        {
            var allowed = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '.' || c == '_' || c == ':' || c == '-';
            if (!allowed) return false;
        }

        return true;
    }
}
