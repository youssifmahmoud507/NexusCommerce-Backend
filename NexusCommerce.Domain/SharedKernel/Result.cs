using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace NexusCommerce.Domain.SharedKernel;


/// <summary>Immutable outcome of an expected operation. Expected failures are values, not exceptions.</summary>
/// <summary>
/// Immutable outcome of an operation. Nothing here ever throws: a bad construction
/// is turned into a safe failure instead of stopping the application.
/// </summary>
public class Result
{
    private static readonly Result SuccessInstance = new(true, null);

    private readonly Error? _error;

    protected Result(bool isSuccess, Error? error)
    {
        IsSuccess = isSuccess;
        _error = isSuccess ? null : IsUsable(error) ? error : Error.MissingError;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    /// <summary>The failure's error; <see cref="Error.None"/> on a success.</summary>
    public Error Error => _error ?? Error.None;

    /// <summary>Shared immutable instance, so the success path allocates nothing.</summary>
    public static Result Success() => SuccessInstance;

    public static Result<T> Success<T>(T value) => new(value, true, null);

    public static Result Failure(Error? error) => new(false, error);

    public static Result<T> Failure<T>(Error? error) => new(default, false, error);

    public TOut Match<TOut>(Func<TOut> onSuccess, Func<Error, TOut> onFailure) =>
        IsSuccess ? onSuccess() : onFailure(Error);

    private static bool IsUsable([NotNullWhen(true)] Error? error) =>
        error is not null && !string.IsNullOrWhiteSpace(error.Code);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T? value, bool isSuccess, Error? error) : base(isSuccess, error)
    {
        _value = value;
    }

    /// <summary>True on success and assigns the value; false on failure.</summary>
    public bool TryGetValue([MaybeNullWhen(false)] out T value)
    {
        value = _value;
        return IsSuccess;
    }

    public T GetValueOrDefault(T fallback) => IsSuccess && _value is not null ? _value : fallback;

    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Error, TOut> onFailure) => IsSuccess ? onSuccess(_value!) : onFailure(Error);
}
