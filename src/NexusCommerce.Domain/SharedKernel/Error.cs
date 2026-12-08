using System;
using System.Collections.Generic;
using System.Text;

namespace NexusCommerce.Domain.SharedKernel;


/// <summary>
/// A stable, safe description of a failed expected outcome.
/// Code format: Module.Reason (PascalCase segments). Message must never contain secrets or SQL details.
/// </summary>

public sealed record Error(string Code , string Message , ErrorType Type , IReadOnlyDictionary<string, string[]>? Details= null)
{
    public static Error Validation(string code, string message, IReadOnlyDictionary<string, string[]>? details = null) => new(code, message, ErrorType.Validation, details);

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);
    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);
    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);
    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
    public static Error BusinessRule(string code, string message) => new(code, message, ErrorType.BusinessRule);
    public static Error Unavailable(string code, string message) => new(code, message, ErrorType.Unavailable);
    public static Error Unexpected(string code, string message) => new(code, message, ErrorType.Unexpected);

    /// <summary>Safe for logs: type and code only, never the message or details.</summary>
    public override string ToString() => $"{Type}:{Code}";



}
